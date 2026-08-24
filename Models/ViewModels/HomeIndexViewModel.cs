using System.Collections.Generic;
using BookStoreWeb.Models;

namespace BookStoreWeb.Models.ViewModels
{
    public class HomeIndexViewModel
    {
        public List<Book> Books { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
    }
}
