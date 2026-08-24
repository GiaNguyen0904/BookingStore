using Microsoft.AspNetCore.Mvc;
using BookStoreWeb.Models.ViewModels;
using BookStoreWeb.Models; // your entity models namespace
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using BookStoreWeb.Session;

namespace BookStoreWeb.Controllers
{
    public class PaymentController : Controller
    {
        private readonly BookStoreContext _context;
        private const string SessionCartKey = "SessionCartItems";

        public PaymentController(BookStoreContext context)
        {
            _context = context;
        }

        // helper: get or create the active cart for the current user
        private int GetOrCreateActiveCartId()
        {
            var aspNetUserId = HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(aspNetUserId))
            {
                // anonymous -> no persistent DB cart
                return 0;
            }

            var cart = _context.Carts.FirstOrDefault(c => c.AspNetUserId == aspNetUserId && c.IsActive && !c.IsAnonymous);
            if (cart == null)
            {
                cart = new Cart
                {
                    AspNetUserId = aspNetUserId,
                    CartDate = DateOnly.FromDateTime(DateTime.UtcNow),
                    IsActive = true,
                    TotalPrice = 0m,
                    IsAnonymous = false
                };
                _context.Carts.Add(cart);
                _context.SaveChanges();
            }

            return cart.CartId;
        }

        // GET: /Payment/Payment
        public IActionResult Payment()
        {
            var aspNetUserId = HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(aspNetUserId))
            {
                // Anonymous user -> build cart from session items
                var sessionItems = HttpContext.Session.GetObject<List<SessionCartItem>>(SessionCartKey) ?? new List<SessionCartItem>();
                var items = sessionItems
                    .Select(si => {
                        var book = _context.Books.Find(si.BookId);
                        return book != null ? new CartItemViewModel
                        {
                            CartItemID = 0,
                            BookID = book.BookId,
                            BookName = book.BookName,
                            BookCover = book.BookCover,
                            AltText = book.AltText,
                            Amount = si.Amount,
                            UnitPrice = book.UnitPrice,
                            SubTotal = si.Amount * book.UnitPrice
                        } : null;
                    })
                    .Where(x => x != null)
                    .ToList();

                var modelAnon = new CartViewModel { Items = items };
                return View(modelAnon);
            }

            // Authenticated user -> fetch or create their active cart
            int cartId = GetOrCreateActiveCartId();

            // Find pending order for the current user's cart
            var pendingOrder = _context.Orders
                .FirstOrDefault(o => o.OrderStatus == "Pending" && o.CartId == cartId);

            ViewBag.OrderId = pendingOrder?.OrderId ?? 0;

            var itemsDb = (
                from ci in _context.CartItems
                join b in _context.Books on ci.BookId equals b.BookId
                where ci.CartId == cartId
                select new CartItemViewModel
                {
                    CartItemID = ci.CartItemId,
                    BookID = b.BookId,
                    BookName = b.BookName,
                    BookCover = b.BookCover,
                    AltText = b.AltText,
                    Amount = ci.Amount,
                    UnitPrice = ci.UnitPrice,
                    SubTotal = ci.Amount * ci.UnitPrice
                }
            ).ToList();

            var model = new CartViewModel { Items = itemsDb };
            return View(model);
        }

        // POST: /Payment/Payment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Payment(string customerName, string customerPhone, string customerAddress, int? orderId)
        {
            if (!orderId.HasValue)
            {
                var order = _context.Orders
                    .FirstOrDefault(o => o.OrderStatus == "Pending" && o.CartId == 1);

                if (order == null)
                    return BadRequest("No pending order found to confirm.");

                orderId = order.OrderId;
            }

            // Optionally: store payment/customer info into DB here

            // Execute the stored procedure to confirm the order
            await _context.Database.ExecuteSqlInterpolatedAsync($"EXEC [OrderSystem].[ConfirmOrder] @OrderID = {orderId.Value}");

            return RedirectToAction("Confirmation");
        }

        // GET: /Payment/Confirmation
        public IActionResult Confirmation()
        {
            return View();
        }
    }
}
