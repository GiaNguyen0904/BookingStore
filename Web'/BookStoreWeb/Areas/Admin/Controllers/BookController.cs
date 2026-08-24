using BookStoreWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class BookController : Controller
    {
        private BookStoreContext ctx;
        public BookController(BookStoreContext _ctx)
        {
            this.ctx = _ctx;
        }

        //view
        public IActionResult ViewBook()
        {
            List<Book> bookList = ctx.Books.ToList();
            return View(bookList);
        }
        //view inactive
        public IActionResult ViewInactive()
        {
            List<Book> bookList = ctx.Books.ToList();
            return View(bookList);
        }

        //delete
        public IActionResult DeleteBook(int id)
        {
            Book? book = ctx.Books.Where(x => x.BookId == id).FirstOrDefault();//xoa du lieu
            if (book != null)
            {
                book.IsActive = false;
                ctx.SaveChanges();
            }
            //return RedirectToAction("ViewBook");
            List<Book> bookList = ctx.Books.ToList();
            return View("ViewBook", bookList);
        }

        //edit
        [HttpGet]
        public IActionResult EditBook(int id)
        {
            Book book = ctx.Books.Where(x => x.BookId == id).FirstOrDefault(); //1. tim du lieu tuong ung id
            return View(book);                                                 //2. tra ve view 
        }

        [HttpPost]
        public IActionResult EditBook(Book model)
        {
            Book book = ctx.Books.Where(x => x.BookId == model.BookId).FirstOrDefault(); //1. tim 
            if (book != null)                                                            //2. cap nhat 
            {
                book.BookId = model.BookId;
                book.BookName = model.BookName;
                book.BookDesc = model.BookDesc;
                book.CategoryId = model.CategoryId;
                book.Author = model.Author;
                book.Translator = model.Translator;
                book.Publisher = model.Publisher;
                book.PublishDate = model.PublishDate;
                book.BookCover = model.BookCover;
                book.AltText = model.AltText;
                book.Pages = model.Pages;
                book.UnitPrice = model.UnitPrice;
                book.DiscountId = model.DiscountId;
                book.Stock = model.Stock;
                book.ReorderQuantity = model.ReorderQuantity;
                book.ReorderLevel = model.ReorderLevel;

                ctx.SaveChanges();
            }
            return RedirectToAction("ViewBook"); // chuyen huong
        }

        //add
        [HttpGet]
        public IActionResult AddNew()
        {
            Book book = new Book();
            return View(book);
        }

        [HttpPost]
        public IActionResult AddNew(Book model)
        {
            ctx.Books.Add(model);                // save to db
            ctx.SaveChanges();
            return RedirectToAction("ViewBook"); // chuyen huong ve trang danh sach
        }

        //search
        [HttpPost]
        public IActionResult SearchByName()
        {
            string name = Request.Form["txtKeywords"].ToString();
            List<Book> book = ctx.Books.Where(x => x.BookName.Contains(name)).ToList();
            return View(book);
        }
    }
}