using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using ReShareBlazorApp.Api.Date;
using ReShareBlazorApp.Api.Date.Enums;
using ReShareBlazorApp.Api.Interfaces.Services;
using ReShareBlazorApp.Shared;
using ReShareBlazorApp.Shared.DTOs;
using ReShareBlazorApp.Shared.Enums;
using System.Security.Claims;

namespace ReShareBlazorApp.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductController : ControllerBase
    {
        private readonly IProductService _productService;
        private readonly IActivityLogger _activityLogger;
        private readonly ReshareDbContext _context;
        public ProductController(IProductService productService, IActivityLogger activityLogger, ReshareDbContext context)
        {
            _productService = productService;
            _activityLogger = activityLogger;
            _context = context;
        }

        [Authorize]
        [HttpPost("addProduct")]
        public async Task<IActionResult> AddProduct(ProductDTO product)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out var id))
                return Unauthorized();

            product.UserId = id;

            var imagesError = _productService.ValidateImages(product.Images);

            if (imagesError != null)
                return BadRequest(imagesError);

            var result = await _productService.AddProductAsync(product);

            if (!result.HasValue)
                return BadRequest();

            await _activityLogger.LogAsync(User, ActivityActions.ProductAdded,
                $"Dodano ogłoszenie „{product.Name}”", "Product");
            return Ok(new { id = result.Value });
        }


        [Authorize]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateProduct(int id, ProductUpdateDTO product)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userId, out var currentUserId))
                return Unauthorized();

            var result = await _productService.UpdateProductAsync(id, currentUserId, product);
            if (!result)
                return NotFound();

            await _activityLogger.LogAsync(User, ActivityActions.ProductUpdated,
                $"Zmieniono ogłoszenie „{product.Name}” (id: {id})", "Product", id);

            return NoContent();
        }

        [Authorize]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userId, out var currentUserId))
                return Unauthorized();

            var result = await _productService.DeleteProductAsync(id, currentUserId);
            if (!result)
                return NotFound();

            await _activityLogger.LogAsync(User, ActivityActions.ProductDeleted,
                $"Usunięto ogłoszenie (id: {id})", "Product", id);

            return NoContent();
        }

        [Authorize]
        [HttpPost("{id:int}/sold")]
        public async Task<IActionResult> MarkAsSold(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userId, out var currentUserId))
                return Unauthorized();

            var result = await _productService.MarkAsSoldAsync(id, currentUserId);
            if (!result)
                return NotFound();

            return NoContent();
        }

        [Authorize]
        [HttpGet("favorites")]
        public async Task<ActionResult<List<ProductDTO>>> GetFavorites()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userId, out var currentUserId))
                return Unauthorized();

            return Ok(await _productService.GetFavoritesAsync(currentUserId));
        }

        [Authorize]
        [HttpGet("favorites/ids")]
        public async Task<ActionResult<List<int>>> GetFavoriteIds()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userId, out var currentUserId))
                return Unauthorized();

            return Ok(await _productService.GetFavoriteIdsAsync(currentUserId));
        }

        // Przełącza gwiazdkę: dodaje do ulubionych albo usuwa z ulubionych.
        [Authorize]
        [HttpPost("{id:int}/favorite")]
        public async Task<ActionResult<FavoriteToggleDTO>> ToggleFavorite(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userId, out var currentUserId))
                return Unauthorized();

            var product = await _context.Products
                .AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => new { p.UserId })
                .FirstOrDefaultAsync();

            if (product == null)
                return NotFound();

            if (product.UserId == currentUserId)
                return BadRequest("Nie możesz dodać własnego ogłoszenia do ulubionych.");

            var isFavorite = await _productService.ToggleFavoriteAsync(currentUserId, id);
            if (isFavorite == null)
                return NotFound();

            return Ok(new FavoriteToggleDTO { IsFavorite = isFavorite.Value });
        }

        [HttpGet("stats")]
        public async Task<ActionResult<CompletedStatsDTO>> GetCompletedStats()
        {
            var stats = await _productService.GetCompletedStatsAsync();
            return Ok(stats);
        }

        [HttpGet]
        public async Task<ActionResult<List<ProductDTO>>> GetProducts(
        [FromQuery] int number = 5,
        [FromQuery] ProductCategory? category = null,
        [FromQuery] string? q = null,
        [FromQuery] string? lokalizacja = null,
        [FromQuery] decimal? cenaMin = null,
        [FromQuery] decimal? cenaMax = null,
         [FromQuery] string? sortowanie = null,
         [FromQuery] int? userId = null,
         [FromQuery] ProductType? type = null)
        {
            // Endpoint jest publiczny: number <= 0 oznaczało "wszystko" bez limitu.
            // Zostawiamy to zachowanie, ale z górnym limitem ochronnym.
            const int MaxProducts = 1000;
            if (number <= 0 || number > MaxProducts)
                number = MaxProducts;

            var products = await _productService.GetProductsAsync(
                number,
                category,
                q,
                lokalizacja,
                cenaMin,
                cenaMax,
                sortowanie,
                userId,
                type
            );

            return Ok(products);
        }
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ProductDTO>> GetProduct(int id)
        {
            var product = await _productService.GetProductById(id);

            if (product == null)
                return NotFound();

            return Ok(product);
        }
        [HttpGet("image/{id:int}")]
        [ResponseCache(Duration = 86400, Location = ResponseCacheLocation.Any)]
        public async Task<IActionResult> GetImage(int id)
        {
            var image = await _productService.GetImageAsync(id);

            if (image == null)
                return NotFound();

            return File(image.Data, image.ContentType);
        }
        [HttpGet("searchLocations")]
        public async Task<ActionResult<List<LocationDTO>>> SearchLocations(
          [FromQuery] string query)
        {
            if (string.IsNullOrWhiteSpace(query) || query.Trim().Length < 2)
                return Ok(new List<LocationDTO>());
            var locations = await _productService.GetLocationsAsync(query);
            return Ok(locations);
        }

    }
}
