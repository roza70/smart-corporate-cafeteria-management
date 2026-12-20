
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using System;
using System.IO;
using System.Threading.Tasks;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Procurement Staff")]
    public class SupplierController : Controller
    {
        private readonly CafeteriaDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public SupplierController(
            CafeteriaDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // GET: Supplier
        // Supplier List and Search
        public async Task<IActionResult> Index(string searchString)
        {
            var suppliers = _context.Suppliers.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                suppliers = suppliers.Where(s =>
                    s.SupplierName.Contains(searchString) ||
                    s.ContactPerson.Contains(searchString) ||
                    s.Phone.Contains(searchString) ||
                    s.Email.Contains(searchString));
            }

            var supplierList = await suppliers
                .OrderBy(s => s.SupplierName)
                .ToListAsync();

            ViewBag.SearchString = searchString;

            return View(supplierList);
        }

        // GET: Supplier/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Supplier/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Supplier supplier,
            IFormFile? contractFile)
        {
            const long maxFileSize = 5 * 1024 * 1024;

            string? savedFilePath = null;

            // PDF Upload Validation
            if (contractFile != null && contractFile.Length > 0)
            {
                // File Size Validation
                if (contractFile.Length > maxFileSize)
                {
                    ModelState.AddModelError(
                        "contractFile",
                        "Contract PDF cannot exceed 5 MB.");
                }

                // File Extension Validation
                string extension = Path.GetExtension(
                    contractFile.FileName);

                if (!string.Equals(
                    extension,
                    ".pdf",
                    StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError(
                        "contractFile",
                        "Only PDF files are allowed.");
                }

                // PDF Signature Validation
                if (contractFile.Length >= 5)
                {
                    byte[] signature = new byte[5];

                    await using (var stream =
                        contractFile.OpenReadStream())
                    {
                        int bytesRead = await stream.ReadAsync(
                            signature, 0, signature.Length);

                        bool isPdf =
                            bytesRead == 5 &&
                            signature[0] == 0x25 &&
                            signature[1] == 0x50 &&
                            signature[2] == 0x44 &&
                            signature[3] == 0x46 &&
                            signature[4] == 0x2D;

                        if (!isPdf)
                        {
                            ModelState.AddModelError(
                                "contractFile",
                                "The uploaded file is not a valid PDF.");
                        }
                    }
                }
                else
                {
                    ModelState.AddModelError(
                        "contractFile",
                        "The uploaded file is too small to be a valid PDF.");
                }
            }

            // Stop if validation fails
            if (!ModelState.IsValid)
            {
                return View(supplier);
            }

            // Save PDF Contract
            if (contractFile != null && contractFile.Length > 0)
            {
                string uploadFolder = Path.Combine(
                    _environment.ContentRootPath,
                    "App_Data",
                    "SupplierContracts");

                Directory.CreateDirectory(uploadFolder);

                // Generate unique filename
                string fileName = $"{Guid.NewGuid():N}.pdf";

                savedFilePath = Path.Combine(
                    uploadFolder,
                    fileName);

                await using (var fileStream = new FileStream(
                    savedFilePath,
                    FileMode.CreateNew,
                    FileAccess.Write))
                {
                    await contractFile.CopyToAsync(fileStream);
                }

                supplier.ContractFilePath = fileName;
            }

            try
            {
                supplier.IsActive = true;

                _context.Suppliers.Add(supplier);

                await _context.SaveChangesAsync();
            }
            catch
            {
                // Delete uploaded file if database save fails
                if (savedFilePath != null &&
                    System.IO.File.Exists(savedFilePath))
                {
                    System.IO.File.Delete(savedFilePath);
                }

                throw;
            }

            TempData["SuccessMessage"] =
                "Supplier added successfully!";

            return RedirectToAction(nameof(Index));
        }

        // GET: Supplier/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(s => s.SupplierId == id);

            if (supplier == null)
            {
                return NotFound();
            }

            return View(supplier);
        }

        // GET: Supplier/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(s => s.SupplierId == id);

            if (supplier == null)
            {
                return NotFound();
            }

            return View(supplier);
        }

        // POST: Supplier/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            Supplier supplier)
        {
            if (id != supplier.SupplierId)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(supplier);
            }

            var existingSupplier = await _context.Suppliers
                .FirstOrDefaultAsync(s => s.SupplierId == id);

            if (existingSupplier == null)
            {
                return NotFound();
            }

            existingSupplier.SupplierName = supplier.SupplierName;
            existingSupplier.ContactPerson = supplier.ContactPerson;
            existingSupplier.Phone = supplier.Phone;
            existingSupplier.Email = supplier.Email;
            existingSupplier.Address = supplier.Address;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Supplier updated successfully!";

            return RedirectToAction(nameof(Index));
        }

        // POST: Supplier/Deactivate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(int id)
        {
            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(s => s.SupplierId == id);

            if (supplier == null)
            {
                return NotFound();
            }

            supplier.IsActive = false;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Supplier deactivated successfully!";

            return RedirectToAction(nameof(Index));
        }

        // POST: Supplier/Activate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(int id)
        {
            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(s => s.SupplierId == id);

            if (supplier == null)
            {
                return NotFound();
            }

            supplier.IsActive = true;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Supplier activated successfully!";

            return RedirectToAction(nameof(Index));
        }
    }
}
