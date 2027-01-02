
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.Services;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Kitchen Staff")]
    public class IngredientController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IFoodImageStorageService _imageStorage;

        private static readonly string[] AllowedDesignations =
        {
            "Chef",
            "Kitchen Manager",
            "Cafeteria Manager"
        };

        public IngredientController(
            CafeteriaDbContext context,
            UserManager<ApplicationUser> userManager,
            IFoodImageStorageService imageStorage)
        {
            _context = context;
            _userManager = userManager;
            _imageStorage = imageStorage;
        }

        // Checks Admin or approved Kitchen Staff designation.
        private async Task<bool> HasIngredientAccessAsync()
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }

            var user = await _userManager.GetUserAsync(User);

            if (user == null || !user.StaffID.HasValue)
            {
                return false;
            }

            var staffId = user.StaffID.Value;

            return await _context.Set<CafeteriaStaff>()
                .AsNoTracking()
                .AnyAsync(staff =>
                    staff.StaffID == staffId &&
                    staff.Status &&
                    staff.StaffRoleAssignments.Any(assignment =>
                        assignment.StaffRole != null &&
                        AllowedDesignations.Contains(
                            assignment.StaffRole.RoleName)));
        }

        // GET: Ingredient
        public async Task<IActionResult> Index()
        {
            if (!await HasIngredientAccessAsync())
            {
                return Forbid();
            }

            var ingredients = await _context.Ingredients
                .AsNoTracking()
                .OrderBy(i => i.IngredientName)
                .ToListAsync();

            return View(ingredients);
        }

        // GET: Ingredient/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            if (!await HasIngredientAccessAsync())
            {
                return Forbid();
            }

            return View();
        }

        // POST: Ingredient/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("IngredientName,Unit")] Ingredient ingredient,
            IFormFile? imageFile)
        {
            if (!await HasIngredientAccessAsync())
            {
                return Forbid();
            }

            string? savedImagePath = null;

            if (ModelState.IsValid && imageFile != null && imageFile.Length > 0)
            {
                var saveResult = await _imageStorage.SaveImageAsync(
                    imageFile,
                    FoodImageFolder.Ingredients);

                if (!saveResult.Succeeded)
                {
                    ModelState.AddModelError("imageFile", saveResult.ErrorMessage ?? "Invalid image file.");
                }
                else
                {
                    savedImagePath = saveResult.RelativePath;
                }
            }

            if (!ModelState.IsValid)
            {
                if (savedImagePath != null)
                {
                    _imageStorage.TryDeleteImage(savedImagePath, FoodImageFolder.Ingredients);
                }

                return View(ingredient);
            }

            ingredient.IngredientName =
                ingredient.IngredientName.Trim();

            ingredient.Unit =
                ingredient.Unit.Trim();

            ingredient.IsActive = true;
            ingredient.ImagePath = savedImagePath;

            try
            {
                _context.Ingredients.Add(ingredient);

                await _context.SaveChangesAsync();
            }
            catch
            {
                if (savedImagePath != null)
                {
                    _imageStorage.TryDeleteImage(savedImagePath, FoodImageFolder.Ingredients);
                }

                throw;
            }

            TempData["SuccessMessage"] =
                "Ingredient added successfully!";

            return RedirectToAction(nameof(Index));
        }

        // GET: Ingredient/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (!await HasIngredientAccessAsync())
            {
                return Forbid();
            }

            var ingredient = await _context.Ingredients
                .FindAsync(id);

            if (ingredient == null)
            {
                return NotFound();
            }

            return View(ingredient);
        }

        // POST: Ingredient/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("IngredientName,Unit")] Ingredient updatedIngredient,
            IFormFile? imageFile,
            bool removeImage = false)
        {
            if (!await HasIngredientAccessAsync())
            {
                return Forbid();
            }

            // Always load tracked DB entity — never trust any client-supplied ImagePath.
            var ingredient = await _context.Ingredients
                .FindAsync(id);

            if (ingredient == null)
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

            string? oldImagePath = ingredient.ImagePath;
            string? newImagePath = null;

            if (ModelState.IsValid && hasNewFile)
            {
                var saveResult = await _imageStorage.SaveImageAsync(
                    imageFile!,
                    FoodImageFolder.Ingredients);

                if (!saveResult.Succeeded)
                {
                    ModelState.AddModelError("imageFile", saveResult.ErrorMessage ?? "Invalid image file.");
                }
                else
                {
                    newImagePath = saveResult.RelativePath;
                }
            }

            if (!ModelState.IsValid)
            {
                if (newImagePath != null)
                {
                    _imageStorage.TryDeleteImage(newImagePath, FoodImageFolder.Ingredients);
                }

                updatedIngredient.IngredientId = ingredient.IngredientId;
                updatedIngredient.ImagePath = oldImagePath;
                return View(updatedIngredient);
            }

            ingredient.IngredientName =
                updatedIngredient.IngredientName.Trim();

            ingredient.Unit =
                updatedIngredient.Unit.Trim();

            if (newImagePath != null)
            {
                ingredient.ImagePath = newImagePath;
            }
            else if (removeImage)
            {
                ingredient.ImagePath = null;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch
            {
                if (newImagePath != null)
                {
                    _imageStorage.TryDeleteImage(newImagePath, FoodImageFolder.Ingredients);
                }

                throw;
            }

            if ((newImagePath != null || removeImage) && !string.IsNullOrWhiteSpace(oldImagePath))
            {
                _imageStorage.TryDeleteImage(oldImagePath, FoodImageFolder.Ingredients);
            }

            TempData["SuccessMessage"] =
                "Ingredient updated successfully!";

            return RedirectToAction(nameof(Index));
        }

        // POST: Ingredient/ToggleStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            if (!await HasIngredientAccessAsync())
            {
                return Forbid();
            }

            var ingredient = await _context.Ingredients
                .FindAsync(id);

            if (ingredient == null)
            {
                return NotFound();
            }

            ingredient.IsActive = !ingredient.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = ingredient.IsActive
                ? "Ingredient activated successfully!"
                : "Ingredient deactivated successfully!";

            return RedirectToAction(nameof(Index));
        }
    }
}
