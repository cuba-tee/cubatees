using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CubaTee.API.Merchandise;

public enum ShirtColor
{
    Black,
    White,
    Red,
    Navy,
    Grey,
    Custom
}

public enum ShirtSize
{
    XS,
    S,
    M,
    L,
    XL,
    XXL,
    XXXL
}

public record MerchandiseItem
{
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public required long PriceInCents { get; set; }
    public required string Currency { get; set; } = "USD";

    public string? ThumbnailUrl { get; set; }
    public string RegularImageUrl { get; set; } = null!;
    public string? LargeImageUrl { get; set; }

    public List<MerchandiseImage> ImageUrls { get; set; } = [];
    public List<MerchandiseColor> Colors { get; set; } = [];
    public List<MerchandiseSize> Sizes { get; set; } = [];
    public List<MerchandiseVariant> Variants { get; set; } = [];
}

public record MerchandiseImage
{
    [Key] public int Id { get; set; }
    [Required] public string Url { get; set; } = default!;
    [ForeignKey(nameof(MerchandiseItem))] public int MerchandiseItemId { get; set; }
    public MerchandiseItem MerchandiseItem { get; set; } = default!;
}

public record MerchandiseColor
{
    [Key] public int Id { get; set; }
    [Required] public required ShirtColor Color { get; set; }
    [ForeignKey(nameof(MerchandiseItem))] public int MerchandiseItemId { get; set; }
    public MerchandiseItem MerchandiseItem { get; set; } = default!;
}

public record MerchandiseSize
{
    [Key] public int Id { get; set; }
    [Required] public required ShirtSize Size { get; set; }
    [ForeignKey(nameof(MerchandiseItem))] public int MerchandiseItemId { get; set; }
    public MerchandiseItem MerchandiseItem { get; set; } = default!;
}

public class MerchandiseVariant
{
    [Key] public int Id { get; set; }
    public required string Sku { get; set; }
    public required ShirtSize Size { get; set; }
    public required ShirtColor Color { get; set; }
    public string? ImageName { get; set; }
    public string? ImageUrl { get; set; }
    [ForeignKey(nameof(MerchandiseItem))] public int MerchandiseItemId { get; set; }
    public MerchandiseItem MerchandiseItem { get; set; } = default!;
}