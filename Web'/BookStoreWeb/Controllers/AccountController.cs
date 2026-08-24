using BookStoreWeb.Areas.Identity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

[Authorize]
[Route("Account")]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public AccountController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        ViewData["ActivePage"] = "Account";

        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            // session expired / invalid cookie
            return RedirectToPage("/Account/Login", new { area = "Identity" });
        }

        // 👇 PASS USER TO VIEW
        return View("~/Views/Home/Account.cshtml", user);
    }
}