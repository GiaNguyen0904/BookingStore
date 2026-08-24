using BookStoreWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class OrderController : Controller
    {
        private BookStoreContext ctx;
        public OrderController(BookStoreContext ctx)
        {
            this.ctx = ctx;
        }
        //view
        public IActionResult ViewOrder()
        {
            List<Order> orders = ctx.Orders.ToList();
            return View(orders);
        }

        //search
        [HttpPost]
        public IActionResult SearchByDate()
        {
            string value = Request.Form["txtKeywords"].ToString();
            int days = Convert.ToInt32(value);

            DateOnly fromDate = DateOnly.FromDateTime(
                DateTime.Today.AddDays(-days)
            );

            List<Order> order=ctx.Orders.Where(x => x.OrderDate >= fromDate).ToList();
            return View(order);

        }
        public IActionResult ConfirmOrder(int id)
        {
            try
            {
                ctx.Database.ExecuteSqlRaw("EXEC [OrderSystem].[ConfirmOrder] @OrderID = {0}", id);
                TempData["Message"] = "Đơn hàng đã được xác nhận thành công!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return RedirectToAction("ViewOrder");
        }

        public IActionResult CancelOrder(int id)
        {
            try
            {
                ctx.Database.ExecuteSqlRaw("EXEC [OrderSystem].[CancelOrder] @OrderID = {0}", id);
                TempData["Message"] = "Đơn hàng đã hủy thành công!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi: " + ex.Message;
            }

            return RedirectToAction("ViewOrder");
        }


    }
}
