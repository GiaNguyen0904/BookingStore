using Microsoft.AspNetCore.Mvc;

namespace BookStoreWeb.Models.ViewModels
{
    public class CartItemViewModel
    {
        public int CartItemID { get; set; }
        public int BookID { get; set; }

        public string BookName { get; set; }
        public string BookCover { get; set; }
        public string AltText { get; set; }

        public int Amount { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal SubTotal { get; set; }
    }
}
