namespace CubaTee.API.Printful.Models;

public record PrintfulOrderItem
{
    public string VariantId { get; set; } = default!; // Printful catalog variant ID
    public int Quantity { get; set; }
    public decimal RetailPrice { get; set; }
    public string Name { get; set; } = default!;
}