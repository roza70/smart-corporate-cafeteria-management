
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.Services;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize]
    public class IngredientNutritionController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly IUsdaNutritionService _usdaNutritionService;

        public IngredientNutritionController(
            CafeteriaDbContext context,
            IUsdaNutritionService usdaNutritionService)
        {
            _context = context;
            _usdaNutritionService = usdaNutritionService;
        }

        // =========================================
        // INDEX - All authenticated users can view
        // =========================================
        public async Task<IActionResult> Index()
        {
            var nutritionList = await _context.IngredientNutritions
                .Include(n => n.Ingredient)
                .OrderBy(n => n.Ingredient!.IngredientName)
                .ToListAsync();

            return View(nutritionList);
        }

        // =========================================
        // DETAILS - All authenticated users can view
        // =========================================
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var nutrition = await _context.IngredientNutritions
                .Include(n => n.Ingredient)
                .FirstOrDefaultAsync(n =>
                    n.IngredientNutritionId == id);

            if (nutrition == null)
            {
                return NotFound();
            }

            return View(nutrition);
        }
        // =========================================
        // USDA DATASET TEST - Admin only
        // =========================================
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> TestUsdaDataset()
        {
            try
            {
                bool isAvailable =
                    await _usdaNutritionService.IsDatasetAvailableAsync();

                if (!isAvailable)
                {
                    TempData["ErrorMessage"] =
                        "USDA JSON dataset file was not found.";

                    return RedirectToAction(nameof(Index));
                }

                int recordCount =
                    await _usdaNutritionService.GetFoodRecordCountAsync();

                TempData["SuccessMessage"] =
                    $"USDA dataset connected successfully. Total food records: {recordCount}";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] =
                    $"USDA dataset test failed: {ex.Message}";

                return RedirectToAction(nameof(Index));
            }
        }

        // =========================================
        // CREATE GET - Admin only
        // =========================================
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            await LoadAvailableIngredients();

            return View();
        }

        // =========================================
        // CREATE POST - Admin only
        // =========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(
            [Bind("IngredientId,Calories,Protein,Carbohydrates,Fat,Fiber,Sugar,Sodium")]
            IngredientNutrition nutrition)
        {
            var ingredient = await _context.Ingredients
                .FirstOrDefaultAsync(i =>
                    i.IngredientId == nutrition.IngredientId &&
                    i.IsActive);

            if (ingredient == null)
            {
                ModelState.AddModelError(
                    "IngredientId",
                    "Please select a valid active ingredient.");
            }

            bool alreadyExists = await _context.IngredientNutritions
                .AnyAsync(n =>
                    n.IngredientId == nutrition.IngredientId);

            if (alreadyExists)
            {
                ModelState.AddModelError(
                    "IngredientId",
                    "Nutrition information already exists for this ingredient.");
            }

            if (ModelState.IsValid && ingredient != null)
            {
                string unit = ingredient.Unit.Trim().ToLower();

                if (unit == "kg")
                {
                    nutrition.NutritionUnit = "100g";
                }
                else if (unit == "litre" ||
                         unit == "liter" ||
                         unit == "l")
                {
                    nutrition.NutritionUnit = "100ml";
                }
                else
                {
                    ModelState.AddModelError(
                        "IngredientId",
                        "Unsupported ingredient unit. Only kg and litre are currently supported.");
                }
            }

            if (ModelState.IsValid)
            {
                nutrition.UpdatedAt = DateTime.Now;

                _context.IngredientNutritions.Add(nutrition);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Ingredient nutrition information added successfully.";

                return RedirectToAction(nameof(Index));
            }

            await LoadAvailableIngredients(nutrition.IngredientId);

            return View(nutrition);
        }

        // =========================================
        // EDIT GET - Admin only
        // =========================================
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var nutrition = await _context.IngredientNutritions
                .Include(n => n.Ingredient)
                .FirstOrDefaultAsync(n =>
                    n.IngredientNutritionId == id);

            if (nutrition == null)
            {
                return NotFound();
            }

            return View(nutrition);
        }

        // =========================================
        // EDIT POST - Admin only
        // =========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("IngredientNutritionId,Calories,Protein,Carbohydrates,Fat,Fiber,Sugar,Sodium")]
            IngredientNutrition updatedNutrition)
        {
            if (id != updatedNutrition.IngredientNutritionId)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var invalidNutrition = await _context.IngredientNutritions
                    .Include(n => n.Ingredient)
                    .FirstOrDefaultAsync(n =>
                        n.IngredientNutritionId == id);

                if (invalidNutrition == null)
                {
                    return NotFound();
                }

                return View(invalidNutrition);
            }

            var existingNutrition = await _context.IngredientNutritions
                .FirstOrDefaultAsync(n =>
                    n.IngredientNutritionId == id);

            if (existingNutrition == null)
            {
                return NotFound();
            }

            existingNutrition.Calories = updatedNutrition.Calories;
            existingNutrition.Protein = updatedNutrition.Protein;
            existingNutrition.Carbohydrates = updatedNutrition.Carbohydrates;
            existingNutrition.Fat = updatedNutrition.Fat;
            existingNutrition.Fiber = updatedNutrition.Fiber;
            existingNutrition.Sugar = updatedNutrition.Sugar;
            existingNutrition.Sodium = updatedNutrition.Sodium;
            existingNutrition.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Ingredient nutrition information updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================
        // DELETE GET - Admin only
        // =========================================
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var nutrition = await _context.IngredientNutritions
                .Include(n => n.Ingredient)
                .FirstOrDefaultAsync(n =>
                    n.IngredientNutritionId == id);

            if (nutrition == null)
            {
                return NotFound();
            }

            return View(nutrition);
        }

        // =========================================
        // DELETE POST - Admin only
        // =========================================
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var nutrition = await _context.IngredientNutritions
                .FirstOrDefaultAsync(n =>
                    n.IngredientNutritionId == id);

            if (nutrition == null)
            {
                return NotFound();
            }

            _context.IngredientNutritions.Remove(nutrition);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Ingredient nutrition information deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================
        // LOAD AVAILABLE INGREDIENTS
        // =========================================
        private async Task LoadAvailableIngredients(
            int? selectedIngredientId = null)
        {
            var availableIngredients = await _context.Ingredients
                .Where(i =>
                    i.IsActive &&
                    !_context.IngredientNutritions
                        .Any(n => n.IngredientId == i.IngredientId))
                .OrderBy(i => i.IngredientName)
                .ToListAsync();

            ViewBag.IngredientId = new SelectList(
                availableIngredients,
                "IngredientId",
                "IngredientName",
                selectedIngredientId);
        }
    }
}
