using CubaTee.API.Merchandise;

namespace CubaTee.API.Cart.Models;

public record ClientCart
{
    public List<Shirt> Shirts { get; set; } = [];
}

public record CartItem(MerchandiseItem Item, int Quantity);