using BookStoreWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CartItemController : Controller
    {
        private BookStoreContext ctx;
        public CartItemController(BookStoreContext ctx)
        {
            this.ctx = ctx;
        }
        //view
        public IActionResult ViewCartItem()
        {
            List<CartItem> cartItems = ctx.CartItems.ToList();
            return View(cartItems);
        }
        //Inactive
        public IActionResult ViewInactive()
        {
            List<CartItem> cartItems = ctx.CartItems.ToList();
            return View(cartItems);
        }
        //delete
        public IActionResult DeleteCartItem(int id)
        {
            CartItem? cartItem=ctx.CartItems.Where(x=>x.CartItemId==id).FirstOrDefault();
            if (cartItem == null)
            {
                cartItem.IsActive = false;
                ctx.SaveChanges();
            }
            return RedirectToAction("ViewCartItem");
        }
        //searchbyUnitPrice
        public IActionResult SearchByUnitPrice()
        {
            string name = Request.Form["txtKeywords"].ToString();
            decimal price = Convert.ToDecimal(name);

            List<CartItem> cartItemList = ctx.CartItems.Where(x => x.UnitPrice.ToString().Contains(name)).ToList();
            return View(cartItemList);
        }
        //add
        [HttpGet]
        public IActionResult AddItem()
        {
            CartItem cartItem = new CartItem();
            return View(cartItem);
        }
        [HttpPost]
        public IActionResult AddItem(CartItem cartItem)
        {
            cartItem.IsActive = true;
            ctx.CartItems.Add(cartItem);
            ctx.SaveChanges();
            return RedirectToAction("ViewCartItem");
        }
        [HttpGet]
        public IActionResult EditCartItem(int id) { 
            CartItem cartItem=ctx.CartItems.Where(x=>x.CartItemId == id).FirstOrDefault();
            return View(cartItem);
        }
        [HttpPost]
        public IActionResult EditCartItem(CartItem model)
        {
            CartItem cartItem=ctx.CartItems.Where(x=>x.CartItemId==model.CartItemId).FirstOrDefault();
            if (cartItem != null)
            {
                cartItem.CartId = model.CartId;
                cartItem.Amount = model.Amount;
                cartItem.BookId = model.BookId;
                cartItem.UnitPrice = model.UnitPrice;
                ctx.SaveChanges();
            }
            return RedirectToAction("ViewCartItem");
        }
    }
}
