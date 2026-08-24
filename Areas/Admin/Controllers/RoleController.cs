using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class RoleController : Controller
    {
        private readonly RoleManager<IdentityRole> _roleManager;

        public RoleController(RoleManager<IdentityRole> roleManager)
        {
            _roleManager = roleManager;
        }

        public async Task<IActionResult> ViewRole()
        {
            var roles = await _roleManager.Roles.ToListAsync();
            return View(roles);
        }

        [HttpPost]
        public async Task<IActionResult> SearchByName()
        {
            string name = Request.Form["txtKeywords"].ToString();
            var roles = await _roleManager.Roles
                                         .Where(r => r.Name != null && r.Name.Contains(name))
                                         .ToListAsync();
            return View("ViewRole", roles);
        }

        [HttpGet]
        public async Task<IActionResult> EditRole(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null) return NotFound();
            return View(role);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRole(IdentityRole model)
        {
            if (model == null || string.IsNullOrEmpty(model.Id)) return BadRequest();
            var role = await _roleManager.FindByIdAsync(model.Id);
            if (role != null)
            {
                role.Name = model.Name;
                role.NormalizedName = model.NormalizedName;
                var result = await _roleManager.UpdateAsync(role);
                // Optionally handle result.Errors
            }
            return RedirectToAction("ViewRole");
        }
    }
}
