using BookStoreWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookStoreWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ShipmentMethodController : Controller
    {
        private BookStoreContext ctx;
        public ShipmentMethodController (BookStoreContext ctx)
        {
            this.ctx = ctx;
        }
        //view
        public IActionResult ViewShip()
        {
            List<ShipmentMethod> ship=ctx.ShipmentMethods.ToList();
            return View(ship);
        }
        //inactive
        public IActionResult ViewInactive()
        {
            List<ShipmentMethod> ship = ctx.ShipmentMethods.ToList();
            return View(ship);
        }
        //delete
        public IActionResult DeleteShip(int Id)
        {
            ShipmentMethod ship =ctx.ShipmentMethods.Where(x=>x.ShipmentMethodId==Id).FirstOrDefault();
            if (ship != null)
            {
                ship.IsActive = false;
                ctx.SaveChanges();
            }
            return RedirectToAction("ViewShip");
        }
        //search
        public IActionResult SearchByName()
        {
            string name = Request.Form["txtKeywords"].ToString();
            List<ShipmentMethod> ship = ctx.ShipmentMethods.Where(x => x.MethodName.Contains(name)).ToList();
            return View(ship);
        }
        //add
        [HttpGet]
        public IActionResult AddShip()
        {
            ShipmentMethod ship =new ShipmentMethod();
            return View(ship);
        }
        [HttpPost]
        public IActionResult AddShip(ShipmentMethod ship)
        {
            ship.IsActive = true;
            ctx.ShipmentMethods.Add(ship);
            ctx.SaveChanges();
            return RedirectToAction("ViewShip");    
        }
        //edit
        [HttpGet]
        public IActionResult EditShip(int id)
        {
            ShipmentMethod ship =ctx.ShipmentMethods.Where(x=>x.ShipmentMethodId==id).FirstOrDefault();
            return View(ship);
        }
        [HttpPost]
        public IActionResult EditShip(ShipmentMethod model)
        {
            ShipmentMethod ship = ctx.ShipmentMethods.Where(x => x.ShipmentMethodId == model.ShipmentMethodId).FirstOrDefault();
            if (ship != null)
            {
                ship.ShipmentMethodId = model.ShipmentMethodId;
                ship.MethodName = model.MethodName;
                ctx.SaveChanges();
            }
            return RedirectToAction("ViewShip");
        }
           
    }
}
