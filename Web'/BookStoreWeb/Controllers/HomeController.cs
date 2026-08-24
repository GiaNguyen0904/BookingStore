using BookStoreWeb.Models;
using BookStoreWeb.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace BookStoreWeb.Controllers
{
    public class HomeController : Controller
    {
        private readonly BookStoreContext ctx;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger, BookStoreContext context)
        {
            _logger = logger;
            ctx = context;
        }

        [Route("")]
        [Route("search")]
        public IActionResult Index(string? q)
        {
            ViewData["ActivePage"] = "Home";

            var booksQuery = ctx.Books.AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                booksQuery = booksQuery.Where(b => b.BookName.Contains(q));
            }

            var vm = new HomeIndexViewModel
            {
                Books = booksQuery.ToList(),
                Categories = ctx.Categories
                                .Where(c => c.IsActive)
                                .ToList()
            };

            ViewBag.SearchQuery = q; // optional, for keeping text in input


            // --------------------------------------------

            return View(vm);
        }


        public IActionResult Contact()
        {
            ViewData["ActivePage"] = "Contact";
            return View();
        }
        public IActionResult Book(int id)
        {
            ViewData["ActivePage"] = "Book";

            var book = ctx.Books.FirstOrDefault(b => b.BookId == id);
            if (book == null)
                return NotFound();

            // VERY SIMPLE similarity logic (safe & fast)
            var keyword = book.BookName
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault();
            var similarBooks = ctx.Books
                .Where(b =>
                    b.BookId != id &&
                    (
                        b.CategoryId == book.CategoryId ||
                        (keyword != null && b.BookName.Contains(keyword))
                    )
                )
                .Take(4)
                .ToList();

            var vm = new BookDetailViewModel
            {
                Book = book,
                SimilarBooks = similarBooks
            };

            return View(vm);
        }

        public IActionResult Registry()
        {
            ViewData["ActivePage"] = "Register";
            return View();
        }

        public IActionResult Login()
        {
            ViewData["ActivePage"] = "Login";
            return View();
        }
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
        // BookStoreContext.cs
        
    }
}


