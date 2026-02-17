namespace CubaTee.API.Printful.Models;

public record PrintfulConfig
{
    public required string ApiBaseUrl { get; set; }
    public required string ApiToken { get; set; }
    public required string StoreId { get; set; }
}