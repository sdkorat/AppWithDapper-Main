using AppWithDapper.Models;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stripe.Climate;
using System.Data;
using System.Data.Common;
using static iTextSharp.text.pdf.AcroFields;

namespace AppWithDapper.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CustomizationController : Controller
    {
        private readonly IDbConnection _context;
        public CustomizationController(IDbConnection context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var query = "SELECT TOP 1 * FROM Customization Where IsActive=0";
            var custom = _context.Query<Customization>(query);
            return View(custom);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateFile(int id, string fileType, IFormFile file,string text)
        {
            if (file ==null && text == null )
            {
                return RedirectToAction("Index");
            }

            var query = "SELECT * FROM Customization WHERE Id=@Id";
            var customization = await _context.QueryFirstOrDefaultAsync<Customization>(query, new { Id = id });
            if (customization == null)
            {
                return NotFound();
            }
            var fileName =string.Empty;
            if(file != null)
            {
                var uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                Directory.CreateDirectory(uploadPath);

                fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
                var filePath = Path.Combine(uploadPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }
            }
           

            switch (fileType)
            {
                case "Carousel1":
                    customization.Carousel1 = "/uploads/" + fileName;
                    break;
                case "Carousel2":
                    customization.Carousel2 = "/uploads/" + fileName;
                    break;
                case "Carousel3":
                    customization.Carousel3 = "/uploads/" + fileName;
                    break;
                case "Youtube1":
                    customization.Youtube1 = text;
                    break;
                case "Youtube2":
                    customization.Youtube2 = text;
                    break;
                case "Youtube3":
                    customization.Youtube3 = text;
                    break;
                default:
                    return BadRequest("Invalid file type.");
            }

            var updateQuery = @"UPDATE Customization 
                        SET Carousel1 = @Carousel1, Carousel2 = @Carousel2, Carousel3 = @Carousel3,Youtube1=@Youtube1,Youtube2=@Youtube2,Youtube3=@Youtube3
                        WHERE Id = @Id";
            await _context.ExecuteAsync(updateQuery, customization);

            return RedirectToAction("Index");
        }

    }
}
