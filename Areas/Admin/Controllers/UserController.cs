using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BookStoreWeb.Areas.Identity.Data;

namespace BookStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UserController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<IActionResult> ViewUser()
        {
            var userList = await _userManager.Users.ToListAsync();
            return View(userList);
        }

        public async Task<IActionResult> SearchByName()
        {
            string name = Request.Form["txtKeywords"].ToString();
            var userList = await _userManager.Users
                                            .Where(x => x.UserName != null && x.UserName.Contains(name))
                                            .ToListAsync();
            return View("ViewUser", userList);
        }

        [HttpGet]
        public async Task<IActionResult> EditUser(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(ApplicationUser model)
        {
            if (model == null || string.IsNullOrEmpty(model.Id)) return BadRequest();

            var user = await _userManager.FindByIdAsync(model.Id);
            if (user != null)
            {
                user.FirstName = model.FirstName;
                user.LastName = model.LastName;
                user.Address = model.Address;
                user.PhoneNumber = model.PhoneNumber;
                user.Balance = model.Balance;

                var result = await _userManager.UpdateAsync(user);
          
            }
            return RedirectToAction("ViewUser");
        }
    }
}
