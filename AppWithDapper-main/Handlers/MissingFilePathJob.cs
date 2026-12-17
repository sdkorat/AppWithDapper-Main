using AppWithDapper.Models;
using AppWithDapper.Services.Email;
using AppWithDapper.Services.Product;
using Dapper;
using Microsoft.Extensions.Caching.Memory;
using System.Data;

namespace AppWithDapper.Handlers
{
    public class MissingFilePathJob
    {
        private readonly IEmailService _emailService;
        private readonly IProductRepository _productRepository;

        public MissingFilePathJob(IDbConnection context, IEmailService emailService,IProductRepository productRepository)
        {
            _emailService = emailService;
            _productRepository = productRepository;
        }

        public async Task ExecuteAsync()
        {
            var productList = await _productRepository.GetProductsAsync();
            var missingFileProducts = productList.Where(x => x.FilePath == null || x.FilePath == "");

            if (missingFileProducts.Any())
            {
                var emailContent = "The following products are missing images:\n\n" +
                           "ProductId   ProductName\n" +
                           "---------   -----------------------\n" +
                           string.Join("\n", missingFileProducts.Select(p => $"{p.ProductId,-10} {p.ProductName,-23}"));

                await _emailService.SendEmailAsync(
                    "test123786@mailinator.com", 
                    "Missing File Paths in Products",
                    emailContent
                );
            }
        }
    }
}
