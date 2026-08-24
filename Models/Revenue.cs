using System;
using System.Collections.Generic;

namespace BookStoreWeb.Models;

public partial class Revenue
{
    public int RevenueId { get; set; }

    public decimal? TotalRevenue { get; set; }

    public int? TotalBooksSold { get; set; }

    public DateTime? GeneratedDate { get; set; }
}
