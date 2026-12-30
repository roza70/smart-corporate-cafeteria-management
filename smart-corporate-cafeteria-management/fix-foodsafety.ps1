# Run from the project folder (where the .csproj file is)
if (-not (Test-Path "*.csproj")) { Write-Host "Open the project folder first."; exit 1 }
$utf8 = New-Object System.Text.UTF8Encoding($true)
function Save($path, $text) { [IO.File]::WriteAllText((Join-Path (Get-Location) $path), $text, $utf8) }

Save "Models\SafetyRecords.cs" @'
using System.ComponentModel.DataAnnotations;

namespace smart_corporate_cafeteria_management.Models
{
    public class FoodInspection
    {
        public int Id { get; set; }
        [Required, StringLength(100)] public string Area { get; set; } = "";
        [Required, StringLength(100)] public string Inspector { get; set; } = "";
        public DateTime InspectedAt { get; set; } = DateTime.Now;
        [Required, RegularExpression("Passed|Failed")] public string Result { get; set; } = "Passed";
        [StringLength(500)] public string? Remarks { get; set; }
    }

    public class SafetyIssue
    {
        public int Id { get; set; }
        [Required, StringLength(150)] public string Title { get; set; } = "";
        [Required, RegularExpression("Low|Medium|Critical")] public string Severity { get; set; } = "Low";
        [Required, RegularExpression("Open|Resolved")] public string Status { get; set; } = "Open";
        [StringLength(500)] public string? CorrectiveAction { get; set; }
        public DateTime ReportedAt { get; set; } = DateTime.Now;
    }
}
'@

Save "Controllers\FoodSafetyController.Records.cs" @'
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
'@

$top = "<div class=`"container fs-page`">`r`n@await Html.PartialAsync(`"_SectionNav`")`r`n<section class=`"fs-card`">`r`n"
$end = "`r`n</section>`r`n</div>`r`n"
function Page($name, $head, $body) { Save "Views\FoodSafety\$name.cshtml" ($head + "`r`n" + $top + $body + $end) }

Page "Inspections" '@model List<FoodInspection>' @'
<h2>Inspections</h2>
<a class="btn fs-btn mb-3" asp-action="InspectionCreate">New inspection</a>
<div class="table-responsive"><table class="table fs-table">
<thead><tr><th>Date</th><th>Area</th><th>Inspector</th><th>Result</th><th>Remarks</th></tr></thead>
<tbody>
@foreach (var x in Model) { <tr><td>@x.InspectedAt.ToString("dd MMM yyyy")</td><td>@x.Area</td><td>@x.Inspector</td><td>@x.Result</td><td>@x.Remarks</td></tr> }
@if (!Model.Any()) { <tr><td colspan="5">No inspections yet.</td></tr> }
</tbody></table></div>
'@

Page "InspectionCreate" '@model FoodInspection' @'
<h2>New inspection</h2>
<form asp-action="InspectionCreate" method="post">
<div asp-validation-summary="All" class="text-danger"></div>
<label class="form-label">Area</label><input asp-for="Area" class="form-control mb-3" />
<label class="form-label">Inspector name</label><input asp-for="Inspector" class="form-control mb-3" />
<label class="form-label">Date and time</label><input asp-for="InspectedAt" type="datetime-local" class="form-control mb-3" />
<label class="form-label">Result</label><select asp-for="Result" class="form-select mb-3"><option>Passed</option><option>Failed</option></select>
<label class="form-label">Remarks</label><textarea asp-for="Remarks" class="form-control mb-3"></textarea>
<button class="btn fs-btn">Save</button>
</form>
'@

Page "Issues" '@model List<SafetyIssue>' @'
<h2>Safety issues</h2>
<a class="btn fs-btn mb-3" asp-action="IssueCreate">Report issue</a>
<div class="table-responsive"><table class="table fs-table">
<thead><tr><th>Date</th><th>Issue</th><th>Severity</th><th>Status</th><th>Corrective action</th><th></th></tr></thead>
<tbody>
@foreach (var x in Model) { <tr><td>@x.ReportedAt.ToString("dd MMM yyyy")</td><td>@x.Title</td><td>@x.Severity</td><td>@x.Status</td><td>@x.CorrectiveAction</td><td><a asp-action="IssueEdit" asp-route-id="@x.Id">Update</a></td></tr> }
@if (!Model.Any()) { <tr><td colspan="6">No issues reported.</td></tr> }
</tbody></table></div>
'@

Page "IssueCreate" '@model SafetyIssue' @'
<h2>Report issue</h2>
<form asp-action="IssueCreate" method="post">
<div asp-validation-summary="All" class="text-danger"></div>
<label class="form-label">What is the problem?</label><input asp-for="Title" class="form-control mb-3" />
<label class="form-label">Severity</label><select asp-for="Severity" class="form-select mb-3"><option>Low</option><option>Medium</option><option>Critical</option></select>
<button class="btn fs-btn">Save</button>
</form>
'@

Page "IssueEdit" '@model SafetyIssue' @'
<h2>@Model.Title</h2>
<form asp-action="IssueEdit" asp-route-id="@Model.Id" method="post">
<div asp-validation-summary="All" class="text-danger"></div>
<label class="form-label">Corrective action</label><textarea name="correctiveAction" maxlength="500" class="form-control mb-3">@Model.CorrectiveAction</textarea>
<label class="form-label">Status</label><select name="status" class="form-select mb-3"><option selected="@(Model.Status == "Open")">Open</option><option selected="@(Model.Status == "Resolved")">Resolved</option></select>
<button class="btn fs-btn">Save</button>
</form>
'@

Page "Reports" '@model Dictionary<string, int>' @'
<h2>Reports</h2>
<form method="get" class="row g-2 mb-3">
<div class="col-md-4"><input type="date" name="from" value="@ViewBag.From" class="form-control" aria-label="From" /></div>
<div class="col-md-4"><input type="date" name="to" value="@ViewBag.To" class="form-control" aria-label="To" /></div>
<div class="col-md-2"><button class="btn fs-btn w-100">Show</button></div>
</form>
<table class="table fs-table"><tbody>
@foreach (var row in Model) { <tr><td>@row.Key</td><td><strong>@row.Value</strong></td></tr> }
</tbody></table>
'@

# Register the two new tables
$db = Join-Path (Get-Location) "Data\CafeteriaDbContext.cs"
$c = [IO.File]::ReadAllText($db)
if ($c -notmatch 'DbSet<FoodInspection>') {
    $c = $c -replace '(?m)^([ \t]*)(public DbSet<TemperatureReading>[^\r\n]*)', "`$1`$2`r`n`$1public DbSet<FoodInspection> FoodInspections { get; set; }`r`n`$1public DbSet<SafetyIssue> SafetyIssues { get; set; }"
    [IO.File]::WriteAllText($db, $c, $utf8)
}

# Remove the orange header box from all Food Safety pages
Get-ChildItem "Views\FoodSafety\*.cshtml" | ForEach-Object {
    $t = [IO.File]::ReadAllText($_.FullName)
    $n = $t -replace '(?s)[ \t]*<header class="fs-hero">.*?</header>\r?\n?', ''
    if ($n -ne $t) { [IO.File]::WriteAllText($_.FullName, $n, $utf8) }
}

Write-Host "Files written. Now run: dotnet build"
