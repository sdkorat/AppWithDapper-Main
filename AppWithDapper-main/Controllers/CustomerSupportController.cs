using AppWithDapper.Models;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Stripe.Climate;
using System.Data;
using System.Data.Common;
using System.Reflection.Metadata.Ecma335;
using System.Security.Claims;
using static Microsoft.ApplicationInsights.MetricDimensionNames.TelemetryContext;

namespace AppWithDapper.Controllers
{
    [Authorize]
    public class CustomerSupportController : Controller
    {
        private readonly IDbConnection _connection;
        public CustomerSupportController(IDbConnection connection)
        {
            _connection = connection;
        }
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }
        [HttpPost]
        public IActionResult Index(CustomerSupport supportData)
        {
            if (ModelState.IsValid)
            {
                supportData.UserId = Convert.ToInt32(User.Claims.FirstOrDefault(c => c.Type == "Id").Value);
                var query = @"INSERT INTO CustomerSupport (Name, Email, Phone, Subject, Message, CreatedAt,UserId,IsSolved) 
                          VALUES (@Name, @Email, @Phone, @Subject, @Message, @CreatedAt,@UserId,@IsSolved)";
                _connection.Execute(query, supportData);
                Console.WriteLine("saved successfully");
            }
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> GetAllCustomerSupport()
        {
            var query = @"SELECT * FROM CustomerSupport";
            var customerSupport = _connection.Query<CustomerSupport>(query).ToList();
            return View(customerSupport);
        }

        [HttpPost]
        public IActionResult UpdateStatus(int id, bool isSolved)
        {
            string query = "UPDATE CustomerSupport SET IsSolved = @IsSolved WHERE Id = @Id";
            
             _connection.Execute(query, new { Id = id, IsSolved = isSolved });
            return Json(new { success = true });
        }

        [HttpPost]
        public IActionResult CustomerReview(ProductReview model)
        {
            model.UserId = Convert.ToInt32(User.Claims.FirstOrDefault(c => c.Type == "Id").Value);

            var deleteQuery = @"DELETE FROM ProductReview WHERE ProductId = @ProductId AND UserId = @UserId";
            _connection.Execute(deleteQuery, new { ProductId = model.ProductId, UserId = model.UserId });

            var insertQuery = @"INSERT INTO ProductReview (ProductId, UserId, Rating, Review, CreatedAt)
                        VALUES (@ProductId, @UserId, @Rating, @Review, @CreatedAt)";
            _connection.Execute(insertQuery, model);

            Console.WriteLine("Review saved successfully");

            return RedirectToAction("Index", "ProductList");
        }

        public IActionResult GetAverageRating()
        {
            var query = @"SELECT ProductId, AVG(Rating) AS AverageRating
                          FROM ProductReview
                          GROUP BY ProductId";
            var avgRating= _connection.Query<ProductReview>(query).ToList();
            return View(avgRating);
        }
    }
}
