namespace CubaTee.API.Printful.Models;

public record PrintfulRecipient
{
    public string Name { get; set; } = default!;
    public string Address1 { get; set; } = default!;
    public string City { get; set; } = default!;
    public string StateCode { get; set; } = default!;
    public string CountryCode { get; set; } = default!;
    public string Zip { get; set; } = default!;
}