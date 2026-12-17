using AppWithDapper.Services.Email;
using AppWithDapper.Services.Orders;
using Dapper;
using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.draw;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Stripe;
using Stripe.Checkout;
using System.Drawing.Printing;

namespace AppWithDapper.Controllers
{
    [Authorize]
    public class PaymentController : Controller
    {
        private readonly string _secretKey;
        private readonly IEmailService _emailService;
        private readonly IOrderRepository _order;

        public PaymentController(IConfiguration configuration,IEmailService emailservice,IOrderRepository order)
        {
            _secretKey = configuration["Stripe:SecretKey"];
            _emailService = emailservice;
            _order = order;
        }
        public IActionResult Index()
        {
            return View();
        }
        [HttpGet("Payment/Success")]
        public async Task<IActionResult> Success()
        {
            var sessionId = Request.Query["session_id"];

            try
            {
                StripeConfiguration.ApiKey = _secretKey;
                var sessionService = new SessionService();
                var session = sessionService.Get(sessionId);

                var pdfContent = GenerateInvoicePdf(session);

                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "invoices", $"Invoice_{session.Metadata["OrderId"]}.pdf");
                System.IO.File.WriteAllBytes(filePath, pdfContent);
                ViewData["InvoicePath"] = filePath;
                var orderId = Guid.Parse(session.Metadata["OrderId"]);
                var orders =await _order.GetOrderByIdAsync(orderId);

                if (orders != null && orders.PaymentStatus == "Paid")
                {
                    var emailSend = session.CustomerDetails.Email;
                    _emailService.SendEmailAsync(session.CustomerDetails.Email, "Order Confirmation", "your order has successfully created and deleverd within 3-7 working days,if not please contact us.");
                }

                return View();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        private byte[] GenerateInvoicePdf(Session session)
        {
            using (var memoryStream = new MemoryStream())
            {
                var document = new Document(PageSize.A4);
                PdfWriter.GetInstance(document, memoryStream);

                document.Open();

                var headerFont = new Font(Font.FontFamily.HELVETICA, 16, Font.BOLD);
                var subHeaderFont = new Font(Font.FontFamily.HELVETICA, 12, Font.BOLD);
                var normalFont = new Font(Font.FontFamily.HELVETICA, 10);

                document.Add(new Paragraph("INVOICE", headerFont) { Alignment = Element.ALIGN_CENTER });
                document.Add(new Paragraph($"Order ID: {session.Metadata["OrderId"]}", subHeaderFont) { Alignment = Element.ALIGN_LEFT });
                document.Add(new Paragraph($"Date: {DateTime.Now:MM/dd/yyyy}", normalFont) { Alignment = Element.ALIGN_RIGHT });

                document.Add(new Chunk(new LineSeparator()));

                document.Add(new Paragraph("Customer Information", subHeaderFont) { Alignment = Element.ALIGN_LEFT });
                document.Add(new Paragraph($"Full Name: {session.Metadata["FullName"]}", normalFont) { Alignment = Element.ALIGN_LEFT });
                document.Add(new Paragraph($"Address: {session.Metadata["Address"]}", normalFont) { Alignment = Element.ALIGN_LEFT });
                document.Add(new Chunk(new LineSeparator()));

                var table = new PdfPTable(4)
                {
                    WidthPercentage = 100
                };
                table.SetWidths(new float[] { 4f, 2f, 2f, 2f });

                // Table header
                table.AddCell(new PdfPCell(new Phrase("Item", subHeaderFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Border = PdfPCell.BOTTOM_BORDER });
                table.AddCell(new PdfPCell(new Phrase("Quantity", subHeaderFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Border = PdfPCell.BOTTOM_BORDER });
                table.AddCell(new PdfPCell(new Phrase("Price", subHeaderFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Border = PdfPCell.BOTTOM_BORDER });
                table.AddCell(new PdfPCell(new Phrase("Total", subHeaderFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Border = PdfPCell.BOTTOM_BORDER });

                decimal subtotal = 0;

                var orderId = Guid.Parse(session.Metadata["OrderId"]);
                using (var connection = new SqlConnection("Server=CODEWORKS-04;Database=PracticeDB;User Id=sa;Password=123;TrustServerCertificate=True;"))
                {
                    var orderItemsQuery = @"SELECT ProductName, Quantity, Price FROM OrderItems WHERE OrderId = @OrderId AND IsDeleted = 0";
                    var orderItems = connection.Query(orderItemsQuery, new { OrderId = orderId });

                    foreach (var item in orderItems)
                    {
                        string productName = item.ProductName;
                        int quantity = item.Quantity;
                        decimal price = item.Price;
                        decimal total = quantity * price;
                        subtotal += total;

                        table.AddCell(new PdfPCell(new Phrase(productName, normalFont)) { HorizontalAlignment = Element.ALIGN_LEFT });
                        table.AddCell(new PdfPCell(new Phrase(quantity.ToString(), normalFont)) { HorizontalAlignment = Element.ALIGN_CENTER });
                        table.AddCell(new PdfPCell(new Phrase($"${price}", normalFont)) { HorizontalAlignment = Element.ALIGN_RIGHT });
                        table.AddCell(new PdfPCell(new Phrase($"${total}", normalFont)) { HorizontalAlignment = Element.ALIGN_RIGHT });
                    }
                }

                document.Add(table);

                document.Add(new Chunk(new LineSeparator()));

                document.Add(new Paragraph($"Subtotal: ${subtotal:F2}", subHeaderFont));
                decimal tax = 0; 
                document.Add(new Paragraph($"Tax: ${tax:F2}", subHeaderFont));
                document.Add(new Paragraph($"Total: ${subtotal + tax:F2}", subHeaderFont));

                document.Add(new Chunk(new LineSeparator()));

                document.Add(new Paragraph("Thank you for your purchase!", normalFont) { Alignment = Element.ALIGN_CENTER });
                document.Add(new Paragraph("If you have any questions, please contact us.", normalFont) { Alignment = Element.ALIGN_CENTER });

                document.Close();

                return memoryStream.ToArray();
            }
        }

    }
}
