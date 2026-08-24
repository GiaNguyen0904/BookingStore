using Microsoft.AspNetCore.Mvc;

namespace BookStoreWeb.Models.ViewModels
{
    public class BookDetailViewModel
    {
        public Book Book { get; set; }
        public List<Book> SimilarBooks { get; set; }
    }
}
