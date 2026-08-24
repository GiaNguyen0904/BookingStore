using BookStoreWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CategoryController : Controller
    {

        private BookStoreContext ctx;
        public CategoryController(BookStoreContext _ctx)
        {
            this.ctx = _ctx;
        }
        //view
        public IActionResult ViewCategory()
        {
            List<Category> categories = ctx.Categories.ToList();
            return View(categories);
        }
        //inactive
        public IActionResult ViewInactive()
        {
            List<Category> categories = ctx.Categories.ToList();
            return View(categories);
        }
        //delete
        public IActionResult DeleteCategory(int id)
        {
            Category? category = ctx.Categories.Where(x => x.CategoryId == id).FirstOrDefault();
            if (category != null)
            {
                category.IsActive = false;
                ctx.SaveChanges();
            }
            return RedirectToAction("ViewCategory");
        }
        //seach by name
        [HttpPost]
        public IActionResult SearchByName()
        {
            string name = Request.Form["txtKeywords"].ToString();

            List<Category> categories = ctx.Categories.Where(x => x.CategoryName.Contains(name)).ToList();

            return View(categories);

        }
        [HttpGet]
        public IActionResult AddNew()
        {
            Category category = new Category();
            return View(category);
        }

        [HttpPost]
        public IActionResult AddNew(Category category)
        {
            category.IsActive=true;
            ctx.Categories.Add(category);
            ctx.SaveChanges();
            return RedirectToAction("ViewCategory");
        }
        [HttpGet]
        public IActionResult EditCategory(int id)
        {
            Category category= ctx.Categories.Where(x=>x.CategoryId == id).FirstOrDefault();
            return View(category);
        }
        [HttpPost]
        public IActionResult EditCategory(Category model)
        {
            Category category=ctx.Categories.Where(x=>x.CategoryId==model.CategoryId).FirstOrDefault();
            if (category != null)
            {
                category.CategoryName = model.CategoryName;
                ctx.SaveChanges();
            }
            return RedirectToAction("ViewCategory");
        }


    }
}
