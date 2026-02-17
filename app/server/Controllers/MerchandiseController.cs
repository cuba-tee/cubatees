using CubaTee.API.Infrastructure;
using CubaTee.API.Merchandise;
using CubaTee.API.Printful;
using CubaTee.API.Stripe;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stripe;

namespace CubaTee.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MerchandiseController(
    IMerchandiseRepository merchandiseRepository,
    IStripeService stripeService,
    IPrintfulService printfulService,
    CubaTeeDbContext dbContext) : ControllerBase
{
    [HttpGet("/get-all-merchandise")]
    public async Task<List<MerchandiseItem>> GetMerchandise()
        => await merchandiseRepository.GetAllMerchandise();

    [HttpGet("/get-merchandise/{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await dbContext.MerchandiseItems
            .Include(m => m.ImageUrls)
            .Include(m => m.Colors)
            .Include(m => m.Sizes)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (item == null)
            return NotFound();

        return Ok(item);
    }

    [HttpGet("/get-stripe-products")]
    public async Task<List<Product>> GetStripeProducts()
        => await stripeService.GetProducts();

    [HttpGet("/get-printful-products")]
    public async Task<List<PrintfulProduct>> GetPrintfulProducts()
        => await printfulService.GetProducts();

    [HttpPost("/create-merchandise")]
    public async Task<IActionResult> CreateMerchandiseItem([FromBody] CreateMerchandiseCommand command)
    {
        MerchandiseItem item = await merchandiseRepository.CreateMerchandise(command);
        StripeProductId stripeProduct = await stripeService.CreateStripeProduct(item);
        Result<PrintfulProductLite> printfulProduct = await printfulService.CreateProduct(item);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }
}

public class CreateMerchandiseCommand
{
    public required string Name { get; set; } = default!;
    public required string Description { get; set; } = default!;
    public required int PriceInCents { get; set; }
    public string Currency { get; set; } = "USD";

    public string? ThumbnailUrl { get; set; }
    public string RegularImageUrl { get; set; } = null!;
    public string? LargeImageUrl { get; set; }

    public List<string> ImageUrls { get; set; } = [];
    public List<ShirtColor> Colors { get; set; } = [];
    public List<ShirtSize> Sizes { get; set; } = [];
}