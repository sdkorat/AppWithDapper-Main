using AppWithDapper.Models;
using AppWithDapper.Services.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OfficeOpenXml;
using Stripe.Climate;
using static Microsoft.ApplicationInsights.MetricDimensionNames.TelemetryContext;

namespace AppWithDapper.Controllers
{
    [Authorize(Roles = "Admin")]
    public class OrdersController : Controller
    {
        private readonly IOrderRepository _orderRepository;

        public OrdersController(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetOrders()
        {
            var orders = await _orderRepository.GetOrderAsync();
            return Json(new { data = orders });
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(OrderDetail order)
        {
            if (int.TryParse(order.PaymentStatus, out int status))
            {
                order.PaymentStatus = Enum.GetName(typeof(OrderStatus), status) ?? "Unknown";
            }
            await _orderRepository.CreateOrderAsync(order);
            TempData["Message"] = "Order created successfully!";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(Guid id)
        {
            string urlReferrer = Request.Headers["Referer"]!.ToString();

            var order = await _orderRepository.GetOrderByIdAsync(id);
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(OrderDetail order)
        {
            await _orderRepository.UpdateOrderAsync(order);
            TempData["Message"] = "Order updated successfully!";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(Guid id)
        {
            await _orderRepository.DeleteOrderAsync(id);
            TempData["Message"] = "Order deleted successfully!";
            return RedirectToAction("Index");
        }

        public IActionResult RemoveCache(string key)
        {
            _orderRepository.RemoveCache(key);
            return Ok(new { message = $"Cache with key '{key}' has been removed successfully." });
        }   


        [HttpPost]
        public async Task<IActionResult> BulkAction([FromBody] BulkActionRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.Action) || request.OrderIds == null || !request.OrderIds.Any())
            {
                return BadRequest(new { message = "Invalid bulk action request." });
            }

            switch (request.Action.ToLower())
            {
                case "delete":
                    foreach (var id in request.OrderIds)
                    {
                        await _orderRepository.DeleteOrderAsync(Guid.Parse(id));
                    }
                    return Ok(new { message = "Selected orders have been deleted." });

                case "markpaid":
                    foreach (var id in request.OrderIds)
                    {
                        var order = await _orderRepository.GetOrderByIdAsync(Guid.Parse(id));
                        if (order != null)
                        {
                            order.PaymentStatus = "Paid";
                            await _orderRepository.UpdateOrderAsync(order);
                        }
                    }
                    return Ok(new { message = "Selected orders have been marked as paid." });

                default:
                    return BadRequest(new { message = "Unsupported bulk action." });
            }
        }

        
        public async Task<IActionResult> SummaryReport()
        {
            var orders = await _orderRepository.GetOrderAsync();

            var summary = new
            {
                TotalOrders = orders.Count(),
                TotalRevenue = orders.Where(o => o.PaymentStatus == "Paid").Sum(o => o.Amount),
                PendingOrders = orders.Count(o => o.PaymentStatus == "Pending")
            };

            return Json(new { data = summary });
        }

        public IActionResult DownloadInvoice(Guid id)
        {
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "invoices", $"Invoice_{id}.pdf");

            if (System.IO.File.Exists(filePath))
            {
                var fileBytes = System.IO.File.ReadAllBytes(filePath);
                var fileName = $"Invoice_{id}.pdf";
                return File(fileBytes, "application/pdf", fileName);
            }
            else
            {
                return NotFound();
            }
        }

        public async Task<IActionResult> DownloadOrderReport()
        {
            var orders = await _orderRepository.GetOrderAsync();

            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Products");

                worksheet.Cells[1, 1].Value = "OrderId";
                worksheet.Cells[1, 2].Value = "FullName";
                worksheet.Cells[1, 3].Value = "Address";
                worksheet.Cells[1, 4].Value = "Amount";
                worksheet.Cells[1, 5].Value = "PaymentStatus";
                worksheet.Cells[1, 6].Value = "ProductName/Quantity";
                worksheet.Cells["A1:F1"].Style.Font.Bold = true;

                for (int i = 0; i < orders.Count; i++)
                {
                    var listProductNameWithQuantity = new List<string>();
                    var productNameList = orders[i].ProductNames.Split(',')
                                          .Select(id => id.Trim())
                                          .ToList();

                    var quantityList = orders[i].Quantitys.Split(',').Select(r => r.Trim()).ToList();

                    foreach (var (productname, index) in productNameList.Select((productname, index) => (productname, index)))
                    {
                        var productnames = productNameList.ElementAtOrDefault(index);
                        var quantity = quantityList.ElementAtOrDefault(index);

                        if (!string.IsNullOrEmpty(productnames) && !string.IsNullOrEmpty(quantity))
                        {
                            listProductNameWithQuantity.Add($"{productnames} -- {quantity}");
                        }
                    }
                    var cellAddress = $"F{i + 2}";
                    var userNameValidation = worksheet.DataValidations.AddListValidation(cellAddress);
                    userNameValidation.Formula.ExcelFormula = $"\"{string.Join(",", listProductNameWithQuantity)}\"";
                    userNameValidation.ShowErrorMessage = true;

                    if (listProductNameWithQuantity.Count > 0)
                    {
                        worksheet.Cells[i + 2, 6].Value = listProductNameWithQuantity[0];
                    }

                    worksheet.Cells[i + 2, 1].Value = orders[i].OrderId;
                    worksheet.Cells[i + 2, 2].Value = orders[i].FullName;
                    worksheet.Cells[i + 2, 3].Value = orders[i].Address;
                    worksheet.Cells[i + 2, 4].Value = orders[i].Amount;
                    worksheet.Cells[i + 2, 5].Value = orders[i].PaymentStatus;
                    //worksheet.Cells[i + 2, 6].Value = orders[i].ProductNames;
                }
                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
                var fileContents = package.GetAsByteArray();

                return File(fileContents, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "OrderReport.xlsx");
            }
        }

    }
}
