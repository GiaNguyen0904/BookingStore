using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BookStoreWeb.Areas.Identity.Data;
using BookStoreWeb.Areas.Admin.Models;

namespace BookStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UserRoleController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UserRoleController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<IActionResult> ViewUserRole()
        {
            var users = await _userManager.Users.ToListAsync();
            var model = users.Select(u => new UserRoleViewModel
            {
                UserId = u.Id,
                UserName = u.UserName,
                RoleNames = _userManager.GetRolesAsync(u).GetAwaiter().GetResult().ToList()
            }).ToList();

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SearchByName()
        {
            string name = Request.Form["txtKeywords"].ToString();
            var users = await _userManager.Users
                                          .Where(x => x.UserName != null && x.UserName.Contains(name))
                                          .ToListAsync();

            var model = users.Select(u => new UserRoleViewModel
            {
                UserId = u.Id,
                UserName = u.UserName,
                RoleNames = _userManager.GetRolesAsync(u).GetAwaiter().GetResult().ToList()
            }).ToList();

            return View("ViewUserRole", model);
        }

        [HttpGet]
        public async Task<IActionResult> EditUserRole(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var roles = await _roleManager.Roles.Select(r => r.Name ?? string.Empty).ToListAsync();
            var userRoles = await _userManager.GetRolesAsync(user);

            var model = new EditUserRoleModel
            {
                UserId = user.Id,
                UserName = user.UserName,
                Roles = roles,
                SelectedRole = userRoles.FirstOrDefault()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUserRole(EditUserRoleModel model)
        {
            if (model == null || string.IsNullOrEmpty(model.UserId)) return BadRequest();
            var user = await _userManager.FindByIdAsync(model.UserId);
            if (user == null) return NotFound();

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (!string.IsNullOrEmpty(model.SelectedRole))
            {
                // remove all current roles and add the selected one
                var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                if (removeResult.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user, model.SelectedRole);
                }
            }

            return RedirectToAction("ViewUserRole");
        }
    }
}
