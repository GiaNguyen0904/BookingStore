using BookStoreWeb.Areas.Identity.Data;
using System;
using System.Collections.Generic;

namespace BookStoreWeb.Models;

public partial class Cart
{
    public int CartId { get; set; }

    public bool IsActive { get; set; }

    public DateOnly CartDate { get; set; }

    public decimal TotalPrice { get; set; }

    public string? AspNetUserId { get; set; }

    public bool IsAnonymous { get; set; }

    public virtual ApplicationUser? AspNetUser { get; set; }

    public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
