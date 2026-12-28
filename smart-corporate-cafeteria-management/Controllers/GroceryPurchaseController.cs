
using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Procurement Staff")]
    public class GroceryPurchaseController : Controller
    {
        private readonly CafeteriaDbContext _context;

        public GroceryPurchaseController(CafeteriaDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // PURCHASE LIST
        // ==========================================
        public async Task<IActionResult> Index()
        {
            var purchases = await _context.GroceryPurchases
                .Include(p => p.Supplier)
                .Include(p => p.CreatedByUser)
                .Include(p => p.PurchaseItems)
                .OrderByDescending(p => p.PurchaseDate)
                .ThenByDescending(p => p.PurchaseId)
                .ToListAsync();

            return View(purchases);
        }

        // ==========================================
        // CREATE - GET
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var viewModel = new GroceryPurchaseViewModel
            {
                PurchaseDate = DateTime.Today
            };

            viewModel.Items.Add(new GroceryPurchaseItemInputModel());

            await LoadDropdowns(viewModel);

            return View(viewModel);
        }

        // ==========================================
        // CREATE - POST
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            GroceryPurchaseViewModel viewModel)
        {
            if (viewModel.Items == null || !viewModel.Items.Any())
            {
                ModelState.AddModelError(
                    "",
                    "At least one purchase item is required.");
            }

            if (viewModel.PurchaseDate.Date > DateTime.Today)
            {
                ModelState.AddModelError(
                    nameof(viewModel.PurchaseDate),
                    "Purchase date cannot be in the future.");
            }

            // Parse expiry dates.
            if (viewModel.Items != null)
            {
                for (int i = 0; i < viewModel.Items.Count; i++)
                {
                    var item = viewModel.Items[i];

                    if (string.IsNullOrWhiteSpace(item.ExpiryDateText))
                    {
                        item.ExpiryDate = null;
                        continue;
                    }

                    bool validDate = DateTime.TryParseExact(
                        item.ExpiryDateText.Trim(),
                        "dd-MM-yyyy",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out DateTime parsedDate);

                    if (!validDate)
                    {
                        ModelState.AddModelError(
                            $"Items[{i}].ExpiryDateText",
                            "Enter a valid date in dd-MM-yyyy format.");

                        continue;
                    }

                    item.ExpiryDate = parsedDate.Date;

                    if (item.ExpiryDate.Value.Date <
                        viewModel.PurchaseDate.Date)
                    {
                        ModelState.AddModelError(
                            $"Items[{i}].ExpiryDateText",
                            "Expiry date cannot be before purchase date.");
                    }
                }
            }

            // Validate active supplier.
            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(s =>
                    s.SupplierId == viewModel.SupplierId &&
                    s.IsActive);

            if (supplier == null)
            {
                ModelState.AddModelError(
                    nameof(viewModel.SupplierId),
                    "Please select an active supplier.");
            }

            // Validate selected inventory items.
            var selectedIds = viewModel.Items?
                .Select(i => i.InventoryItemId)
                .Distinct()
                .ToList() ?? new List<int>();

            var inventoryItems = await _context.InventoryItems
                .Where(i => selectedIds.Contains(i.InventoryItemId)
                            && i.IsActive)
                .ToListAsync();

            if (inventoryItems.Count != selectedIds.Count)
            {
                ModelState.AddModelError(
                    "",
                    "One or more selected inventory items are invalid or inactive.");
            }

            // Validate quantity and price.
            if (viewModel.Items != null)
            {
                foreach (var item in viewModel.Items)
                {
                    if (item.Quantity <= 0)
                    {
                        ModelState.AddModelError(
                            "",
                            "Item quantity must be greater than zero.");
                    }

                    if (item.UnitPrice <= 0)
                    {
                        ModelState.AddModelError(
                            "",
                            "Unit price must be greater than zero.");
                    }
                }
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                ModelState.AddModelError(
                    "",
                    "Unable to identify the logged-in user.");
            }

            if (!ModelState.IsValid)
            {
                await LoadDropdowns(viewModel);
                return View(viewModel);
            }

            decimal grandTotal = viewModel.Items.Sum(
                i => i.Quantity * i.UnitPrice);

            // Generate unique purchase number.
            string purchaseNumber =
                "PUR-" + DateTime.Now.ToString("yyyyMMddHHmmssfff");

            using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                // Create purchase master record.
                var purchase = new GroceryPurchase
                {
                    PurchaseNumber = purchaseNumber,
                    SupplierId = viewModel.SupplierId,
                    PurchaseDate = viewModel.PurchaseDate.Date,
                    TotalAmount = grandTotal,
                    Notes = viewModel.Notes,
                    CreatedByUserId = userId
                };

                _context.GroceryPurchases.Add(purchase);

                await _context.SaveChangesAsync();

                // Record the full purchase total as a committed expense.
                // This remains in the purchase transaction and does not depend
                // on whether a purchase payment has been initiated or verified.
                var groceryCategoryId = await _context.ExpenseCategories
                    .Where(category => category.Code == "GROCERY")
                    .Select(category => (int?)category.ExpenseCategoryId)
                    .SingleOrDefaultAsync();

                if (!groceryCategoryId.HasValue)
                {
                    throw new InvalidOperationException(
                        "The seeded GROCERY expense category was not found.");
                }

                _context.Expenses.Add(new Expense
                {
                    Title = $"Grocery purchase {purchase.PurchaseNumber}",
                    ExpenseCategoryId = groceryCategoryId.Value,
                    Amount = purchase.TotalAmount,
                    ExpenseDate = purchase.PurchaseDate.Date,
                    SupplierId = purchase.SupplierId,
                    CreatedByUserId = purchase.CreatedByUserId,
                    SourceType = "GroceryPurchase",
                    GroceryPurchaseId = purchase.PurchaseId,
                    CreatedAt = DateTime.UtcNow
                });

                await _context.SaveChangesAsync();

                // Create purchase items, batches and stock transactions.
                foreach (var input in viewModel.Items)
                {
                    var inventoryItem = inventoryItems
                        .First(i =>
                            i.InventoryItemId == input.InventoryItemId);

                    decimal lineTotal =
                        input.Quantity * input.UnitPrice;

                    var purchaseItem = new GroceryPurchaseItem
                    {
                        PurchaseId = purchase.PurchaseId,
                        InventoryItemId = input.InventoryItemId,
                        Quantity = input.Quantity,
                        Unit = inventoryItem.Unit,
                        UnitPrice = input.UnitPrice,
                        TotalPrice = lineTotal,
                        BatchNumber = input.BatchNumber,
                        ExpiryDate = input.ExpiryDate
                    };

                    _context.GroceryPurchaseItems.Add(purchaseItem);

                    // Create inventory batch.
                    var batch = new InventoryBatch
                    {
                        InventoryItemId = input.InventoryItemId,
                        BatchNumber = input.BatchNumber,
                        ReceivedQuantity = input.Quantity,
                        RemainingQuantity = input.Quantity,
                        ReceivedDate = viewModel.PurchaseDate.Date,
                        ExpiryDate = input.ExpiryDate,
                        SupplierId = viewModel.SupplierId,
                        Notes = $"Received from purchase {purchaseNumber}"
                    };

                    _context.InventoryBatches.Add(batch);

                    await _context.SaveChangesAsync();

                    // Record stock-in transaction.
                    var stockTransaction = new StockTransaction
                    {
                        InventoryItemId = input.InventoryItemId,
                        InventoryBatchId = batch.InventoryBatchId,
                        TransactionType = "StockIn",
                        Quantity = input.Quantity,
                        TransactionDate = DateTime.Now,
                        Notes = $"Grocery purchase {purchaseNumber}",
                        PerformedByUserId = userId
                    };

                    _context.StockTransactions.Add(stockTransaction);
                }

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    "Grocery purchase saved and inventory updated successfully.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = purchase.PurchaseId });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    "",
                    "An error occurred while saving the purchase. No changes were committed.");

                await LoadDropdowns(viewModel);

                return View(viewModel);
            }
        }

        // ==========================================
        // DETAILS
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var purchase = await _context.GroceryPurchases
                .Include(p => p.Supplier)
                .Include(p => p.CreatedByUser)
                .Include(p => p.PurchaseItems)
                    .ThenInclude(i => i.InventoryItem)
                .FirstOrDefaultAsync(p => p.PurchaseId == id);

            if (purchase == null)
            {
                return NotFound();
            }

            return View(purchase);
        }

        // ==========================================
        // EDIT - GET
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var purchase = await _context.GroceryPurchases
                .Include(p => p.PurchaseItems)
                .FirstOrDefaultAsync(p => p.PurchaseId == id);

            if (purchase == null)
            {
                return NotFound();
            }

            var viewModel = new GroceryPurchaseViewModel
            {
                SupplierId = purchase.SupplierId,
                PurchaseDate = purchase.PurchaseDate,
                Notes = purchase.Notes,

                Items = purchase.PurchaseItems.Select(item =>
                    new GroceryPurchaseItemInputModel
                    {
                        InventoryItemId = item.InventoryItemId,
                        Quantity = item.Quantity,
                        Unit = item.Unit,
                        UnitPrice = item.UnitPrice,
                        BatchNumber = item.BatchNumber,
                        ExpiryDate = item.ExpiryDate,
                        ExpiryDateText = item.ExpiryDate.HasValue
                            ? item.ExpiryDate.Value.ToString("dd-MM-yyyy")
                            : ""
                    }).ToList()
            };

            await LoadDropdowns(viewModel);

            return View(viewModel);
        }

        // ==========================================
        // DROPDOWN LOADING
        // ==========================================
        private async Task LoadDropdowns(
            GroceryPurchaseViewModel viewModel)
        {
            // ACTIVE SUPPLIERS ONLY
            viewModel.Suppliers = await _context.Suppliers
                .Where(s => s.IsActive)
                .OrderBy(s => s.SupplierName)
                .Select(s => new SelectListItem
                {
                    Value = s.SupplierId.ToString(),
                    Text = s.SupplierName
                })
                .ToListAsync();

            // ACTIVE INVENTORY ITEMS ONLY
            viewModel.InventoryItems = await _context.InventoryItems
                .Where(i => i.IsActive)
                .OrderBy(i => i.ItemName)
                .Select(i => new SelectListItem
                {
                    Value = i.InventoryItemId.ToString(),
                    Text = i.ItemName + " (" + i.Unit + ")"
                })
                .ToListAsync();
        }
    }
}
