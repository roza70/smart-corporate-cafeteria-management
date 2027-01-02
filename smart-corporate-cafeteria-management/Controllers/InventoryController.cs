using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize]
    public class InventoryController : Controller
    {
        private readonly CafeteriaDbContext _context;

        public InventoryController(CafeteriaDbContext context)
        {
            _context = context;
        }

        // GET: Inventory
        [Authorize(Roles = "Admin,Kitchen Staff,Procurement Staff")]
        public async Task<IActionResult> Index()
        {
            if (!await CanViewInventoryAsync())
                return Forbid();

            var inventoryItems = await _context.InventoryItems
                .Include(i => i.InventoryCategory)
                .Include(i => i.Ingredient)
                .Include(i => i.InventoryBatches)
                .OrderBy(i => i.ItemName)
                .ToListAsync();

            return View(inventoryItems);
        }

        // GET: Inventory/LowStockAlerts
        // Admin, Procurement Staff and permitted Kitchen Staff.
        [Authorize(Roles = "Admin,Kitchen Staff,Procurement Staff")]
        public async Task<IActionResult> LowStockAlerts()
        {
            if (!await CanViewInventoryAsync())
                return Forbid();

            var inventoryItems = await _context.InventoryItems
                .Where(i => i.IsActive)
                .Include(i => i.InventoryCategory)
                .Include(i => i.Ingredient)
                .Include(i => i.InventoryBatches)
                .OrderBy(i => i.ItemName)
                .ToListAsync();

            // Find items whose current stock is at or below reorder level.
            var lowStockItems = inventoryItems
                .Where(i =>
                {
                    decimal currentStock = i.InventoryBatches
                        .Sum(b => b.RemainingQuantity);

                    return currentStock <= i.ReorderLevel;
                })
                .ToList();

            return View(lowStockItems);
        }

        // GET: Inventory/Create
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            await LoadDropdownsAsync();
            return View();
        }

        // POST: Inventory/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(
            [Bind("ItemName,ItemCode,InventoryCategoryId,Unit,MinimumStockLevel,ReorderLevel,Description,IsActive,IngredientId")]
            InventoryItem inventoryItem)
        {
            if (inventoryItem.IngredientId.HasValue)
            {
                bool ingredientAlreadyAssigned =
                    await _context.InventoryItems.AnyAsync(i =>
                        i.IngredientId == inventoryItem.IngredientId);

                if (ingredientAlreadyAssigned)
                {
                    ModelState.AddModelError(
                        nameof(inventoryItem.IngredientId),
                        "This ingredient is already linked to an inventory item.");
                }
            }

            if (ModelState.IsValid)
            {
                _context.InventoryItems.Add(inventoryItem);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Inventory item created successfully.";

                return RedirectToAction(nameof(Index));
            }

            await LoadDropdownsAsync(
                inventoryItem.InventoryCategoryId,
                inventoryItem.IngredientId);

            return View(inventoryItem);
        }

        // GET: Inventory/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var inventoryItem = await _context.InventoryItems
                .FirstOrDefaultAsync(i => i.InventoryItemId == id);

            if (inventoryItem == null)
                return NotFound();

            await LoadDropdownsAsync(
                inventoryItem.InventoryCategoryId,
                inventoryItem.IngredientId,
                inventoryItem.InventoryItemId);

            return View(inventoryItem);
        }

        // POST: Inventory/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("InventoryItemId,ItemName,ItemCode,InventoryCategoryId,Unit,MinimumStockLevel,ReorderLevel,Description,IsActive,IngredientId")]
            InventoryItem inventoryItem)
        {
            if (id != inventoryItem.InventoryItemId)
                return NotFound();

            if (inventoryItem.IngredientId.HasValue)
            {
                bool ingredientAlreadyAssigned =
                    await _context.InventoryItems.AnyAsync(i =>
                        i.IngredientId == inventoryItem.IngredientId &&
                        i.InventoryItemId != inventoryItem.InventoryItemId);

                if (ingredientAlreadyAssigned)
                {
                    ModelState.AddModelError(
                        nameof(inventoryItem.IngredientId),
                        "This ingredient is already linked to another inventory item.");
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.InventoryItems.Update(inventoryItem);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] =
                        "Inventory item updated successfully.";

                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    bool itemExists = await _context.InventoryItems
                        .AnyAsync(i =>
                            i.InventoryItemId == inventoryItem.InventoryItemId);

                    if (!itemExists)
                        return NotFound();

                    throw;
                }
            }

            await LoadDropdownsAsync(
                inventoryItem.InventoryCategoryId,
                inventoryItem.IngredientId,
                inventoryItem.InventoryItemId);

            return View(inventoryItem);
        }

        // POST: Inventory/SetStatus
        // Safely activate or deactivate an inventory item.
        // This preserves existing batches and stock transaction history.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SetStatus(int id, bool isActive)
        {
            var inventoryItem = await _context.InventoryItems
                .FirstOrDefaultAsync(i => i.InventoryItemId == id);

            if (inventoryItem == null)
                return NotFound();

            inventoryItem.IsActive = isActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = isActive
                ? "Inventory item activated successfully."
                : "Inventory item deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Inventory/Details/5
        [Authorize(Roles = "Admin,Kitchen Staff,Procurement Staff")]
        public async Task<IActionResult> Details(int? id)
        {
            if (!await CanViewInventoryAsync())
                return Forbid();

            if (id == null)
                return NotFound();

            var inventoryItem = await _context.InventoryItems
                .Include(i => i.InventoryCategory)
                .Include(i => i.Ingredient)
                .Include(i => i.InventoryBatches)
                    .ThenInclude(b => b.Supplier)
                .Include(i => i.StockTransactions)
                .FirstOrDefaultAsync(i =>
                    i.InventoryItemId == id);

            if (inventoryItem == null)
                return NotFound();

            return View(inventoryItem);
        }

        // GET: Inventory/StockIn
        [Authorize(Roles = "Admin,Procurement Staff")]
        public async Task<IActionResult> StockIn(int? inventoryItemId)
        {
            if (!await CanPerformStockInAsync())
                return Forbid();

            await LoadStockInDropdownsAsync(inventoryItemId);

            return View();
        }

        // POST: Inventory/StockIn
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Procurement Staff")]
        public async Task<IActionResult> StockIn(
            [Bind("InventoryItemId,BatchNumber,ReceivedQuantity,ReceivedDate,ExpiryDate,SupplierId,Notes")]
            InventoryBatch batch)
        {
            if (!await CanPerformStockInAsync())
                return Forbid();

            var inventoryItem = await _context.InventoryItems
                .FirstOrDefaultAsync(i =>
                    i.InventoryItemId == batch.InventoryItemId &&
                    i.IsActive);

            if (inventoryItem == null)
            {
                ModelState.AddModelError(
                    nameof(batch.InventoryItemId),
                    "Please select a valid active inventory item.");
            }

            if (batch.ReceivedQuantity <= 0)
            {
                ModelState.AddModelError(
                    nameof(batch.ReceivedQuantity),
                    "Received quantity must be greater than zero.");
            }

            if (batch.ReceivedDate.Date > DateTime.Today)
            {
                ModelState.AddModelError(
                    nameof(batch.ReceivedDate),
                    "Received date cannot be in the future.");
            }

            if (batch.ExpiryDate.HasValue &&
                batch.ExpiryDate.Value.Date < batch.ReceivedDate.Date)
            {
                ModelState.AddModelError(
                    nameof(batch.ExpiryDate),
                    "Expiry date cannot be earlier than received date.");
            }

            if (batch.SupplierId.HasValue)
            {
                bool supplierExists = await _context.Suppliers
                    .AnyAsync(s => s.SupplierId == batch.SupplierId.Value);

                if (!supplierExists)
                {
                    ModelState.AddModelError(
                        nameof(batch.SupplierId),
                        "Please select a valid supplier.");
                }
            }

            if (ModelState.IsValid)
            {
                batch.RemainingQuantity = batch.ReceivedQuantity;

                var transaction = new StockTransaction
                {
                    InventoryItemId = batch.InventoryItemId,
                    InventoryBatch = batch,
                    TransactionType = "StockIn",
                    Quantity = batch.ReceivedQuantity,
                    TransactionDate = DateTime.Now,
                    Notes = "Stock received. " + batch.Notes,
                    PerformedByUserId =
                        User.FindFirstValue(ClaimTypes.NameIdentifier)
                };

                _context.InventoryBatches.Add(batch);
                _context.StockTransactions.Add(transaction);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Stock received successfully.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = batch.InventoryItemId });
            }

            await LoadStockInDropdownsAsync(batch.InventoryItemId);

            return View(batch);
        }

        // GET: Inventory/StockOut
        [Authorize(Roles = "Admin,Procurement Staff,Kitchen Staff")]
        public async Task<IActionResult> StockOut(int? inventoryItemId)
        {
            if (!await CanPerformStockOutAsync())
                return Forbid();

            await LoadStockOutDropdownsAsync(inventoryItemId);

            return View();
        }

        // POST: Inventory/StockOut
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Procurement Staff,Kitchen Staff")]
        public async Task<IActionResult> StockOut(
            int inventoryItemId,
            decimal quantity,
            string? notes)
        {
            if (!await CanPerformStockOutAsync())
                return Forbid();

            if (inventoryItemId <= 0)
            {
                ViewBag.ErrorMessage = "Please select an inventory item.";
                await LoadStockOutDropdownsAsync(inventoryItemId);
                return View();
            }

            if (quantity <= 0)
            {
                ViewBag.ErrorMessage =
                    "Issue quantity must be greater than zero.";

                await LoadStockOutDropdownsAsync(inventoryItemId);
                return View();
            }

            if (notes?.Length > 500)
            {
                ViewBag.ErrorMessage =
                    "Notes cannot exceed 500 characters.";

                await LoadStockOutDropdownsAsync(inventoryItemId);
                return View();
            }

            var inventoryItem = await _context.InventoryItems
                .FirstOrDefaultAsync(i =>
                    i.InventoryItemId == inventoryItemId &&
                    i.IsActive);

            if (inventoryItem == null)
            {
                ViewBag.ErrorMessage =
                    "The selected inventory item is unavailable.";

                await LoadStockOutDropdownsAsync(inventoryItemId);
                return View();
            }

            await using var dbTransaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var batches = await _context.InventoryBatches
                    .Where(b =>
                        b.InventoryItemId == inventoryItemId &&
                        b.RemainingQuantity > 0 &&
                        (!b.ExpiryDate.HasValue ||
                         b.ExpiryDate.Value.Date >= DateTime.Today))
                    .OrderBy(b => b.ExpiryDate == null)
                    .ThenBy(b => b.ExpiryDate)
                    .ThenBy(b => b.ReceivedDate)
                    .ThenBy(b => b.InventoryBatchId)
                    .ToListAsync();

                decimal availableQuantity =
                    batches.Sum(b => b.RemainingQuantity);

                if (availableQuantity < quantity)
                {
                    await dbTransaction.RollbackAsync();

                    ViewBag.ErrorMessage =
                        $"Insufficient stock. Available quantity: {availableQuantity:0.00} {inventoryItem.Unit}.";

                    await LoadStockOutDropdownsAsync(inventoryItemId);
                    return View();
                }

                decimal remainingToIssue = quantity;

                foreach (var batch in batches)
                {
                    if (remainingToIssue <= 0)
                        break;

                    decimal issueFromBatch = Math.Min(
                        batch.RemainingQuantity,
                        remainingToIssue);

                    batch.RemainingQuantity -= issueFromBatch;
                    remainingToIssue -= issueFromBatch;

                    var stockTransaction = new StockTransaction
                    {
                        InventoryItemId = inventoryItemId,
                        InventoryBatchId = batch.InventoryBatchId,
                        TransactionType = "StockOut",
                        Quantity = issueFromBatch,
                        TransactionDate = DateTime.Now,
                        Notes = string.IsNullOrWhiteSpace(notes)
                            ? "Stock issued for kitchen use."
                            : notes.Trim(),
                        PerformedByUserId =
                            User.FindFirstValue(ClaimTypes.NameIdentifier)
                    };

                    _context.StockTransactions.Add(stockTransaction);
                }

                await _context.SaveChangesAsync();
                await dbTransaction.CommitAsync();

                TempData["SuccessMessage"] =
                    $"{quantity:0.00} {inventoryItem.Unit} issued successfully using FEFO batch allocation.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = inventoryItemId });
            }
            catch
            {
                await dbTransaction.RollbackAsync();
                throw;
            }
        }

        // Admin and Procurement Staff can perform Stock In.
        private Task<bool> CanPerformStockInAsync()
        {
            bool allowed =
                User.IsInRole("Admin") ||
                User.IsInRole("Procurement Staff");

            return Task.FromResult(allowed);
        }

        // Inventory viewing permission.
        private async Task<bool> CanViewInventoryAsync()
        {
            if (User.IsInRole("Admin") ||
                User.IsInRole("Procurement Staff"))
            {
                return true;
            }

            if (!User.IsInRole("Kitchen Staff"))
                return false;

            return await HasStaffDesignationAsync(
                "Chef",
                "Cafeteria Manager",
                "Kitchen Manager");
        }

        // Stock Out permission.
        private async Task<bool> CanPerformStockOutAsync()
        {
            if (User.IsInRole("Admin") ||
                User.IsInRole("Procurement Staff"))
            {
                return true;
            }

            if (!User.IsInRole("Kitchen Staff"))
                return false;

            return await HasStaffDesignationAsync(
                "Chef",
                "Cafeteria Manager",
                "Kitchen Manager",
                "Cook",
                "Kitchen Assistant");
        }

        // Checks actual Staff Designation.
        private async Task<bool> HasStaffDesignationAsync(
            params string[] allowedDesignations)
        {
            var userId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return false;

            var staffId = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => u.StaffID)
                .FirstOrDefaultAsync();

            if (!staffId.HasValue)
                return false;

            return await _context.StaffRoleAssignments
                .AnyAsync(a =>
                    a.StaffID == staffId.Value &&
                    a.StaffRole != null &&
                    allowedDesignations.Contains(
                        a.StaffRole.RoleName));
        }

        // Category and Ingredient dropdowns.
        private async Task LoadDropdownsAsync(
            int? selectedCategoryId = null,
            int? selectedIngredientId = null,
            int? currentInventoryItemId = null)
        {
            var categories = await _context.InventoryCategories
                .Where(c => c.IsActive)
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            var ingredients = await _context.Ingredients
                .Where(i => i.IsActive &&
                    !_context.InventoryItems.Any(item =>
                        item.IngredientId == i.IngredientId &&
                        item.InventoryItemId != currentInventoryItemId))
                .OrderBy(i => i.IngredientName)
                .ToListAsync();

            ViewBag.Categories = new SelectList(
                categories,
                "InventoryCategoryId",
                "CategoryName",
                selectedCategoryId);

            ViewBag.Ingredients = new SelectList(
                ingredients,
                "IngredientId",
                "IngredientName",
                selectedIngredientId);
        }

        // Stock In dropdowns.
        private async Task LoadStockInDropdownsAsync(
            int? selectedInventoryItemId = null)
        {
            var inventoryItems = await _context.InventoryItems
                .Where(i => i.IsActive)
                .OrderBy(i => i.ItemName)
                .ToListAsync();

            var suppliers = await _context.Suppliers
                .OrderBy(s => s.SupplierName)
                .ToListAsync();

            ViewBag.InventoryItems = new SelectList(
                inventoryItems,
                "InventoryItemId",
                "ItemName",
                selectedInventoryItemId);

            ViewBag.Suppliers = new SelectList(
                suppliers,
                "SupplierId",
                "SupplierName");
        }

        // Stock Out dropdowns.
        private async Task LoadStockOutDropdownsAsync(
            int? selectedInventoryItemId = null)
        {
            var inventoryItems = await _context.InventoryItems
                .Where(i => i.IsActive)
                .OrderBy(i => i.ItemName)
                .ToListAsync();

            ViewBag.InventoryItems = new SelectList(
                inventoryItems,
                "InventoryItemId",
                "ItemName",
                selectedInventoryItemId);

            ViewBag.SelectedInventoryItemId =
                selectedInventoryItemId;
        }
    }
}