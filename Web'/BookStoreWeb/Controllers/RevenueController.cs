using Microsoft.AspNetCore.Mvc;
using BookStoreWeb.Models;
namespace BookStore.Controllers
{
    public class RevenueController : Controller
    {
        private BookStoreContext ctx;
        public RevenueController(BookStoreContext _ctx)
        {
            this.ctx = _ctx;
        }

        public IActionResult ViewRevenue()
        {
            List<Revenue> revenueList = ctx.Revenues.ToList();
            return View(revenueList);
        }

    }
}
