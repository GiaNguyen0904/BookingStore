using BookStoreWeb.Models;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace BookStoreWeb.Areas.Identity.Data;

// Add profile data for application users by adding properties to the ApplicationUser class
public class ApplicationUser : IdentityUser
{
    [PersonalData]
    [Column(TypeName = "varchar(50)")]
    public string? FirstName { get; set; }
    [PersonalData]
    [Column(TypeName = "varchar(50)")]
    public string? LastName { get; set; }
    [PersonalData]
    [Column(TypeName = "varchar(50)")]
    public string? Address { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Balance { get; set; } = 0m;

    public virtual ICollection<Cart> Carts { get; set; } = new List<Cart>(); // thêm quan hệ 1-n với Cart
}

