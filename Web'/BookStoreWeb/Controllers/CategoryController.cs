using BookStoreWeb.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BookStoreWeb.Models.ViewModels;

public class CategoryController : Controller
{
    private readonly BookStoreContext ctx;

    public CategoryController(BookStoreContext context)
    {
        ctx = context;
    }

    [Route("{name}")]

    public IActionResult Index(string name)
    {
        var currentCategory = ctx.Categories
                          .Include(c => c.Books)
                          .FirstOrDefault(c => c.CategoryName == name && c.IsActive);

        if (currentCategory == null)
            return NotFound();

        var allCategories = ctx.Categories.Where(c => c.IsActive).ToList();

        var viewModel = new HomeIndexViewModel
        {
            Categories = allCategories,             
            Books = currentCategory.Books.ToList()  
        };
        ViewBag.CurrentCategory = currentCategory.CategoryName;

        return View(viewModel);
    }
}
