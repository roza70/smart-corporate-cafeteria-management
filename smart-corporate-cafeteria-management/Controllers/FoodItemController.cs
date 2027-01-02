
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.Services;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Kitchen Staff")]
    public class FoodItemController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly IFoodImageStorageService _imageStorage;

        public FoodItemController(
            CafeteriaDbContext context,
            IFoodImageStorageService imageStorage)
        {
            _context = context;
            _imageStorage = imageStorage;
        }

        // GET: FoodItem
        // Admin and Kitchen Staff can view Food Items
        public async Task<IActionResult> Index(
            string? searchString,
            int? categoryId,
            string? status)
        {
            var foodItems = _context.FoodItems
                .Include(f => f.FoodCategory)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                foodItems = foodItems.Where(f =>
                    f.FoodName.Contains(searchString) ||
                    (f.FoodCategory != null &&
                     f.FoodCategory.CategoryName.Contains(searchString)));
            }

            if (categoryId.HasValue)
            {
                foodItems = foodItems.Where(f =>
                    f.CategoryID == categoryId.Value);
            }

            if (status == "Active")
            {
                foodItems = foodItems.Where(f => f.IsActive);
            }
            else if (status == "Inactive")
            {
                foodItems = foodItems.Where(f => !f.IsActive);
            }

            ViewBag.Categories = new SelectList(
                await _context.FoodCategories.ToListAsync(),
                "CategoryID",
                "CategoryName",
                categoryId);

            ViewBag.SearchString = searchString;
            ViewBag.SelectedStatus = status;

            var result = await foodItems
                .OrderBy(f =>
                    f.FoodCategory != null &&
                    f.FoodCategory.CategoryName == "Rice" ? 0 : 1)
                .ThenBy(f => f.FoodCategory!.CategoryName)
                .ThenBy(f => f.FoodName)
                .ToListAsync();

            return View(result);
        }

        // GET: FoodItem/Details/5
        // Admin and Kitchen Staff can view details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var foodItem = await _context.FoodItems
                .Include(f => f.FoodCategory)
                .FirstOrDefaultAsync(f => f.FoodItemId == id);

            if (foodItem == null)
                return NotFound();

            return View(foodItem);
        }

        // GET: FoodItem/Create
        // Only Admin can create
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(
            int? categoryId,
            string? returnTo)
        {
            await LoadCategoriesAsync(categoryId);

            ViewBag.ReturnTo = returnTo;

            return View();
        }

        // POST: FoodItem/Create
        // Only Admin can create
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("FoodName,CategoryID,Description,IsActive")] FoodItem foodItem,
            IFormFile? imageFile,
            string? returnTo)
        {
            if (!await _context.FoodCategories
                .AnyAsync(c => c.CategoryID == foodItem.CategoryID))
            {
                ModelState.AddModelError(
                    "CategoryID",
                    "Please select a valid category.");
            }

            if (!string.IsNullOrWhiteSpace(foodItem.FoodName) &&
                await _context.FoodItems.AnyAsync(f =>
                    f.FoodName == foodItem.FoodName &&
                    f.CategoryID == foodItem.CategoryID))
            {
                ModelState.AddModelError(
                    "FoodName",
                    "This food item already exists in this category.");
            }

            string? savedImagePath = null;

            if (ModelState.IsValid && imageFile != null && imageFile.Length > 0)
            {
                var saveResult = await _imageStorage.SaveImageAsync(
                    imageFile,
                    FoodImageFolder.Items);

                if (!saveResult.Succeeded)
                {
                    ModelState.AddModelError("imageFile", saveResult.ErrorMessage ?? "Invalid image file.");
                }
                else
                {
                    savedImagePath = saveResult.RelativePath;
                    foodItem.ImagePath = savedImagePath;
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.FoodItems.Add(foodItem);

                    await _context.SaveChangesAsync();
                }
                catch
                {
                    if (savedImagePath != null)
                    {
                        _imageStorage.TryDeleteImage(savedImagePath, FoodImageFolder.Items);
                    }

                    throw;
                }

                TempData["SuccessMessage"] =
                    "New food item added successfully!";

                if (!string.IsNullOrWhiteSpace(returnTo) &&
                    Url.IsLocalUrl(returnTo))
                {
                    return Redirect(returnTo);
                }

                return RedirectToAction(nameof(Index));
            }

            if (savedImagePath != null)
            {
                _imageStorage.TryDeleteImage(savedImagePath, FoodImageFolder.Items);
            }

            await LoadCategoriesAsync(foodItem.CategoryID);

            ViewBag.ReturnTo = returnTo;

            return View(foodItem);
        }

        // GET: FoodItem/Edit/5
        // Only Admin can edit
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var foodItem = await _context.FoodItems.FindAsync(id);

            if (foodItem == null)
                return NotFound();

            await LoadCategoriesAsync(foodItem.CategoryID);

            return View(foodItem);
        }

        // POST: FoodItem/Edit/5
        // Only Admin can edit
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("FoodItemId,FoodName,CategoryID,Description,IsActive")] FoodItem foodItem,
            IFormFile? imageFile,
            bool removeImage = false)
        {
            if (id != foodItem.FoodItemId)
                return NotFound();

            // Always load tracked DB entity — never trust any client-supplied ImagePath.
            var existingFoodItem = await _context.FoodItems.FindAsync(id);
            if (existingFoodItem == null)
                return NotFound();

            if (!await _context.FoodCategories
                .AnyAsync(c => c.CategoryID == foodItem.CategoryID))
            {
                ModelState.AddModelError(
                    "CategoryID",
                    "Please select a valid category.");
            }

            if (!string.IsNullOrWhiteSpace(foodItem.FoodName) &&
                await _context.FoodItems.AnyAsync(f =>
                    f.FoodName == foodItem.FoodName &&
                    f.CategoryID == foodItem.CategoryID &&
                    f.FoodItemId != id))
            {
                ModelState.AddModelError(
                    "FoodName",
                    "This food item already exists in this category.");
            }

            bool hasNewFile = imageFile != null && imageFile.Length > 0;
            if (hasNewFile && removeImage)
            {
                ModelState.AddModelError(
                    "imageFile",
                    "Please either upload a replacement image or select remove image, not both.");
            }

            string? oldImagePath = existingFoodItem.ImagePath;
            string? newImagePath = null;

            if (ModelState.IsValid && hasNewFile)
            {
                var saveResult = await _imageStorage.SaveImageAsync(
                    imageFile!,
                    FoodImageFolder.Items);

                if (!saveResult.Succeeded)
                {
                    ModelState.AddModelError("imageFile", saveResult.ErrorMessage ?? "Invalid image file.");
                }
                else
                {
                    newImagePath = saveResult.RelativePath;
                }
            }

            if (ModelState.IsValid)
            {
                existingFoodItem.FoodName = foodItem.FoodName;
                existingFoodItem.CategoryID = foodItem.CategoryID;
                existingFoodItem.Description = foodItem.Description;
                existingFoodItem.IsActive = foodItem.IsActive;

                if (newImagePath != null)
                {
                    existingFoodItem.ImagePath = newImagePath;
                }
                else if (removeImage)
                {
                    existingFoodItem.ImagePath = null;
                }

                try
                {
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] =
                        "Food item updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (newImagePath != null)
                    {
                        _imageStorage.TryDeleteImage(newImagePath, FoodImageFolder.Items);
                    }

                    if (!await _context.FoodItems
                        .AnyAsync(f => f.FoodItemId == id))
                    {
                        return NotFound();
                    }

                    throw;
                }
                catch
                {
                    if (newImagePath != null)
                    {
                        _imageStorage.TryDeleteImage(newImagePath, FoodImageFolder.Items);
                    }

                    throw;
                }

                if ((newImagePath != null || removeImage) && !string.IsNullOrWhiteSpace(oldImagePath))
                {
                    _imageStorage.TryDeleteImage(oldImagePath, FoodImageFolder.Items);
                }

                return RedirectToAction(nameof(Index));
            }

            if (newImagePath != null)
            {
                _imageStorage.TryDeleteImage(newImagePath, FoodImageFolder.Items);
            }

            await LoadCategoriesAsync(foodItem.CategoryID);
            foodItem.ImagePath = oldImagePath;

            return View(foodItem);
        }

        // GET: FoodItem/Delete/5
        // Only Admin can delete
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var foodItem = await _context.FoodItems
                .Include(f => f.FoodCategory)
                .FirstOrDefaultAsync(f => f.FoodItemId == id);

            if (foodItem == null)
                return NotFound();

            return View(foodItem);
        }

        // POST: FoodItem/Delete/5
        // Only Admin can delete
        [Authorize(Roles = "Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var foodItem = await _context.FoodItems.FindAsync(id);

            if (foodItem != null)
            {
                bool isUsedInMenu = await _context.DailyMenuItems
                    .AnyAsync(m => m.FoodItemID == id);

                if (isUsedInMenu)
                {
                    TempData["ErrorMessage"] =
                        "This food item is already used in a daily menu. Deactivate it instead.";

                    return RedirectToAction(nameof(Index));
                }

                string? oldImagePath = foodItem.ImagePath;

                _context.FoodItems.Remove(foodItem);

                await _context.SaveChangesAsync();

                if (!string.IsNullOrWhiteSpace(oldImagePath))
                {
                    _imageStorage.TryDeleteImage(oldImagePath, FoodImageFolder.Items);
                }

                TempData["SuccessMessage"] =
                    "Food item deleted successfully!";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: FoodItem/ToggleStatus/5
        // Only Admin can activate or deactivate
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var foodItem = await _context.FoodItems.FindAsync(id);

            if (foodItem == null)
                return NotFound();

            foodItem.IsActive = !foodItem.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = foodItem.IsActive
                ? "Food item activated successfully!"
                : "Food item deactivated successfully!";

            return RedirectToAction(nameof(Index));
        }

        // Load Food Categories
        private async Task LoadCategoriesAsync(
            int? selectedCategory = null)
        {
            var categories = await _context.FoodCategories
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            ViewBag.CategoryID = new SelectList(
                categories,
                "CategoryID",
                "CategoryName",
                selectedCategory);
        }
    }
}
