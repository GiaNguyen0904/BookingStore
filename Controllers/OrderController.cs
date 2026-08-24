using Microsoft.AspNetCore.Mvc;
using BookStoreWeb.Models;
namespace BookStore.Controllers
{
    public class OrderController : Controller
    {
        private BookStoreContext ctx;
        public OrderController(BookStoreContext _ctx)
        {
            this.ctx = _ctx;
        }

        public IActionResult ViewOrder()
        {
            List<Order> orderList = ctx.Orders.ToList();
            return View(orderList);
        }

    }
}
