using System;
using System.Collections.Generic;

namespace BookStoreWeb.Models;

public partial class BookSale
{
    public int BookSalesId { get; set; }

    public int BookId { get; set; }

    public int? QuantitySold { get; set; }

    public decimal? TotalRevenue { get; set; }

    public virtual Book Book { get; set; } = null!;
}
