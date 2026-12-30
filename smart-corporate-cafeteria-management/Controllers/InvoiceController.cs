
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.ViewModels;

namespace smart_corporate_cafeteria_management.Controllers
{
    [Authorize(Roles = "Admin,Procurement Staff")]
    public class InvoiceController : Controller
    {
        private readonly CafeteriaDbContext _context;

        public InvoiceController(CafeteriaDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // PURCHASE INVOICE DETAILS
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var model = await GetInvoiceViewModelAsync(id);

            if (model == null)
            {
                return NotFound("Purchase not found.");
            }

            return View(model);
        }

        // ==========================================
        // DOWNLOAD PURCHASE INVOICE PDF
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> DownloadPdf(int id)
        {
            var model = await GetInvoiceViewModelAsync(id);

            if (model == null)
            {
                return NotFound("Purchase not found.");
            }

            // QuestPDF license must be configured in Program.cs
            // according to your actual license eligibility.

            var document = new PurchaseInvoicePdfDocument(model);

            byte[] pdfBytes = document.GeneratePdf();

            string safeFileName = string.Concat(
                model.InvoiceNumber.Select(character =>
                    Path.GetInvalidFileNameChars().Contains(character)
                        ? '_'
                        : character));

            string fileName = $"Invoice_{safeFileName}.pdf";

            return File(pdfBytes, "application/pdf", fileName);
        }

        // ==========================================
        // SHARED INVOICE DATA
        // ==========================================

        private async Task<PurchaseInvoiceViewModel?> GetInvoiceViewModelAsync(
            int id)
        {
            var purchase = await _context.GroceryPurchases
                .AsNoTracking()
                .Include(p => p.Supplier)
                .Include(p => p.PurchaseItems)
                    .ThenInclude(i => i.InventoryItem)
                .FirstOrDefaultAsync(p => p.PurchaseId == id);

            if (purchase == null)
            {
                return null;
            }

            // Only a verified Paid record makes the invoice Paid.
            var paidPayment = await _context.PurchasePayments
                .AsNoTracking()
                .Where(p =>
                    p.PurchaseId == id &&
                    p.Status == "Paid")
                .OrderByDescending(p => p.PaymentDate)
                .ThenByDescending(p => p.PurchasePaymentId)
                .FirstOrDefaultAsync();

            var model = new PurchaseInvoiceViewModel
            {
                InvoiceNumber = purchase.PurchaseNumber,
                InvoiceDate = purchase.PurchaseDate,

                PurchaseId = purchase.PurchaseId,
                PurchaseNumber = purchase.PurchaseNumber,
                PurchaseDate = purchase.PurchaseDate,
                Notes = purchase.Notes,
                TotalAmount = purchase.TotalAmount,

                SupplierName = purchase.Supplier?.SupplierName ?? "N/A",
                ContactPerson = purchase.Supplier?.ContactPerson ?? "N/A",
                SupplierPhone = purchase.Supplier?.Phone ?? "N/A",
                SupplierEmail = purchase.Supplier?.Email ?? "N/A",
                SupplierAddress = purchase.Supplier?.Address ?? "N/A",

                Items = purchase.PurchaseItems
                    .Select(item => new PurchaseInvoiceItemViewModel
                    {
                        ItemName = item.InventoryItem?.ItemName
                            ?? "Unknown Item",

                        ItemCode = item.InventoryItem?.ItemCode,
                        Quantity = item.Quantity,
                        Unit = item.Unit,
                        UnitPrice = item.UnitPrice,
                        TotalPrice = item.TotalPrice,
                        BatchNumber = item.BatchNumber,
                        ExpiryDate = item.ExpiryDate
                    })
                    .ToList(),

                PaymentStatus = paidPayment != null
                    ? "Paid"
                    : "Pending",

                PaymentDate = paidPayment?.PaymentDate,
                PaymentMethod = paidPayment?.PaymentMethod,
                GatewayTransactionId =
                    paidPayment?.GatewayTransactionId
            };

            return model;
        }
    }

    // ==========================================
    // PURCHASE INVOICE PDF DOCUMENT
    // ==========================================

    public class PurchaseInvoicePdfDocument : IDocument
    {
        private readonly PurchaseInvoiceViewModel _model;

        public PurchaseInvoicePdfDocument(
            PurchaseInvoiceViewModel model)
        {
            _model = model;
        }

        public DocumentMetadata GetMetadata()
        {
            return DocumentMetadata.Default;
        }

        public DocumentSettings GetSettings()
        {
            return DocumentSettings.Default;
        }

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(35);
                page.DefaultTextStyle(x =>
                    x.FontSize(10));

                page.Header().Element(ComposeHeader);

                page.Content()
                    .PaddingVertical(15)
                    .Element(ComposeContent);

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Smart Corporate Cafeteria Management System")
                        .FontSize(8)
                        .FontColor(Colors.Grey.Medium);

                    text.Span(" | Page ")
                        .FontSize(8);

                    text.CurrentPageNumber()
                        .FontSize(8);

                    text.Span(" of ")
                        .FontSize(8);

                    text.TotalPages()
                        .FontSize(8);
                });
            });
        }

        private void ComposeHeader(IContainer container)
        {
            container.Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(left =>
                    {
                        left.Item()
                            .Text("SMART CORPORATE CAFETERIA")
                            .Bold()
                            .FontSize(17)
                            .FontColor(Colors.Brown.Darken2);

                        left.Item()
                            .Text("Grocery Purchase Invoice")
                            .FontSize(10)
                            .FontColor(Colors.Grey.Darken1);
                    });

                    row.ConstantItem(150).AlignRight().Column(right =>
                    {
                        right.Item()
                            .Text("PURCHASE INVOICE")
                            .Bold()
                            .FontSize(13);

                        right.Item()
                            .Text($"Invoice: {_model.InvoiceNumber}")
                            .FontSize(9);

                        right.Item()
                            .Text($"Date: {_model.InvoiceDate:dd MMM yyyy}")
                            .FontSize(9);
                    });
                });

                column.Item()
                    .PaddingTop(10)
                    .LineHorizontal(1)
                    .LineColor(Colors.Grey.Lighten1);
            });
        }

        private void ComposeContent(IContainer container)
        {
            container.Column(column =>
            {
                column.Spacing(15);

                // Supplier and payment details
                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(left =>
                    {
                        left.Item().Text("SUPPLIER DETAILS")
                            .Bold()
                            .FontSize(11);

                        left.Item().Text(_model.SupplierName).Bold();
                        left.Item().Text($"Contact: {_model.ContactPerson}");
                        left.Item().Text($"Phone: {_model.SupplierPhone}");
                        left.Item().Text($"Email: {_model.SupplierEmail}");
                        left.Item().Text($"Address: {_model.SupplierAddress}");
                    });

                    row.RelativeItem().AlignRight().Column(right =>
                    {
                        right.Item().Text("PAYMENT DETAILS")
                            .Bold()
                            .FontSize(11);

                        right.Item().Text(text =>
                        {
                            text.Span("Status: ").Bold();

                            text.Span(_model.IsPaid ? "PAID" : "PENDING")
                                .FontColor(
                                    _model.IsPaid
                                        ? Colors.Green.Darken2
                                        : Colors.Orange.Darken2)
                                .Bold();
                        });

                        if (_model.IsPaid)
                        {
                            right.Item().Text(
                                $"Payment Date: {_model.PaymentDate:dd MMM yyyy hh:mm tt}");

                            right.Item().Text(
                                $"Method: {_model.PaymentMethod ?? "N/A"}");

                            right.Item().Text(
                                $"Transaction ID: {_model.GatewayTransactionId ?? "N/A"}");
                        }
                        else
                        {
                            right.Item()
                                .Text("Payment not verified yet.")
                                .FontColor(Colors.Orange.Darken2);
                        }
                    });
                });

                // Purchase information
                column.Item().Text(
                    $"Purchase Number: {_model.PurchaseNumber}")
                    .Bold();

                column.Item().Text(
                    $"Purchase Date: {_model.PurchaseDate:dd MMM yyyy}");

                // Items table
                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(25);
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(1);
                        columns.RelativeColumn(1);
                        columns.RelativeColumn(1.2f);
                        columns.RelativeColumn(1.3f);
                    });

                    table.Header(header =>
                    {
                        HeaderCell(header.Cell(), "#");
                        HeaderCell(header.Cell(), "Item");
                        HeaderCell(header.Cell(), "Quantity");
                        HeaderCell(header.Cell(), "Unit Price");
                        HeaderCell(header.Cell(), "Batch");
                        HeaderCell(header.Cell(), "Total");
                    });

                    for (int i = 0; i < _model.Items.Count; i++)
                    {
                        var item = _model.Items[i];

                        BodyCell(table.Cell(), (i + 1).ToString());

                        BodyCell(table.Cell(), item.ItemName);

                        BodyCell(
                            table.Cell(),
                            $"{item.Quantity:0.##} {item.Unit}");

                        BodyCell(
                            table.Cell(),
                            item.UnitPrice.ToString("N2"));

                        BodyCell(
                            table.Cell(),
                            item.BatchNumber ?? "N/A");

                        BodyCell(
                            table.Cell(),
                            item.TotalPrice.ToString("N2"));
                    }
                });

                // Total amount
                column.Item()
                    .AlignRight()
                    .Width(230)
                    .BorderTop(1)
                    .BorderColor(Colors.Grey.Medium)
                    .PaddingTop(8)
                    .Row(row =>
                    {
                        row.RelativeItem()
                            .Text("GRAND TOTAL")
                            .Bold()
                            .FontSize(12);

                        row.RelativeItem()
                            .AlignRight()
                            .Text($"BDT {_model.TotalAmount:N2}")
                            .Bold()
                            .FontSize(12);
                    });

                // Notes
                if (!string.IsNullOrWhiteSpace(_model.Notes))
                {
                    column.Item().Column(notes =>
                    {
                        notes.Item()
                            .Text("NOTES")
                            .Bold();

                        notes.Item()
                            .Text(_model.Notes);
                    });
                }

                column.Item()
                    .PaddingTop(20)
                    .AlignCenter()
                    .Text("This is a system-generated purchase invoice.")
                    .FontSize(9)
                    .FontColor(Colors.Grey.Medium);
            });
        }

        private static void HeaderCell(
            IContainer container,
            string text)
        {
            container
                .Background(Colors.Grey.Lighten2)
                .Padding(5)
                .Text(text)
                .Bold()
                .FontSize(8);
        }

        private static void BodyCell(
            IContainer container,
            string text)
        {
            container
                .BorderBottom(0.5f)
                .BorderColor(Colors.Grey.Lighten2)
                .Padding(5)
                .Text(text)
                .FontSize(8);
        }
    }
}
