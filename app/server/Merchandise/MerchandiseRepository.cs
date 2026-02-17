using CubaTee.API.Controllers;
using CubaTee.API.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CubaTee.API.Merchandise;

public interface IMerchandiseRepository
{
    Task<List<MerchandiseItem>> GetAllMerchandise();
    Task<MerchandiseItem?> GetById(int merchandiseId);
    Task<MerchandiseItem> CreateMerchandise(CreateMerchandiseCommand command);
}

public class MerchandiseRepository(CubaTeeDbContext db) : IMerchandiseRepository
{
    public async Task<List<MerchandiseItem>> GetAllMerchandise()
        => await db.MerchandiseItems
            .Include(m => m.Sizes)
            .Include(m => m.Colors)
            .Include(m => m.ImageUrls)
            .ToListAsync();

    public Task<MerchandiseItem?> GetById(int merchandiseId)
        => Task.FromResult(db.MerchandiseItems.FirstOrDefault(m => m.Id == merchandiseId));

    public async Task<MerchandiseItem> CreateMerchandise(CreateMerchandiseCommand command)
    {
        MerchandiseItem item = new()
        {
            Name = command.Name,
            Description = command.Description,
            PriceInCents = command.PriceInCents,
            Currency = command.Currency,
            ThumbnailUrl = command.ThumbnailUrl,
            RegularImageUrl = command.RegularImageUrl,
            LargeImageUrl = command.LargeImageUrl,
            ImageUrls = [.. command.ImageUrls.Select(url => new MerchandiseImage { Url = url })],
            Colors = [.. command.Colors.Select(color => new MerchandiseColor { Color = color })],
            Sizes = [.. command.Sizes.Select(size => new MerchandiseSize { Size = size })]
        };

        db.MerchandiseItems.Add(item);
        await db.SaveChangesAsync();

        var variants = GenerateVariants(item.Id, command.Sizes, command.Colors);
        db.MerchandiseVariants.AddRange(variants);

        await db.SaveChangesAsync();
        return item;
    }

    private static List<MerchandiseVariant> GenerateVariants(int productId, List<ShirtSize> sizes, List<ShirtColor> colors)
    {
        List<MerchandiseVariant> variants = [];

        foreach (var size in sizes)
        {
            foreach (var color in colors)
            {
                var sizePart = size.ToString().ToUpperInvariant();
                var colorPart = color.ToString().ToUpperInvariant();
                var sku = $"{productId}-{sizePart}-{colorPart}";

                variants.Add(new()
                {
                    Sku = sku,
                    Color = color,
                    Size = size,
                    MerchandiseItemId = productId,
                });
            }
        }

        return variants;
    }

    private static readonly List<MerchandiseItem> Merchandise =
    [
        new MerchandiseItem
        {
            Id = 1,
            Name = "Havana Breeze",
            Description = "Lightweight and breathable, the Havana Breeze is your go-to for warm days and rooftop nights. Features a relaxed fit, coconut buttons, and a bold tropical print.",
            PriceInCents = 4200,
            Currency = "usd",
            ThumbnailUrl = "https://your-bucket.s3.amazonaws.com/images/cuban_001_thumb.jpg",
            RegularImageUrl = "https://your-bucket.s3.amazonaws.com/images/cuban_001_medium.jpg",
            LargeImageUrl = "https://your-bucket.s3.amazonaws.com/images/cuban_001_large.jpg"
        },
        new MerchandiseItem
        {
            Id = 2,
            Name = "Sunset Palms",
            Description = "Feel the heat of golden hour with the Sunset Palms shirt — crafted from premium cotton-linen blend and detailed with vintage palm leaf embroidery.",
            PriceInCents = 4500,
            Currency = "usd",
            ThumbnailUrl = "https://your-bucket.s3.amazonaws.com/images/cuban_002_thumb.jpg",
            RegularImageUrl = "https://your-bucket.s3.amazonaws.com/images/cuban_002_medium.jpg",
            LargeImageUrl = "https://your-bucket.s3.amazonaws.com/images/cuban_002_large.jpg"
        },
        new MerchandiseItem
        {
            Id = 3,
            Name = "Coastal Classic",
            Description = "Inspired by old Havana charm, the Coastal Classic is timeless and effortless. Subtle pinstripes, a crisp collar, and soft pastel tones bring refined island vibes.",
            PriceInCents = 4700,
            Currency = "usd",
            ThumbnailUrl = "https://your-bucket.s3.amazonaws.com/images/cuban_003_thumb.jpg",
            RegularImageUrl = "https://your-bucket.s3.amazonaws.com/images/cuban_003_medium.jpg",
            LargeImageUrl = "https://your-bucket.s3.amazonaws.com/images/cuban_003_large.jpg"
        },
        new MerchandiseItem
        {
            Id = 4,
            Name = "Midnight Mojito",
            Description = "Designed for evening escapades, the Midnight Mojito combines deep navy hues with contrasting stitching and a silky-smooth feel for unforgettable nights.",
            PriceInCents = 4800,
            Currency = "usd",
            ThumbnailUrl = "https://your-bucket.s3.amazonaws.com/images/cuban_004_thumb.jpg",
            RegularImageUrl = "https://your-bucket.s3.amazonaws.com/images/cuban_004_medium.jpg",
            LargeImageUrl = "https://your-bucket.s3.amazonaws.com/images/cuban_004_large.jpg"
        },
    ];
}
