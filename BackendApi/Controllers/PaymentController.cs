using AppWithDapper.Services;
using BackendApi.Models;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using Stripe;
using Stripe.Checkout;
using static Microsoft.IO.RecyclableMemoryStreamManager;

namespace BackendApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PaymentController : ControllerBase
    {
        private readonly string _secretKey;
        public PaymentController(IConfiguration configuration)
        {
            _secretKey = configuration["Stripe:SecretKey"];
            StripeConfiguration.ApiKey = _secretKey;
        }
        [HttpPost("create-checkout-session")]
        public IActionResult CreateCheckoutSession([FromBody] CheckoutViewModel payload)
        {
            try
            {
                var orderId = Guid.NewGuid();
                var order = new
                {
                    OrderId = orderId,
                    FullName = payload.Address.FullName,
                    Address = payload.Address.Address,
                    Amount = payload.Cart.Sum(x => x.Price * x.Quantity),
                    PaymentStatus = "Pending",
                    CreatedAt = DateTime.Now,
                    IsDeleted = false
                };

                using (var connection = new SqlConnection("Server=CODEWORKS-04;Database=PracticeDB;User Id=sa;password=123;TrustServerCertificate=True;"))
                {
                    var orderQuery = @"INSERT INTO Orders (OrderId, FullName, Address, Amount, PaymentStatus, CreatedAt, IsDeleted) 
                      VALUES (@OrderId, @FullName, @Address, @Amount, @PaymentStatus, @CreatedAt, @IsDeleted)";
                    connection.Execute(orderQuery, order);

                    foreach (var item in payload.Cart)
                    {
                        var orderItem = new
                        {
                            OrderId = orderId,
                            ProductName = item.ProductName,
                            Quantity = item.Quantity,
                            Price = item.Price,
                            IsDeleted = false
                        };

                        var orderItemQuery = @"INSERT INTO OrderItems (OrderId, ProductName, Quantity, Price) 
                               VALUES (@OrderId, @ProductName, @Quantity, @Price)";
                        connection.Execute(orderItemQuery, orderItem);
                    }
                }

                var lineItems = payload.Cart.Select(product => new SessionLineItemOptions
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        UnitAmount = (long)(product.Price * 100), 
                        Currency = "usd",
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = product.ProductName
                        }
                    },
                    Quantity = product.Quantity
                }).ToList();

                var customerOptions = new CustomerCreateOptions
                {
                    Shipping = new ShippingOptions
                    {
                        Name = payload.Address.FullName,
                        Phone = payload.Address.PhoneNumber,
                        Address = new AddressOptions
                        {
                            Line1 = payload.Address.Address,
                            PostalCode = payload.Address.PostalCode
                        }
                    }
                };

                var customerService = new CustomerService();
                var customer = customerService.Create(customerOptions);

                var sessionOptions = new SessionCreateOptions
                {
                    Customer = customer.Id,
                    PaymentMethodTypes = new List<string>{
                       "card",
                       "us_bank_account",
                       "klarna",
                       },
                    LineItems = lineItems,
                    Mode = "payment",
                    SuccessUrl = "https://localhost:7075/Payment/Success?session_id={CHECKOUT_SESSION_ID}",
                    CancelUrl = "https://localhost:7075/Payment/Cancel",
                    Metadata = new Dictionary<string, string>
                      {
                          { "OrderId", orderId.ToString() },
                          { "FullName", payload.Address.FullName },
                          { "Address", payload.Address.Address },
                          { "Amount", payload.Cart.Sum(x => x.Price * x.Quantity).ToString() },
                          {"ProductName",string.Join(", ", payload.Cart.Select(x => x.ProductName))}
                      }
                };
                var sessionService = new SessionService();
                var session = sessionService.Create(sessionOptions);

                return Ok(new { sessionId = session.Id });
            }
            catch (StripeException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("stripewebhook")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> StripeWebhook()
        {
            var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();

            try
            {
                var stripeEvent = EventUtility.ConstructEvent(
                    json,
                    Request.Headers["Stripe-Signature"],
					"whsec_6649a64f56ac8d9bab9d43a66dd8f0359f7375fbbcbe4d1f013d0d8c2fe9e9ee"
				);

                if (stripeEvent.Type == "checkout.session.completed")
                {
                    var session = stripeEvent.Data.Object as Session;

                    // Retrieve OrderId from metadata
                    var orderId = Guid.Parse(session.Metadata["OrderId"]);

                    using (var connection = new SqlConnection("Server=CODEWORKS-04;Database=PracticeDB;User Id=sa;password=123;TrustServerCertificate=True;"))
                    {
                        var query = @"UPDATE Orders
                              SET PaymentStatus = 'Paid'
                              WHERE OrderId = @OrderId";
                        await connection.ExecuteAsync(query, new { OrderId = orderId });
                    }
                }

                return Ok();
            }
            catch (StripeException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

    }
}
