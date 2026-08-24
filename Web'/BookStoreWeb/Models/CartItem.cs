using System;
using System.Collections.Generic;

namespace BookStoreWeb.Models;

public partial class CartItem
{
    public int CartItemId { get; set; }

    public int CartId { get; set; }

    public int Amount { get; set; }

    public int BookId { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal SubTotal { get; set; }

    public bool IsActive { get; set; }

    public virtual Cart Cart { get; set; } = null!;
}
