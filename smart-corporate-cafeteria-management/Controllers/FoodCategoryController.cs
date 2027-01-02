
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.Services;

namespace smart_corporate_cafeteria_management.Controllers
{
    // Admin and Kitchen Staff can access this controller.
    [Authorize(Roles = "Admin,Kitchen Staff")]
    public class FoodCategoryController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly IFoodImageStorageService _imageStorage;

        public FoodCategoryController(
            CafeteriaDbContext context,
            IFoodImageStorageService imageStorage)
        {
            _context = context;
            _imageStorage = imageStorage;
        }

        // 1. Display all food categories
        // Admin and Kitchen Staff
        public async Task<IActionResult> Index()
        {
            var categories = await _context.FoodCategories
                .Include(c => c.FoodItems)
                .AsNoTracking()
                .ToListAsync();

            return View(categories);
        }

        // 2. Display category details
        // Admin and Kitchen Staff
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _context.FoodCategories
                .Include(c => c.FoodItems)
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CategoryID == id);

            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // 3. Open create form
        // Admin only
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View();
        }

        // Save new category
        // Admin only
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(
            [Bind("CategoryName,Description")] FoodCategory category,
            IFormFile? imageFile)
        {
            string? savedImagePath = null;

            if (ModelState.IsValid && imageFile != null && imageFile.Length > 0)
            {
                var saveResult = await _imageStorage.SaveImageAsync(
                    imageFile,
                    FoodImageFolder.Categories);

                if (!saveResult.Succeeded)
                {
                    ModelState.AddModelError("imageFile", saveResult.ErrorMessage ?? "Invalid image file.");
                }
                else
                {
                    savedImagePath = saveResult.RelativePath;
                    category.ImagePath = savedImagePath;
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.FoodCategories.Add(category);
                    await _context.SaveChangesAsync();
                }
                catch
                {
                    if (savedImagePath != null)
                    {
                        _imageStorage.TryDeleteImage(savedImagePath, FoodImageFolder.Categories);
                    }

                    throw;
                }

                TempData["SuccessMessage"] =
                    "Food category created successfully.";

                return RedirectToAction(nameof(Index));
            }

            if (savedImagePath != null)
            {
                _imageStorage.TryDeleteImage(savedImagePath, FoodImageFolder.Categories);
            }

            return View(category);
        }

        // 4. Open edit form
        // Admin only
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _context.FoodCategories
                .FindAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // Save updated category
        // Admin only
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("CategoryID,CategoryName,Description")] FoodCategory category,
            IFormFile? imageFile,
            bool removeImage = false)
        {
            if (id != category.CategoryID)
            {
                return NotFound();
            }

            // Always load tracked DB entity — never trust any client-supplied ImagePath.
            var existingCategory = await _context.FoodCategories.FindAsync(id);
            if (existingCategory == null)
            {
                return NotFound();
            }

            bool hasNewFile = imageFile != null && imageFile.Length > 0;
            if (hasNewFile && removeImage)
            {
                ModelState.AddModelError(
                    "imageFile",
                    "Please either upload a replacement image or select remove image, not both.");
            }

            string? oldImagePath = existingCategory.ImagePath;
            string? newImagePath = null;

            if (ModelState.IsValid && hasNewFile)
            {
                var saveResult = await _imageStorage.SaveImageAsync(
                    imageFile!,
                    FoodImageFolder.Categories);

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
                existingCategory.CategoryName = category.CategoryName;
                existingCategory.Description = category.Description;

                if (newImagePath != null)
                {
                    existingCategory.ImagePath = newImagePath;
                }
                else if (removeImage)
                {
                    existingCategory.ImagePath = null;
                }

                try
                {
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] =
                        "Food category updated successfully.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (newImagePath != null)
                    {
                        _imageStorage.TryDeleteImage(newImagePath, FoodImageFolder.Categories);
                    }

                    if (!FoodCategoryExists(category.CategoryID))
                    {
                        return NotFound();
                    }

                    throw;
                }
                catch
                {
                    if (newImagePath != null)
                    {
                        _imageStorage.TryDeleteImage(newImagePath, FoodImageFolder.Categories);
                    }

                    throw;
                }

                if ((newImagePath != null || removeImage) && !string.IsNullOrWhiteSpace(oldImagePath))
                {
                    _imageStorage.TryDeleteImage(oldImagePath, FoodImageFolder.Categories);
                }

                return RedirectToAction(nameof(Index));
            }

            if (newImagePath != null)
            {
                _imageStorage.TryDeleteImage(newImagePath, FoodImageFolder.Categories);
            }

            // Display authoritative DB ImagePath on redisplay.
            category.ImagePath = oldImagePath;
            return View(category);
        }

        // 5. Display delete confirmation
        // Admin only
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _context.FoodCategories
                .Include(c => c.FoodItems)
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CategoryID == id);

            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // Delete category
        // Admin only
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var category = await _context.FoodCategories
                .Include(c => c.FoodItems)
                .FirstOrDefaultAsync(c => c.CategoryID == id);

            if (category == null)
            {
                return NotFound();
            }

            // Prevent deletion if food items are assigned
            if (category.FoodItems.Any())
            {
                TempData["ErrorMessage"] =
                    "This category cannot be deleted because food items are assigned to it.";

                return RedirectToAction(nameof(Index));
            }

            string? oldImagePath = category.ImagePath;

            _context.FoodCategories.Remove(category);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(oldImagePath))
            {
                _imageStorage.TryDeleteImage(oldImagePath, FoodImageFolder.Categories);
            }

            TempData["SuccessMessage"] =
                "Food category deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Check whether category exists
        private bool FoodCategoryExists(int id)
        {
            return _context.FoodCategories
                .Any(e => e.CategoryID == id);
        }
    }
}
