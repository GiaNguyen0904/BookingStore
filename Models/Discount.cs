using System;
using System.Collections.Generic;

namespace BookStoreWeb.Models;

public partial class Discount
{
    public int DiscountId { get; set; }

    public string? DiscountName { get; set; }

    public decimal? DiscountPercentage { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<Book> Books { get; set; } = new List<Book>();
}
