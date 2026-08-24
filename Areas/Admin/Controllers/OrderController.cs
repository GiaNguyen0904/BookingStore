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
        //view inactive
        public IActionResult ViewInactive()
        {
            List<Order> orders = ctx.Orders.ToList();
            return View(orders);
        }
        //delete
        public IActionResult DeleteOrder(int id)
        {
            Order? order = ctx.Orders.Where(x=>x.OrderId == id).FirstOrDefault();
            if (order != null)
            {
                order.IsActive = false;
                ctx.SaveChanges();
            }
            return RedirectToAction("ViewOrder");
        }
        //add
        [HttpGet]
        public IActionResult AddOrder()
        {
            Order order = new Order();
            return View(order);
        }
        [HttpPost]
        public IActionResult AddOrder(Order order)
        {
            order.IsActive = true;
            ctx.Orders.Add(order);
            ctx.SaveChanges();
            return RedirectToAction("ViewOrder");
        }
        //edit
        [HttpGet]
        public IActionResult EditOrder(int id)
        {
            Order order =ctx.Orders.Where(x=>x.OrderId==id).FirstOrDefault();
            return View(order);
        }
        [HttpPost]
        public IActionResult EditOrder(Order model)
        {
            Order order=ctx.Orders.Where(x=>x.OrderId==model.OrderId).FirstOrDefault();
            if (order != null)
            {
                order.CartId = model.CartId;
                order.ShipmentMethod=model.ShipmentMethod;
                order.OrderDate= model.OrderDate;
            }
            return RedirectToAction("ViewOrder");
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
