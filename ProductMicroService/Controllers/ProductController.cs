using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using ProductMicroService.Models;
using System.Drawing;
using System.Text.Json;
using TestWebApi.Data;

namespace ProductMicroService.Controllers
{
    [Route("/api/product/[controller]")]
    [ApiController]
    public class ProductController : ControllerBase
    {
        private readonly IHubContext<MessageHub> _hubContext;
        private readonly IDistributedCache _cache;
        private readonly ILogger<ProductController> _logger;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;


        public ProductController(IHubContext<MessageHub> hubContext, IDistributedCache cache, ILogger<ProductController> logger,ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _hubContext = hubContext;
            _cache = cache;
            _logger = logger;
            _context = context;
            _environment = environment;
        }

        [HttpGet]
        public string index()
        {
            return "All Product show";
        }

        [HttpPost("show")]

        public IActionResult show([FromBody] string message)
        {
    
            _hubContext.Clients.All.SendAsync("ReceiveMessage", message);
            return Ok(message);
        }

        [HttpGet("dbShow")]

        public async Task<IActionResult> ShowAllProducts()
        {
            var products = await _context.Products
             .OrderBy(p => p.Id) // Order by Id for consistency
             .Take(100) // Limit to first 100 products
             .ToListAsync();
            return Ok(products);
        }


        [HttpGet("pagination")]
        public async Task<IActionResult> ProductPaginationAsync([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {
            // Validate pagination parameters
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1) pageSize = 10;

            // Get total count of products
            var totalRecords = 10000;

            // Calculate total pages
            var totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);

            var query = _context.Products
        .AsNoTracking()
        .OrderBy(p => p.Id)
        .Skip((pageNumber - 1) * pageSize)
        .Take(pageSize);

            var products = await query.ToListAsync();

            // Create response with pagination metadata
            var response = new
            {
                Data = products,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages
            };

            return Ok(response);
        }

        [HttpGet("all")]
        public async Task<IActionResult> GetProducts()
        {
            string cacheKey = "productList";
            string? serializedData = await _cache.GetStringAsync(cacheKey);

            if (!string.IsNullOrEmpty(serializedData))
            {
                _logger.LogInformation("⏪ Fetched from Redis Cache.");
                var products = JsonSerializer.Deserialize<List<Product>>(serializedData);
                return Ok(products);
            }

            _logger.LogInformation("⏩ No cache. Simulating DB call...");

            // Simulated DB result
            var dbProducts = await _context.Products
             .OrderBy(p => p.Id) // Order by Id for consistency
             .Take(1000) // Limit to first 100 products
             .ToListAsync();

            var serialized = JsonSerializer.Serialize(dbProducts);

            await _cache.SetStringAsync(
                cacheKey,
                serialized,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
                });

            return Ok(dbProducts);
        }

        [HttpPost]
        public async Task<IActionResult> CreateProduct([FromBody] CreateProductDTO productDto)
        {
            var product = new Product
            {
                Name = productDto.Name,
                Description = productDto.Description,
                Price = productDto.Price,
                Quantity = productDto.Quantity,
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return Ok(product);
        }

        [HttpDelete("remove/{key}")]
        public async Task<IActionResult> RemoveCacheKey(string key)
        {
            await _cache.RemoveAsync(key);
            return Ok($"Cache key '{key}' removed.");
        }


        [HttpPost("create-sample-products-excel")]
        public IActionResult CreateSampleProductsExcel([FromQuery] string fileName = "products.xlsx")
        {
            try
            {
                var filePath = Path.Combine(_environment.WebRootPath, "files", fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(filePath));

                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add("Products");

                // Headers
                worksheet.Cell(1, 1).Value = "Name";
                worksheet.Cell(1, 2).Value = "Description";
                worksheet.Cell(1, 3).Value = "Price";
                worksheet.Cell(1, 4).Value = "Quantity";

                // Sample data
                var products = new[]
                {
                new { Name = "Laptop Dell XPS 13", Description = "High-performance ultrabook with Intel i7 processor", Price = 1299.99m, Quantity = 15 },
                    new { Name = "iPhone 15 Pro", Description = "Latest Apple smartphone with A17 Pro chip", Price = 999.99m, Quantity = 25 },
                    new { Name = "Samsung Galaxy S24", Description = "Android flagship phone with AI features", Price = 899.99m, Quantity = 20 },
                    new { Name = "MacBook Air M2", Description = "Apple laptop with M2 chip and 13-inch display", Price = 1199.99m, Quantity = 12 },
                    new { Name = "Sony WH-1000XM5", Description = "Wireless noise-canceling headphones", Price = 399.99m, Quantity = 30 },
                    new { Name = "iPad Pro 12.9", Description = "Professional tablet with M2 chip", Price = 1099.99m, Quantity = 8 },
                    new { Name = "AirPods Pro 2", Description = "Apple wireless earbuds with active noise cancellation", Price = 249.99m, Quantity = 50 },
                    new { Name = "Nintendo Switch OLED", Description = "Gaming console with OLED screen", Price = 349.99m, Quantity = 18 },
                    new { Name = "Apple Watch Series 9", Description = "Smartwatch with health and fitness tracking", Price = 429.99m, Quantity = 22 },
                    new { Name = "Surface Pro 9", Description = "Microsoft 2-in-1 laptop tablet", Price = 999.99m, Quantity = 10 },
                    new { Name = "Canon EOS R5", Description = "Professional mirrorless camera", Price = 3899.99m, Quantity = 5 },
                    new { Name = "Google Pixel 8 Pro", Description = "Android phone with advanced AI photography", Price = 999.99m, Quantity = 15 },
                    new { Name = "Tesla Model Y Charger", Description = "Home charging station for Tesla vehicles", Price = 499.99m, Quantity = 8 },
                    new { Name = "Dyson V15 Detect", Description = "Cordless vacuum cleaner with laser detection", Price = 749.99m, Quantity = 12 },
                    new { Name = "KitchenAid Stand Mixer", Description = "Professional 5-quart stand mixer", Price = 379.99m, Quantity = 6 },
                    new { Name = "LG OLED C3 55\"", Description = "55-inch OLED 4K Smart TV", Price = 1399.99m, Quantity = 7 },
                    new { Name = "Bose QuietComfort 45", Description = "Wireless noise-canceling headphones", Price = 329.99m, Quantity = 20 },
                    new { Name = "Amazon Echo Show 15", Description = "Smart display with Alexa", Price = 249.99m, Quantity = 14 },
                    new { Name = "Fitbit Charge 6", Description = "Advanced fitness and health tracker", Price = 159.99m, Quantity = 35 },
                    new { Name = "JBL Charge 5", Description = "Portable Bluetooth speaker", Price = 179.99m, Quantity = 25 },
                    new { Name = "Roku Ultra 4K", Description = "4K streaming media player", Price = 99.99m, Quantity = 30 },
                    new { Name = "Instant Pot Duo 7-in-1", Description = "Multi-use pressure cooker", Price = 89.99m, Quantity = 18 },
                    new { Name = "Ring Video Doorbell Pro", Description = "Smart doorbell with HD video", Price = 249.99m, Quantity = 16 },
                    new { Name = "Oculus Quest 3", Description = "VR headset for gaming and entertainment", Price = 499.99m, Quantity = 9 },
                    new { Name = "Garmin Forerunner 955", Description = "GPS running smartwatch", Price = 499.99m, Quantity = 11 }
               };

                for (int i = 0; i < products.Length; i++)
                {
                    var row = i + 2;
                    worksheet.Cell(row, 1).Value = products[i].Name;
                    worksheet.Cell(row, 2).Value = products[i].Description;
                    worksheet.Cell(row, 3).Value = products[i].Price;
                    worksheet.Cell(row, 4).Value = products[i].Quantity;
                }

                // Formatting
                var headerRange = worksheet.Range(1, 1, 1, 4);
                headerRange.Style.Font.Bold = true;
                worksheet.Columns().AdjustToContents();

                workbook.SaveAs(filePath);

                return Ok(new
                {
                    Success = true,
                    Message = $"Excel file '{fileName}' created successfully.",
                    FilePath = filePath
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Success = false, Message = "Error creating Excel file", Error = ex.Message });
            }
        }


        [HttpGet("download-sample-glaccounts")]
        public IActionResult DownloadSampleGlAccountsTemplate()
        {
            // Define 5 sample DTO records
            var sampleList = new List<CreateGlAccountDTO>
    {
        new CreateGlAccountDTO {
            Glcode = "100001", AccountName = "Cash – Main Branch",
            AccountTypeProfileId = Guid.NewGuid(), Description = "Primary cash account",
            IsDetailAccountUsage = true, ManualEntriesAllowed = true
        },
        new CreateGlAccountDTO {
            Glcode = "200010", AccountName = "Accounts Payable",
            AccountTypeProfileId = Guid.NewGuid(), Description = "Supplier obligations",
            IsCrossingAccount = false
        },
        new CreateGlAccountDTO {
            Glcode = "300025", AccountName = "Revenue – Product Sales",
            AccountTypeProfileId = Guid.NewGuid(), Description = "Sales revenue",
            ManualEntriesAllowed = false
        },
        new CreateGlAccountDTO {
            Glcode = "400100", AccountName = "Expense – Utilities",
            AccountTypeProfileId = Guid.NewGuid(), Description = "Office utility expenses",
            IsDetailAccountUsage = true
        },
        new CreateGlAccountDTO {
            Glcode = "500230", AccountName = "Equity – Retained Earnings",
            AccountTypeProfileId = Guid.NewGuid(), Description = "Accumulated retained earnings"
        }
    };

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("GLAccounts");

            ws.Cell("A1").InsertTable(sampleList, "GLAccountsTable", true);
            ws.Columns().AdjustToContents();
            ws.Table("GLAccountsTable").ShowAutoFilter = true;

            using var ms = new MemoryStream();
            workbook.SaveAs(ms);
            ms.Position = 0;

            return File(
                ms.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "SampleGLAccounts.xlsx"
            );
        }


        [HttpPost("import-excel")]
        public async Task<IActionResult> ImportExcel(IFormFile file)
        {
            if (file == null || file.Length == 0 || Path.GetExtension(file.FileName).ToLower() != ".xlsx")
                return BadRequest("Please upload a valid .xlsx file.");

            var products = new List<Product>();
            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            using var workbook = new XLWorkbook(stream);
            var worksheet = workbook.Worksheets.FirstOrDefault();
            if (worksheet == null)
                return BadRequest("Worksheet is missing.");

            var rows = worksheet.RowsUsed().Skip(1); // skip header
            foreach (var row in rows)
            {
                var name = row.Cell(1).GetString().Trim();
                var desc = row.Cell(2).GetString().Trim();

                decimal price = 0;
                row.Cell(3).TryGetValue(out price);

                int qty = 0;
                row.Cell(4).TryGetValue(out qty);

                if (string.IsNullOrWhiteSpace(name))
                    continue;

                products.Add(new Product
                {
                    Name = name,
                    Description = desc,
                    Price = price,
                    Quantity = qty,
                    CreatedAt = DateTime.UtcNow
                });
            }

            if (!products.Any())
                return BadRequest("No valid product rows found to import.");

            _context.Products.AddRange(products);
            await _context.SaveChangesAsync();

            return Ok(new { Success = true, Imported = products.Count });
        }
    


}
}
