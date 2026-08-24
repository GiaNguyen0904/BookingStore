using System;
using System.Collections.Generic;

namespace BookStoreWeb.Models;

public partial class Order
{
    public int OrderId { get; set; }

    public int CartId { get; set; }

    public int ShipmentMethodId { get; set; }

    public DateOnly OrderDate { get; set; }

    public DateTime? ConfirmDate { get; set; }

    public string? OrderStatus { get; set; }

    public bool IsActive { get; set; }

    public virtual Cart Cart { get; set; } = null!;

    public virtual ShipmentMethod ShipmentMethod { get; set; } = null!;
}
