using Microsoft.AspNetCore.Mvc;

namespace BookStoreWeb.Models.ViewModels
{
    public class CartViewModel
    {
        public List<CartItemViewModel> Items { get; set; } = new();
        public int ItemCount => Items.Sum(i => i.Amount);
        public decimal GrandTotal => Items.Sum(i => i.SubTotal);
    }
}
