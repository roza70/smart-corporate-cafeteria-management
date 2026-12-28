
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using smart_corporate_cafeteria_management.Services;
using System.Text.Json;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UsdaNutritionController : Controller
    {
        private readonly IUsdaNutritionService _usdaNutritionService;

        public UsdaNutritionController(
            IUsdaNutritionService usdaNutritionService)
        {
            _usdaNutritionService = usdaNutritionService;
        }

        // GET: UsdaNutrition
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewBag.DatasetAvailable =
                await _usdaNutritionService.IsDatasetAvailableAsync();

            if (ViewBag.DatasetAvailable)
            {
                ViewBag.FoodRecordCount =
                    await _usdaNutritionService.GetFoodRecordCountAsync();
            }
            else
            {
                ViewBag.FoodRecordCount = 0;
            }

            ViewBag.ImportResult = TempData["ImportResult"];

            return View();
        }

        // POST: UsdaNutrition/Import
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Import()
        {
            try
            {
                bool datasetAvailable =
                    await _usdaNutritionService.IsDatasetAvailableAsync();

                if (!datasetAvailable)
                {
                    TempData["ImportResult"] =
                        "USDA dataset is not available. Import cancelled.";

                    return RedirectToAction(nameof(Index));
                }

                var result =
                    await _usdaNutritionService.ImportNutritionAsync();

                TempData["ImportResult"] =
                    JsonSerializer.Serialize(result);
            }
            catch (Exception ex)
            {
                TempData["ImportResult"] =
                    "USDA Import Failed: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
