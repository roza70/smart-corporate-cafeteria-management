using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.Controllers
{
    public partial class FoodSafetyController
    {
        public async Task<IActionResult> Inspections() =>
            View(await _context.FoodInspections.AsNoTracking().OrderByDescending(x => x.InspectedAt).ToListAsync());

        [HttpGet]
        public IActionResult InspectionCreate() => View(new FoodInspection());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> InspectionCreate([Bind("Area,Inspector,InspectedAt,Result,Remarks")] FoodInspection item)
        {
            if (!ModelState.IsValid) return View(item);
            _context.FoodInspections.Add(item);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Inspections));
        }

        public async Task<IActionResult> Issues() =>
            View(await _context.SafetyIssues.AsNoTracking().OrderByDescending(x => x.ReportedAt).ToListAsync());

        [HttpGet]
        public IActionResult IssueCreate() => View(new SafetyIssue());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> IssueCreate([Bind("Title,Severity")] SafetyIssue item)
        {
            if (!ModelState.IsValid) return View(item);
            _context.SafetyIssues.Add(item);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Issues));
        }

        [HttpGet]
        public async Task<IActionResult> IssueEdit(int id)
        {
            var item = await _context.SafetyIssues.FindAsync(id);
            return item == null ? NotFound() : View(item);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> IssueEdit(int id, string status, string? correctiveAction)
        {
            var item = await _context.SafetyIssues.FindAsync(id);
            if (item == null) return NotFound();

            item.Status = status == "Resolved" ? "Resolved" : "Open";
            item.CorrectiveAction = correctiveAction?.Trim();

            if (item.Status == "Resolved" && string.IsNullOrEmpty(item.CorrectiveAction))
                ModelState.AddModelError("CorrectiveAction", "Write the corrective action before resolving.");
            if (item.CorrectiveAction?.Length > 500)
                ModelState.AddModelError("CorrectiveAction", "Maximum 500 characters.");
            if (!ModelState.IsValid) return View(item);

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Issues));
        }

        public async Task<IActionResult> Reports(DateTime? from, DateTime? to)
        {
            var start = (from ?? DateTime.Today.AddDays(-30)).Date;
            var end = (to ?? DateTime.Today).Date.AddDays(1);

            var checks = await _context.HygieneExecutions.AsNoTracking()
                .Where(x => x.ExecutionDate >= start && x.ExecutionDate < end).ToListAsync();
            var temps = await _context.TemperatureReadings.AsNoTracking()
                .Where(x => x.RecordedAt >= start && x.RecordedAt < end).ToListAsync();
            var inspections = await _context.FoodInspections.AsNoTracking()
                .Where(x => x.InspectedAt >= start && x.InspectedAt < end).ToListAsync();
            var issues = await _context.SafetyIssues.AsNoTracking()
                .Where(x => x.ReportedAt >= start && x.ReportedAt < end).ToListAsync();

            ViewBag.From = start.ToString("yyyy-MM-dd");
            ViewBag.To = end.AddDays(-1).ToString("yyyy-MM-dd");

            return View(new Dictionary<string, int>
            {
                ["Checklist completed"] = checks.Count(x => x.Status == "Completed"),
                ["Checklist failed"] = checks.Count(x => x.Status == "Failed"),
                ["Temperature readings"] = temps.Count,
                ["Temperature violations"] = temps.Count(x => x.IsViolation),
                ["Inspections passed"] = inspections.Count(x => x.Result == "Passed"),
                ["Inspections failed"] = inspections.Count(x => x.Result == "Failed"),
                ["Open issues"] = issues.Count(x => x.Status == "Open"),
                ["Resolved issues"] = issues.Count(x => x.Status == "Resolved")
            });
        }
    }
}