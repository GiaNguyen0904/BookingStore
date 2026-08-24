using Microsoft.AspNetCore.Mvc;
using BookStoreWeb.Models.ViewModels;
using BookStoreWeb.Models; // your entity models namespace
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using BookStoreWeb.Session;
using Microsoft.AspNetCore.Identity;
using BookStoreWeb.Areas.Identity.Data;

namespace BookStoreWeb.Controllers
{
    public class PaymentController : Controller
    {
        private readonly BookStoreContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private const string SessionCartKey = "SessionCartItems";

        public PaymentController(BookStoreContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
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
public IActionResult Payment(int? orderId)
{
    var aspNetUserId = HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    List<CartItemViewModel> items;

    if (string.IsNullOrEmpty(aspNetUserId))
    {
        // Anonymous user -> build cart from session items
        var sessionItems = HttpContext.Session.GetObject<List<SessionCartItem>>(SessionCartKey) ?? new List<SessionCartItem>();
        items = sessionItems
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
    else
    {
        // Authenticated user -> fetch or create their active cart
        int cartId = GetOrCreateActiveCartId();

        // Use the orderId from query if provided, otherwise fallback to pending order
        var pendingOrder = orderId.HasValue
            ? _context.Orders.FirstOrDefault(o => o.OrderId == orderId.Value && o.OrderStatus == "Pending")
            : _context.Orders.FirstOrDefault(o => o.CartId == cartId && o.OrderStatus == "Pending");

        ViewBag.OrderId = pendingOrder?.OrderId ?? 0;

        // Build cart item list from DB
        items = (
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
    }

    // Fetch all active shipment methods from DB
    var shipmentMethods = _context.ShipmentMethods
        .Where(sm => sm.IsActive)
        .ToList();

    // Build view model
    var model = new CartViewModel
    {
        Items = items,
        ShipmentMethods = shipmentMethods,
        SelectedShipmentMethodId = 1 // default shipment method
    };

    return View(model);
}

        // POST: /Payment/Payment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Payment(
    string customerName,
    string customerPhone,
    string customerAddress,
    int? orderId,
    int SelectedShipmentMethodId)
        {
            var aspNetUserId = HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(aspNetUserId))
                return RedirectToAction("Login", "Account"); // force login

            // 1. Get the active cart
            int cartId = GetOrCreateActiveCartId();

            // 2. Check if a pending order exists
            var order = _context.Orders
                .FirstOrDefault(o => o.CartId == cartId && o.OrderStatus == "Pending");

            // 3. If no order exists, create one
            if (order == null)
            {
                order = new Order
                {
                    CartId = cartId,
                    ShipmentMethodId = SelectedShipmentMethodId,
                    OrderDate = DateOnly.FromDateTime(DateTime.UtcNow),
                    OrderStatus = "Pending"
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync(); // Save to generate OrderId
            }

            orderId = order.OrderId;

            // 4. Optional: save customer info somewhere if you have fields in Order table or another table

            // 5. Call stored procedure to confirm the order
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"EXEC [OrderSystem].[ConfirmOrder] @OrderID = {orderId.Value}"
            );
            // 6. Subtract total price from user balance
            // Fetch user entity
            var user = await _userManager.FindByIdAsync(aspNetUserId);
            if (user != null)
            {
                // Get total price from the cart
                var totalPrice = _context.Carts
                    .Where(c => c.CartId == cartId)
                    .Select(c => c.TotalPrice)
                    .FirstOrDefault();

                user.Balance -= totalPrice;

                // Optional: prevent negative balance
                if (user.Balance < 0) user.Balance = 0;

                //_context.Update(user);
                //_userManager.UpdateAsync(user);
                await _userManager.UpdateAsync(user);

            }
            return RedirectToAction("Confirmation");
        }

        // GET: /Payment/Confirmation
        public IActionResult Confirmation()
        {
            // Return a small HTML with alert + redirect
            var html = @"
        <script>
            alert('Your purchase has been successfully processed!');
            window.location.href = '/'; // redirect to homepage
        </script>
    ";
            return Content(html, "text/html");
        }

    }
}
