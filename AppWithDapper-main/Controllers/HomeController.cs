using AppWithDapper.Models;
using Dapper;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Diagnostics;

namespace AppWithDapper.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IDbConnection _context;

        public HomeController(ILogger<HomeController> logger,IDbConnection context)
        {
            _logger = logger;
            _context = context;
        }

        public IActionResult Index()
        {
            var query = "SELECT TOP 1 * FROM Customization Where IsActive=0";
            var custom = _context.Query<Customization>(query);
            return View(custom);         
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Error()
        {
            var exceptionMessage = HttpContext.Session.GetString("ExceptionMessage");
            var stackTrace = HttpContext.Session.GetString("StackTrace");

            HttpContext.Session.Remove("ExceptionMessage");
            HttpContext.Session.Remove("StackTrace");

            ViewBag.ExceptionMessage = exceptionMessage;
            ViewBag.StackTrace = stackTrace;
            return View();
        }

        [HttpPost]
        public IActionResult SetLanguage(string culture)
        {
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) }
            );

            return Redirect(Request.Headers["Referer"].ToString());
        }
    }
}
