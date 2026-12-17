using AppWithDapper.Models;
using AppWithDapper.Services.Product;
using AppWithDapper.Services.User;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Caching.Memory;
using OfficeOpenXml;
using OfficeOpenXml.DataValidation;
using Stripe.Climate;
using System.Data;

namespace AppWithDapper.Controllers
{
    [Authorize]
    public class ProductsController : Controller
    {
        private readonly IProductRepository _productRepository;
        private readonly IUserRepository _userRepository;

        public ProductsController(IProductRepository productRepository,IUserRepository userRepository)
        {
            _productRepository = productRepository;
            _userRepository = userRepository;
        }

        public async Task<IActionResult> Index()
        {
            var productsList = new List<Products>();
            return View(productsList);
        }

        [HttpGet]
		public async Task<IActionResult> GetProducts()
        {
            var products = await _productRepository.GetProductsAsync();
            return Json(new { data = products });
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Products product, IFormFile file)
        {
            if (file != null && file.Length > 0)
            {
                var uploadDirectory = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                Directory.CreateDirectory(uploadDirectory);

                var fileName = Path.GetFileNameWithoutExtension(file.FileName) + "_" + Guid.NewGuid() + Path.GetExtension(file.FileName);
                var filePath = Path.Combine(uploadDirectory, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                product.FilePath = $"/uploads/{fileName}";
            }
            if (int.TryParse(product.Category, out int categoryValue))
            {
                product.Category = Enum.GetName(typeof(ProductType), categoryValue) ?? "Unknown";
            }
            if (int.TryParse(product.ProductLable, out int lableValue))
            {
                product.ProductLable = Enum.GetName(typeof(ProductLable), lableValue) ?? "Unknown";
            }
            await _productRepository.CreateProductAsync(product);
            TempData["Message"] = "Product created successfully!";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(int id)
        {
            var product = await _productRepository.GetProductByIdAsync(id);
            return View(product);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Products product, IFormFile file)
        {
            if (file != null && file.Length > 0)
            {
                var uploadDirectory = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                Directory.CreateDirectory(uploadDirectory);

                var fileName = Path.GetFileNameWithoutExtension(file.FileName) + "_" + Guid.NewGuid() + Path.GetExtension(file.FileName);
                var filePath = Path.Combine(uploadDirectory, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                product.FilePath = $"/uploads/{fileName}";
            }

            await _productRepository.UpdateProductAsync(product);
            TempData["Message"] = "Product updated successfully!";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(int id)
        {
            await _productRepository.DeleteProductAsync(id);
            TempData["Message"] = "Product deleted successfully!";
            return RedirectToAction("Index");
        }

        public IActionResult ExportToExcel()
        {
            using (var package =new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Products");

                var headerColor = System.Drawing.Color.FromArgb(0, 0, 0);

                worksheet.Cells[1, 1].Value = "ProductName";
                worksheet.Cells[1, 2].Value = "Brand";
                worksheet.Cells[1, 3].Value = "Category";
                worksheet.Cells[1, 4].Value = "Price";
                worksheet.Cells[1, 5].Value = "Description";
                worksheet.Cells[1, 1,4,45].Style.Font.Bold = true;
                //category validate
                var enumValues = string.Join(",", Enum.GetValues(typeof(ProductType))
                                          .Cast<ProductType>()
                                          .Select(pt => pt.ToString())
                                          .ToArray());
                var categoryValidate = worksheet.DataValidations.AddListValidation("C2:C100");
                categoryValidate.Error = "please select category from the list";
                categoryValidate.Formula.ExcelFormula = $"\"{enumValues}\"";
                categoryValidate.ShowErrorMessage = true;
                categoryValidate.ErrorTitle = "Invalid Category";
                categoryValidate.Error = "Please select a category from the list.";
                categoryValidate.ErrorStyle = OfficeOpenXml.DataValidation.ExcelDataValidationWarningStyle.stop;

                //price validation
                var priceValidation = worksheet.DataValidations.AddDecimalValidation("D2:D100");
                priceValidation.Operator = ExcelDataValidationOperator.between;
                priceValidation.Formula2.ExcelFormula = "10000";
                priceValidation.Error = "please add the decimal value";
                priceValidation.ShowErrorMessage = true;

                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                var fileContents = package.GetAsByteArray();
                return File(fileContents, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Products.xlsx");

            }
        }

        public async Task<IActionResult> ExportToAllExcel()
        {
            var products = await _productRepository.GetProductsAsync();

            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Products");

                worksheet.Cells[1, 1].Value = "ProductId";
                worksheet.Cells[1, 2].Value = "ProductName";
                worksheet.Cells[1, 3].Value = "Brand";
                worksheet.Cells[1, 4].Value = "Category";
                worksheet.Cells[1, 5].Value = "Price";
                worksheet.Cells[1, 6].Value = "Description";
                worksheet.Cells["A1:F1"].Style.Font.Bold = true;
                for (int i = 0; i < products.Count; i++)
                {
                    worksheet.Cells[i + 2, 1].Value = products[i].ProductId;
                    worksheet.Cells[i + 2, 2].Value = products[i].ProductName;
                    worksheet.Cells[i + 2, 3].Value = products[i].Brand;
                    worksheet.Cells[i + 2, 4].Value = products[i].Category;
                    worksheet.Cells[i + 2, 5].Value = products[i].Price;
                    worksheet.Cells[i + 2, 6].Value = products[i].Description;
                }
                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
                var fileContents = package.GetAsByteArray();

                return File(fileContents, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Products.xlsx");
            }
        }


        public async Task<IActionResult> ExportCustomerReview()
        {
            var customerReview = await _productRepository.GetAvgCustomerReview();
            var products = await _productRepository.GetProductsAsync();
            var user = await _userRepository.GetAlluserAsync();
            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("CustomerReview");

                worksheet.Cells[1, 1].Value = "ProductId";
                worksheet.Cells[1, 2].Value = "ProductName";
                worksheet.Cells[1, 3].Value = "Avg Rating";
                worksheet.Cells[1, 4].Value = "Review By/Review";
                worksheet.Cells["A1:D1"].Style.Font.Bold = true;

                for (int i = 0; i < customerReview.Count; i++)
                {
                    var listUserNameWithReview = new List<string>();
                    var useridList = customerReview[i].UserIds.Split(',')
                                          .Select(id => id.Trim())
                                          .ToList();

                    var reviewsList = customerReview[i].Reviews.Split(',').Select(r => r.Trim()).ToList();

                    foreach (var (userId, index) in useridList.Select((userId, index) => (userId, index)))
                    {
                        var userName = user.FirstOrDefault(x => x.Id == Convert.ToInt32(userId))?.Name;
                        var review = reviewsList.ElementAtOrDefault(index);

                        if (!string.IsNullOrEmpty(userName) && !string.IsNullOrEmpty(review))
                        {
                            listUserNameWithReview.Add($"{userName} -- {review}");
                        }
                    }

                    var cellAddress = $"D{i + 2}";
                    var userNameValidation = worksheet.DataValidations.AddListValidation(cellAddress);
                    userNameValidation.Formula.ExcelFormula = $"\"{string.Join(",", listUserNameWithReview)}\"";
                    userNameValidation.ShowErrorMessage = true;

                    if (listUserNameWithReview.Count > 0)
                    {
                        worksheet.Cells[i + 2, 4].Value = listUserNameWithReview[0];
                    }

                    var productName = products.FirstOrDefault(c => c.ProductId == customerReview[i].ProductId)?.ProductName;
                    worksheet.Cells[i + 2, 1].Value = customerReview[i].ProductId;
                    worksheet.Cells[i + 2, 2].Value = productName;
                    worksheet.Cells[i + 2, 3].Value = customerReview[i].AverageRating;
                }

                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
                var fileContents = package.GetAsByteArray();

                return File(fileContents, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "CustomerReview.xlsx");
            }
        }

        [HttpPost]
        public async Task<IActionResult> ImportFromExcel(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                TempData["Message"] = "Please upload a valid file.";
                TempData["MessageType"] = "error";
                return RedirectToAction("Index");
            }

            var products = new List<Products>();
            var errorRows = new List<int>();
            int successCount = 0;


            using (var stream = new MemoryStream())
            {
                await file.CopyToAsync(stream);
                using (var package = new ExcelPackage(stream))
                {
                    var worksheet = package.Workbook.Worksheets[0];
                    if (worksheet.Dimension == null || worksheet.Dimension.End.Row <= 4)
                    {
                        TempData["Message"] = "Please add a minimum of 5 rows to proceed.";
                        TempData["MessageType"] = "error";
                        return RedirectToAction("Index");
                    }
                    // Validate headers
                    var expectedHeaders = new List<string>
                          {
                              "ProductName", "Brand", "Category", "Price", "Description"
                          };

                    var actualHeaders = new List<string>();
                    for (int col = 1; col <= expectedHeaders.Count; col++)
                    {
                        actualHeaders.Add(worksheet.Cells[1, col].Text.Trim());
                    }

                    if (!actualHeaders.SequenceEqual(expectedHeaders))
                    {
                        TempData["Message"] = "The file headers are invalid. Please download the correct template.";
                        TempData["MessageType"] = "error";
                        return RedirectToAction("Index");
                    }

                    var rowCount = worksheet.Dimension.Rows;

                    for (int row = 2; row <= rowCount; row++)
                    {
                        var product = new Products
                        {
                            ProductName = worksheet.Cells[row, 1].Text,
                            Brand = worksheet.Cells[row, 2].Text,
                            Category = worksheet.Cells[row, 3].Text,
                            Price = decimal.TryParse(worksheet.Cells[row, 4].Text, out var price) ? price : 0,
                            Description = worksheet.Cells[row, 5].Text
                        };

                        if (string.IsNullOrWhiteSpace(product.ProductName) ||
                            string.IsNullOrWhiteSpace(product.Brand) ||
                            string.IsNullOrWhiteSpace(product.Category) ||
                            product.Price <= 0)
                        {
                            errorRows.Add(row);
                            continue;
                        }

                        try
                        {
                            await _productRepository.CreateProductAsync(product);
                            successCount++;
                        }
                        catch (Exception)
                        {
                            errorRows.Add(row);
                        }
                    }
                }
            }

            if (successCount > 0 && errorRows.Count > 0)
            {
                TempData["SuccessOrFailure"] = $"{successCount} products were successfully created and invalid or missing data in rows:{string.Join(",", errorRows)}";
                TempData["MessageType"] = "SuccessOrFailure";
            }
            else if (errorRows.Count > 0)
            {
                TempData["Message"] = $"Products imported with errors. Invalid or missing data in rows: {string.Join(", ", errorRows)}";
                TempData["MessageType"] = "error";

            }
            else
            {
                TempData["Message"] = $"{successCount} products were successfully created.";
                TempData["MessageType"] = "success";
            }

            return RedirectToAction("Index");
        }
    }
}
