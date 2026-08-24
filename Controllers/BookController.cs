using Microsoft.AspNetCore.Mvc;
using BookStoreWeb.Models;
namespace BookStore.Controllers
{
    public class BookController : Controller
    {
        private BookStoreContext ctx;
        public BookController(BookStoreContext _ctx)
        {
            this.ctx = _ctx;
        }

        public IActionResult ViewBook()
        {
            List<Book> bookList = ctx.Books.ToList();
            return View(bookList);
        }

    }
}
