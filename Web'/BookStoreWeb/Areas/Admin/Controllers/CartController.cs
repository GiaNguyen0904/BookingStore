
using BookStoreWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace BookStore.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CartController : Controller
    {
        private BookStoreContext ctx;
        public CartController(BookStoreContext _ctx)
        {
            this.ctx = _ctx;
        }

        //view
        public IActionResult ViewCart()
        {
            List<Cart> cartList = ctx.Carts.ToList();
            return View(cartList);
        }
        //view inactive
        public IActionResult ViewInactive()
        {
            List<Cart> cartList = ctx.Carts.ToList();
            return View(cartList);
        }
        //delete
        public IActionResult DeleteCart(int id)
        {
            Cart? cart = ctx.Carts.Where(x => x.CartId == id).FirstOrDefault();//xoa du lieu
            if (cart != null)
            {
                cart.IsActive = false;
                ctx.SaveChanges();
            }
            return RedirectToAction("ViewCart");
        }

        //search by ID
        [HttpPost]
        public IActionResult SearchByTotalPrice()
        {
            string name = Request.Form["txtKeywords"].ToString();
            decimal price = Convert.ToDecimal(name);

            List<Cart> cartList = ctx.Carts.Where(x => x.TotalPrice.ToString().Contains(name)).ToList();
            return View(cartList);
        }

        [HttpGet]
        public IActionResult AddNew()
        {
            Cart cart = new Cart();
            return View(cart);
        }
        [HttpPost]
        public IActionResult AddNew(Cart cart)
        {
            ctx.Carts.Add(cart);
            ctx.SaveChanges();
            return RedirectToAction("ViewCart");
        }
        //edit
        [HttpGet]
        public IActionResult EditCart(int id)
        {
            Cart cart = ctx.Carts.Where(x => x.CartId == id).FirstOrDefault(); //1. tim du lieu tuong ung id
            return View(cart);                                                 //2. tra ve view 
        }
        [HttpPost]
        public IActionResult EditCart(Cart model)
        {
            Cart? cart = ctx.Carts.Where(x => x.CartId == model.CartId).FirstOrDefault(); //1. tim 
            if (cart != null)                                                            //2. cap nhat 
            {
                cart.AspNetUserId = model.AspNetUserId;
                cart.CartDate = model.CartDate;

                ctx.SaveChanges();
            }
            return RedirectToAction("ViewCart"); // chuyen huong
        }
    }
}