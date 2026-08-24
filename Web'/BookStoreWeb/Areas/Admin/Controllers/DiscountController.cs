using BookStoreWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography.Xml;

namespace BookStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DiscountController : Controller
    {
        private BookStoreContext ctx;
        public DiscountController(BookStoreContext _ctx) {
            this.ctx = _ctx;
        }
        //view
        public IActionResult ViewDiscount()
        {
            List<Discount> discounts = ctx.Discounts.ToList(); 
            return View(discounts);
        }
        //inactive
        public IActionResult ViewInactive()
        {
            List<Discount> discounts = ctx.Discounts.ToList();
            return View(discounts);
        }
        //delete
        public IActionResult DeleteDiscount(int id)
        {
            Discount? discount = ctx.Discounts.Where(x => x.DiscountId == id).FirstOrDefault();
            if (discount != null)
            {
                discount.IsActive = false;
                ctx.SaveChanges();
            }
            return RedirectToAction("ViewDiscount");
        }
        [HttpGet]
        //add
        public IActionResult AddDiscount()
        {
            Discount discount = new Discount();
            return View(discount);
        }
        [HttpPost]
        public IActionResult AddDiscount(Discount discount)
        {
            discount.IsActive=true;
            ctx.Discounts.Add(discount);
            ctx.SaveChanges();
            return RedirectToAction("ViewDiscount");
        }
        //edit
        [HttpGet]
        public IActionResult EditDiscount(int id) 
        {
            Discount discount = ctx.Discounts.Where(x=>x.DiscountId == id).FirstOrDefault();
            return View(discount);
        }
        [HttpPost]
        public IActionResult EditDiscount(Discount model)
        {
            Discount discount = ctx.Discounts.Where(x => x.DiscountId == model.DiscountId).FirstOrDefault();
            if (discount != null)
            {
                discount.DiscountName=model.DiscountName;
                discount.DiscountPercentage = model.DiscountPercentage;
                ctx.SaveChanges();
            }
            return RedirectToAction("ViewDiscount");
        }
        //Seach by name
        [HttpPost]
        public IActionResult SearchByName()
        {
            string name = Request.Form["txtKeywords"].ToString();
            List<Discount> discounts = ctx.Discounts.Where(x => x.DiscountName.Contains(name)).ToList();
            return View(discounts);
        }
    }
}
