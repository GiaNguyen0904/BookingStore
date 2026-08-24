using System;
using System.Collections.Generic;

namespace BookStoreWeb.Models;

public partial class ShipmentMethod
{
    public int ShipmentMethodId { get; set; }

    public string? MethodName { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
