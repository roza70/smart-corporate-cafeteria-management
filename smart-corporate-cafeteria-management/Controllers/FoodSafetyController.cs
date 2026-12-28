using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Kitchen Staff")]
    public class FoodSafetyController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
