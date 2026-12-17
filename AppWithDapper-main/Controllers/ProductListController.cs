using AppWithDapper.Handlers;
using AppWithDapper.Models;
using AppWithDapper.Services.Product;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Protocols.Configuration;
using System.Collections.Generic;
using System.Data;

namespace AppWithDapper.Controllers
{
    [Authorize]
    public class ProductListController : Controller
    {
        private readonly IProductRepository _productRepository;
        public ProductListController(IProductRepository productRepository)
        {
            _productRepository = productRepository;
        }
        public IActionResult Index()
        {
            List<int> savedProductIds = HttpContext.Session.GetObjectFromJson<List<int>>("SavedForLater") ?? new List<int>();
            int savedForLaterCount = savedProductIds.Count;
            ViewData["Title"] = "Customer Page";
            ViewData["MetaDescription"] = "Explore the features and benefits tailored for our valued customers.";
            ViewData["MetaKeywords"] = "customers, benefits, services, product";
            ViewBag.SavedForLaterCount = savedForLaterCount;
            ViewData["ShowCart"] = true;
            return View();
        }

        public async Task<IActionResult> GetProductImagesPartial(string category = "", string searchQuery = "", int page = 1, int pageSize = 20)
        {
            var productsQuery = new List<Products>();
            productsQuery = await _productRepository.GetProductsAsync();

            if (int.TryParse(category, out int categoryValue))
            {
                category = Enum.GetName(typeof(ProductType), categoryValue) ?? "Unknown";
            }

            if (!string.IsNullOrEmpty(category))
            {
                productsQuery = productsQuery.Where(p => p.Category == category).ToList();
            }

            if (!string.IsNullOrEmpty(searchQuery))
            {
                productsQuery = productsQuery.Where(p => p.ProductName.Contains(searchQuery, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            int totalProducts = productsQuery.Count();

            var paginatedProducts = productsQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.category = string.IsNullOrEmpty(category) ? "All Products" : category;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalProducts / pageSize);

            return PartialView("_ProductListPartial", paginatedProducts);
        }

        [HttpPost]
        public IActionResult SaveForLater(int productId)
        {
            var product = _productRepository.GetProductByIdAsync(productId);

            List<int> savedForLater = HttpContext.Session.GetObjectFromJson<List<int>>("SavedForLater") ?? new List<int>();

            if (!savedForLater.Contains(productId))
            {
                savedForLater.Add(productId);
                HttpContext.Session.SetObjectAsJson("SavedForLater", savedForLater);
            }

            return Json(new { success = true, count = savedForLater.Count });
        }


        public async Task<IActionResult> SavedForLater()
        {
            List<int> savedProductIds = HttpContext.Session.GetObjectFromJson<List<int>>("SavedForLater") ?? new List<int>();

            var savedProducts = new List<Products>();

            foreach (var id in savedProductIds)
            {
                var product = await _productRepository.GetProductByIdAsync(id);
                if (product != null)
                {
                    savedProducts.Add(product);
                }
            }

            return View(savedProducts);
        }

        [HttpPost]
        public IActionResult RemoveFromSavedForLater(int productId)
        {
            List<int> savedForLater = HttpContext.Session.GetObjectFromJson<List<int>>("SavedForLater") ?? new List<int>();

            if (savedForLater.Contains(productId))
            {
                savedForLater.Remove(productId);
                HttpContext.Session.SetObjectAsJson("SavedForLater", savedForLater);
            }

            return Json(new { success = true, count = savedForLater.Count });
        }
    }
}
