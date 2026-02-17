using CubaTee.API.Merchandise;

namespace CubaTee.API.Cart.Models;

public record Shirt(int MerchandiseId, int Quantity, ShirtSize ShirtSize);