// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using BookStoreWeb.Areas.Identity.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using BookStoreWeb.Models;
using BookStoreWeb.Session;
using Microsoft.EntityFrameworkCore;

namespace BookStoreWeb.Areas.Identity.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<LoginModel> _logger;
        private readonly BookStoreContext _context;

        public LoginModel(SignInManager<ApplicationUser> signInManager, ILogger<LoginModel> logger, BookStoreContext context)
        {
            _signInManager = signInManager;
            _logger = logger;
            _context = context;
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [BindProperty]
        public InputModel Input { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public string ReturnUrl { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [TempData]
        public string ErrorMessage { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public class InputModel
        {
            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required]
            [EmailAddress]
            public string Email { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required]
            [DataType(DataType.Password)]
            public string Password { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Display(Name = "Remember me?")]
            public bool RememberMe { get; set; }
        }

        public async Task OnGetAsync(string returnUrl = null)
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError(string.Empty, ErrorMessage);
            }

            returnUrl ??= Url.Content("~/");

            // Clear the existing external cookie to ensure a clean login process
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");

            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            if (ModelState.IsValid)
            {
                // This doesn't count login failures towards account lockout
                // To enable password failures to trigger account lockout, set lockoutOnFailure: true
                var result = await _signInManager.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: false);
                if (result.Succeeded)
                {
                    _logger.LogInformation("User logged in.");

                    // Find user id and migrate session cart into DB cart
                    var user = await _signInManager.UserManager.FindByEmailAsync(Input.Email);
                    if (user != null)
                    {
                        var aspNetUserId = user.Id;
                        try
                        {
                            await MigrateSessionCartToUserAsync(aspNetUserId);
                        }
                        catch
                        {
                            // swallow migration errors so login still succeeds; admin can investigate
                        }
                    }

                    return LocalRedirect(returnUrl);
                }
                if (result.RequiresTwoFactor)
                {
                    return RedirectToPage("./LoginWith2fa", new { ReturnUrl = returnUrl, RememberMe = Input.RememberMe });
                }
                if (result.IsLockedOut)
                {
                    _logger.LogWarning("User account locked out.");
                    return RedirectToPage("./Lockout");
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                    return Page();
                }
            }

            // If we got this far, something failed, redisplay form
            return Page();
        }

        // Copy of migration logic from CartController to move session cart items to user's DB cart
        private async Task MigrateSessionCartToUserAsync(string aspNetUserId)
        {
            if (string.IsNullOrEmpty(aspNetUserId))
                return;

            var items = HttpContext.Session.GetObject<List<SessionCartItem>>("SessionCartItems");
            if (items == null || items.Count == 0)
                return;

            var possibleCarts = _context.Carts.Where(c => !c.IsAnonymous && c.IsActive).ToList();
            var cart = possibleCarts.FirstOrDefault(c => string.Equals(c.AspNetUserId, aspNetUserId, StringComparison.OrdinalIgnoreCase));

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

                var updated = await _context.Database.ExecuteSqlRawAsync(
                    "UPDATE [OrderSystem].[CartItem] SET Amount = Amount + {0}, IsActive = 1 WHERE CartID = {1} AND BookID = {2}",
                    si.Amount, cartId, si.BookId);

                if (updated > 0) continue;

                var mergeSql = @"
MERGE INTO [OrderSystem].[CartItem] AS T
USING (VALUES ({0}, {1}, {2}, {3})) AS S (CartID, BookID, Amount, UnitPrice)
  ON T.CARTID = S.CARTID AND T.BOOKID = S.BOOKID
WHEN MATCHED THEN
  UPDATE SET Amount = T.Amount + S.Amount, IsActive = 1
WHEN NOT MATCHED THEN
  INSERT (CartID, BookID, Amount, UnitPrice, IsActive)
  VALUES (S.CARTID, S.BOOKID, S.Amount, S.UnitPrice, 1);";

                await _context.Database.ExecuteSqlRawAsync(mergeSql, cartId, si.BookId, si.Amount, book.UnitPrice);
            }

            // clear session after migration
            HttpContext.Session.Remove("SessionCartItems");
        }
    }
}
