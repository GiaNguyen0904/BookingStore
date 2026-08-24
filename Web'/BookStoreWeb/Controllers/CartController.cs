using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BookStoreWeb.Models;
using BookStoreWeb.Models.ViewModels;
using BookStoreWeb.Session;

public class CartController : Controller
{
    private readonly BookStoreContext _context;
    private const string SessionCartKey = "SessionCartItems";

    public CartController(BookStoreContext context)
    {
        _context = context;
    }

    private List<SessionCartItem> GetSessionCartItems()
    {
        return HttpContext.Session.GetObject<List<SessionCartItem>>(SessionCartKey) ?? new List<SessionCartItem>();
    }

    private void SaveSessionCartItems(List<SessionCartItem> items)
    {
        HttpContext.Session.SetObject(SessionCartKey, items);
    }

    private void AddToSessionCart(int bookId, int amount)
    {
        var items = GetSessionCartItems();
        var item = items.FirstOrDefault(i => i.BookId == bookId);
        if (item != null)
            item.Amount += amount;
        else
            items.Add(new SessionCartItem { BookId = bookId, Amount = amount });
        SaveSessionCartItems(items);
    }

    private void ClearSessionCart()
    {
        HttpContext.Session.Remove(SessionCartKey);
    }

    // Migrate items stored in session into the authenticated user's DB cart
    // Call this after a successful login (pass the aspNetUserId of the user)
    public async Task MigrateSessionCartToUserAsync(string aspNetUserId)
    {
        if (string.IsNullOrEmpty(aspNetUserId))
            return;

        var items = GetSessionCartItems();
        if (items == null || items.Count == 0)
            return;

        // Ensure the user has an active cart
        var cart = _context.Carts.FirstOrDefault(c => c.AspNetUserId == aspNetUserId && !c.IsAnonymous && c.IsActive);
        if (cart == null)
        {
            cart = new Cart
            {
                AspNetUserId = aspNetUserId,
                CartDate = DateOnly.FromDateTime(DateTime.UtcNow),
                IsActive = true,
                IsAnonymous = false,
                TotalPrice = 0m
            };
            _context.Carts.Add(cart);
            await _context.SaveChangesAsync();
        }

        int cartId = cart.CartId;

        foreach (var si in items)
        {
            var book = await _context.Books.FindAsync(si.BookId);
            if (book == null) continue;

            // Try atomic update first
            var updated = await _context.Database.ExecuteSqlRawAsync(
                "UPDATE [OrderSystem].[CartItem] SET Amount = Amount + {0}, IsActive = 1 WHERE CartID = {1} AND BookID = {2}",
                si.Amount, cartId, si.BookId);

            if (updated > 0) continue;

            // Merge to insert or reactivate
            var mergeSql = @"
MERGE INTO [OrderSystem].[CartItem] AS T
USING (VALUES ({0}, {1}, {2}, {3})) AS S (CartID, BookID, Amount, UnitPrice)
  ON T.CartID = S.CartID AND T.BookID = S.BookID
WHEN MATCHED THEN
  UPDATE SET Amount = T.Amount + S.Amount, IsActive = 1
WHEN NOT MATCHED THEN
  INSERT (CartID, BookID, Amount, UnitPrice, IsActive)
  VALUES (S.CartID, S.BOOKID, S.Amount, S.UnitPrice, 1);";

            await _context.Database.ExecuteSqlRawAsync(mergeSql, cartId, si.BookId, si.Amount, book.UnitPrice);
        }

        // clear session after migration
        ClearSessionCart();
    }

    // helper: get or create the active cart for the current user
    private int GetOrCreateActiveCartId()
    {
        string? aspNetUserId = HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(aspNetUserId))
        {
            // Logged-in user: ensure a DB cart exists
            var cart = _context.Carts
                .FirstOrDefault(c => c.AspNetUserId == aspNetUserId && !c.IsAnonymous && c.IsActive);

            if (cart == null)
            {
                cart = new Cart
                {
                    AspNetUserId = aspNetUserId,
                    CartDate = DateOnly.FromDateTime(DateTime.UtcNow),
                    IsActive = true,
                    IsAnonymous = false,
                    TotalPrice = 0m
                };
                _context.Carts.Add(cart);
                _context.SaveChanges();
            }

            return cart.CartId;
        }

        // Anonymous users do not get a persistent DB cart. Use session storage instead.
        return 0; // 0 indicates anonymous / session-only cart
    }

    // GET: /Cart/Cart
    public IActionResult Cart()
    {
        int cartId = GetOrCreateActiveCartId();

        if (cartId == 0)
        {
            // Anonymous: build cart from session items only (cleared when browser session ends)
            var sessionItems = GetSessionCartItems();
            var items = new List<CartItemViewModel>();
            foreach (var si in sessionItems)
            {
                var b = _context.Books.Find(si.BookId);
                if (b == null) continue;

                items.Add(new CartItemViewModel
                {
                    CartItemID = 0,
                    BookID = b.BookId,
                    BookName = b.BookName,
                    BookCover = b.BookCover,
                    AltText = b.AltText,
                    Amount = si.Amount,
                    UnitPrice = b.UnitPrice,
                    SubTotal = si.Amount * b.UnitPrice
                });
            }

            var modelAnon = new CartViewModel { Items = items };
            return View(modelAnon);
        }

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

        var model = new CartViewModel
        {
            Items = itemsDb
        };

        return View(model);
    }

    // POST: /Cart/Remove
    [HttpPost]
    public IActionResult Remove(int cartItemId = 0)
    {
        // Try to read BookId from posted form values if provided (used for session items)
        int? postedBookId = null;
        var bookField = Request.Form["bookId"].FirstOrDefault() ?? Request.Form["BookID"].FirstOrDefault();
        if (!string.IsNullOrEmpty(bookField) && int.TryParse(bookField, out var parsedBookId))
            postedBookId = parsedBookId;

        var aspNetUserId = HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(aspNetUserId))
        {
            // Anonymous: remove from session cart using BookId
            if (postedBookId.HasValue)
            {
                var items = GetSessionCartItems();
                var toRemove = items.FirstOrDefault(i => i.BookId == postedBookId.Value);
                if (toRemove != null)
                {
                    items.Remove(toRemove);
                    SaveSessionCartItems(items);
                }
            }

            return RedirectToAction("Cart");
        }

        // Authenticated user: remove from DB. Prefer cartItemId if given, otherwise use posted BookId.
        if (cartItemId > 0)
        {
            var item = _context.CartItems.FirstOrDefault(ci => ci.CartItemId == cartItemId);
            if (item != null)
            {
                _context.CartItems.Remove(item);
                _context.SaveChanges();
            }

            return RedirectToAction("Cart");
        }

        if (postedBookId.HasValue)
        {
            int cartId = GetOrCreateActiveCartId();
            if (cartId > 0)
            {
                var item = _context.CartItems.FirstOrDefault(ci => ci.CartId == cartId && ci.BookId == postedBookId.Value);
                if (item != null)
                {
                    _context.CartItems.Remove(item);
                    _context.SaveChanges();
                }
            }
        }

        return RedirectToAction("Cart");
    }

    // GET: /Cart/Checkout
    public IActionResult Checkout()
    {
        // redirect to Payment page (you can replace with actual URL later)
        return RedirectToAction("Payment", "Payment");
    }

    // GET: /Cart/BuyNow/5 (legacy GET handler)
    public IActionResult BuyNow(int id)
    {
        int cartId = 1; // default cart for now

        // check if book already in cart
        var item = _context.CartItems
            .FirstOrDefault(ci => ci.CartId == cartId && ci.BookId == id);

        if (item != null)
        {
            item.Amount += 1; // increment amount
            _context.Update(item);
        }
        else
        {
            var book = _context.Books.Find(id);
            var cartItem = new CartItem
            {
                CartId = cartId,
                BookId = book.BookId,
                Amount = 1,
                UnitPrice = book.UnitPrice
            };
            _context.CartItems.Add(cartItem);
        }

        _context.SaveChanges();

        // redirect straight to Checkout (payment) page
        return RedirectToAction("Checkout");
    }

    // POST: /Cart/AddToCart
    [HttpPost]
    public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest request)
    {
        if (request == null || request.BookId <= 0 || request.Amount <= 0)
        {
            return Json(new { success = false, message = "Invalid data." });
        }

        // If anonymous, store in session
        var aspNetUserId = HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(aspNetUserId))
        {
            AddToSessionCart(request.BookId, request.Amount);
            return Json(new { success = true, cartUrl = Url.Action("Cart") });
        }

        int cartId = GetOrCreateActiveCartId();

        var book = await _context.Books.FindAsync(request.BookId);
        if (book == null || book.UnitPrice <= 0)
            return Json(new { success = false, message = "Book not available." });

        // Fast path: try an atomic UPDATE on an existing active cart item
        var updated = await _context.Database.ExecuteSqlRawAsync(
            "UPDATE [OrderSystem].[CartItem] SET Amount = Amount + {0} WHERE CartID = {1} AND BookID = {2} AND IsActive = 1",
            request.Amount, cartId, request.BookId);

        if (updated > 0)
            return Json(new { success = true, cartUrl = Url.Action("Cart") });

        // No existing active row — use MERGE to upsert (reactivate or insert)
        var mergeSql = @"
MERGE INTO [OrderSystem].[CartItem] AS T
USING (VALUES ({0}, {1}, {2}, {3})) AS S (CartID, BookID, Amount, UnitPrice)
  ON T.CartID = S.CARTID AND T.BOOKID = S.BOOKID
WHEN MATCHED THEN
  UPDATE SET Amount = T.Amount + S.Amount, IsActive = 1
WHEN NOT MATCHED THEN
  INSERT (CartID, BookID, Amount, UnitPrice, IsActive)
  VALUES (S.CARTID, S.BOOKID, S.Amount, S.UnitPrice, 1);";

        var merged = await _context.Database.ExecuteSqlRawAsync(mergeSql, cartId, request.BookId, request.Amount, book.UnitPrice);

        if (merged > 0)
            return Json(new { success = true, cartUrl = Url.Action("Cart") });

        // Rare race: retry update once
        var retry = await _context.Database.ExecuteSqlRawAsync(
            "UPDATE [OrderSystem].[CartItem] SET Amount = Amount + {0} WHERE CartID = {1} AND BookID = {2} AND IsActive = 1",
            request.Amount, cartId, request.BookId);

        if (retry > 0)
            return Json(new { success = true, cartUrl = Url.Action("Cart") });

        return Json(new { success = false, message = "Concurrent update; please retry." });
    }

    // POST: /Cart/BuyNow (client-side POST mirrors AddToCart but redirects to Checkout)
    [HttpPost]
    public async Task<IActionResult> BuyNow([FromBody] AddToCartRequest request)
    {
        if (request == null || request.BookId <= 0 || request.Amount <= 0)
            return Json(new { success = false, message = "Invalid data." });

        // If anonymous, store in session and continue to checkout
        var aspNetUserId = HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(aspNetUserId))
        {
            AddToSessionCart(request.BookId, request.Amount);
            return Json(new { success = true, redirectUrl = Url.Action("Checkout") });
        }

        int cartId = GetOrCreateActiveCartId();
        int amountToAdd = request.Amount;

        var book = await _context.Books.FindAsync(request.BookId);
        if (book == null || book.UnitPrice <= 0)
            return Json(new { success = false, message = "Book not available." });

        // Fast path: try atomic UPDATE
        var updated = await _context.Database.ExecuteSqlRawAsync(
            "UPDATE [OrderSystem].[CartItem] SET Amount = Amount + {0} WHERE CartID = {1} AND BookID = {2} AND IsActive = 1",
            amountToAdd, cartId, request.BookId);

        if (updated > 0)
            return Json(new { success = true, redirectUrl = Url.Action("Checkout") });

        // MERGE to upsert (reactivate or insert)
        var mergeSql = @"
MERGE INTO [OrderSystem].[CartItem] AS T
USING (VALUES ({0}, {1}, {2}, {3})) AS S (CartID, BookID, Amount, UnitPrice)
  ON T.CARTID = S.CARTID AND T.BOOKID = S.BOOKID
WHEN MATCHED THEN
  UPDATE SET Amount = T.Amount + S.Amount, IsActive = 1
WHEN NOT MATCHED THEN
  INSERT (CartID, BookID, Amount, UnitPrice, IsActive)
  VALUES (S.CARTID, S.BOOKID, S.Amount, S.UnitPrice, 1);";

        var merged = await _context.Database.ExecuteSqlRawAsync(mergeSql, cartId, request.BookId, amountToAdd, book.UnitPrice);

        var pendingOrder = _context.Orders.FirstOrDefault(o => o.CartId == cartId && o.OrderStatus == "Pending");
        if (pendingOrder == null)
        {
            pendingOrder = new Order
            {
                CartId = cartId,
                ShipmentMethodId = 1,
                OrderDate = DateOnly.FromDateTime(DateTime.UtcNow),
                OrderStatus = "Pending"
            };
            _context.Orders.Add(pendingOrder);
            await _context.SaveChangesAsync(); // generates OrderId
        }
        // =======================================

        // Redirect to Payment page with that orderId
        return Json(new { success = true, redirectUrl = Url.Action("Payment", "Payment", new { orderId = pendingOrder.OrderId }) });
    }

    // POST: /Cart/CreateOrder
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOrder(int selectedShipmentMethodId = 1)
    {
        // Ensure user is logged in
        var aspNetUserId = HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(aspNetUserId))
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Payment", "Payment") });

        // Get or create active cart
        int cartId = GetOrCreateActiveCartId();

        // Check if pending order already exists
        var existingOrder = _context.Orders
            .FirstOrDefault(o => o.CartId == cartId && o.OrderStatus == "Pending");

        if (existingOrder != null)
        {
            // Redirect to Payment with existing order
            return RedirectToAction("Payment", "Payment", new { orderId = existingOrder.OrderId });
        }

        // Create a new pending order
        var order = new Order
        {
            CartId = cartId,
            ShipmentMethodId = selectedShipmentMethodId,
            OrderDate = DateOnly.FromDateTime(DateTime.UtcNow),
            OrderStatus = "Pending"
        };

        _context.Orders.Add(order);
        await _context.SaveChangesAsync(); // generates OrderId

        // Redirect to Payment page
        return RedirectToAction("Payment", "Payment", new { orderId = order.OrderId });
    }

    public class AddToCartRequest
    {
        public int BookId { get; set; }
        public int Amount { get; set; }
    }

}
