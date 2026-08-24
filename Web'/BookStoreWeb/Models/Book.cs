using System;
using System.Collections.Generic;

namespace BookStoreWeb.Models;

public partial class Book
{
    public int BookId { get; set; }

    public string BookName { get; set; } = null!;

    public string BookDesc { get; set; } = null!;

    public int CategoryId { get; set; }

    public string Author { get; set; } = null!;

    public string? Translator { get; set; }

    public string Publisher { get; set; } = null!;

    public DateOnly PublishDate { get; set; }

    public string? BookCover { get; set; }

    public string AltText { get; set; } = null!;

    public int Pages { get; set; }

    public decimal UnitPrice { get; set; }

    public int? DiscountId { get; set; }

    public int? Stock { get; set; }

    public int ReorderQuantity { get; set; }

    public int ReorderLevel { get; set; }

    public bool IsActive { get; set; }

    public virtual BookSale? BookSale { get; set; }

    public virtual Category Category { get; set; } = null!;

    public virtual Discount? Discount { get; set; }
}
