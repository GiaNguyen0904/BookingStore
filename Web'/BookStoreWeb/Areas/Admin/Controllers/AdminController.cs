using BookStoreWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BookStoreWeb.Areas.Identity.Data;

namespace BookStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
   [Route("Admin")]
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly BookStoreContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(
            BookStoreContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.TotalUsers = await _userManager.Users.CountAsync();
            ViewBag.TotalOrders = await _context.Orders.CountAsync();
            ViewBag.TotalBooksSold = await _context.BookSales.SumAsync(x => x.QuantitySold);

            ViewBag.TotalRevenue = await _context.BookSales
                .SumAsync(x => x.TotalRevenue);

            // chart // tạo label   
            ViewBag.Labels = await _context.Revenues
                 .OrderBy(x => x.GeneratedDate)
                 .Select(x => x.GeneratedDate.HasValue
                     ? x.GeneratedDate.Value.ToString("MM/yyyy")
                     : string.Empty)
                 .ToListAsync();

            // tạo data
            ViewBag.Data = await _context.Revenues
                .OrderBy(x => x.GeneratedDate)
                .Select(x => x.TotalRevenue)
                .ToListAsync();

            var topBooks = await _context.BookSales
                .Include(x => x.Book)
                .OrderByDescending(x => x.QuantitySold)
                .Take(5)
                .Select(x => new
                {
                    BookName = x.Book.BookName,
                    Quantity = x.QuantitySold
                })
                .ToListAsync();

            ViewBag.TopBookLabels = topBooks.Select(x => x.BookName).ToList();
            ViewBag.TopBookData = topBooks.Select(x => x.Quantity).ToList();

            var orderStatus = await _context.Orders
    .GroupBy(x => x.OrderStatus)
    .Select(g => new
    {
        Status = g.Key ?? "Unknown",
        Count = g.Count()
    })
    .ToListAsync();

            ViewBag.OrderStatusLabels = orderStatus.Any()
                ? orderStatus.Select(x => x.Status).ToList()
                : new List<string>();

            ViewBag.OrderStatusData = orderStatus.Any()
                ? orderStatus.Select(x => x.Count).ToList()
                : new List<int>();

            return View();
        }
    }
}