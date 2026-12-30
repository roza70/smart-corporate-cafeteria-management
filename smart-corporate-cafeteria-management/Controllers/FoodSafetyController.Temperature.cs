using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.Controllers
{
    public partial class FoodSafetyController
    {
        public async Task<IActionResult> Temperature()
        {
            return View(await _context.TemperatureReadings.AsNoTracking()
                .OrderByDescending(r => r.RecordedAt).Take(10).ToListAsync());
        }

        [HttpGet]
        public IActionResult TemperatureRecord()
        {
            return View(new TemperatureReading());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TemperatureRecord(
            [Bind("StorageUnit,StorageType,Temperature,Minimum,Maximum,RecordedAt,Remarks")] TemperatureReading reading)
        {
            if (reading.Minimum >= reading.Maximum)
                ModelState.AddModelError("Maximum", "Maximum must be higher than minimum.");

            if (reading.RecordedAt > DateTime.Now.AddMinutes(5))
                ModelState.AddModelError("RecordedAt", "Time cannot be in the future.");

            if (!ModelState.IsValid) return View(reading);

            _context.TemperatureReadings.Add(reading);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Temperature));
        }

        public async Task<IActionResult> TemperatureHistory(DateTime? from, DateTime? to)
        {
            var query = _context.TemperatureReadings.AsNoTracking().AsQueryable();
            if (from != null) query = query.Where(r => r.RecordedAt >= from.Value.Date);
            if (to != null) query = query.Where(r => r.RecordedAt < to.Value.Date.AddDays(1));

            ViewBag.From = from?.ToString("yyyy-MM-dd");
            ViewBag.To = to?.ToString("yyyy-MM-dd");
            return View(await query.OrderByDescending(r => r.RecordedAt).Take(200).ToListAsync());
        }

        public async Task<IActionResult> TemperatureViolation(int id)
        {
            var reading = await _context.TemperatureReadings.FindAsync(id);
            return reading == null ? NotFound() : View(reading);
        }
    }
}