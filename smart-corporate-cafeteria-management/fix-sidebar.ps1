# Run from the project folder. Safe to run more than once.
$p = (Resolve-Path "Views\Shared\_Layout.cshtml").Path
if (-not (Test-Path "$p.bak")) { Copy-Item $p "$p.bak" }
$c = [IO.File]::ReadAllText($p)

# Kitchen staff: no Inventory. Only Admin and Employee: Nutrition
$c = $c.Replace('@if (canViewInventorySidebar)', '@if (canViewInventorySidebar && !isKitchenStaff)')
$c = $c -replace '(<!-- FOOD NUTRITION & ANALYSIS -->\s*@if \()isAdmin \|\| isKitchenStaff \|\| isEmployee \|\| isProcurementStaff\)', '${1}isAdmin || isEmployee)'

# Daily Meal Demand: only Admin
if ($c -notmatch 'demand-admin-only') {
    $c = $c -replace '(?s)([ \t]*<a asp-controller="DailyMealDemand"\s+asp-action="Index".*?asp-action="WeeklyReport".*?</a>)', "@* demand-admin-only *@`r`n@if (isAdmin)`r`n{`r`n`$1`r`n}"
}

# Chef and Cook: no Food Categories, Food Items or Meal Collection
if ($c -notmatch 'var isCook') {
    $code = @'
    var isCook = false;
    if (isKitchenStaff)
    {
        var me = await UserManager.GetUserAsync(User);
        if (me?.StaffID != null)
        {
            var names = await DbContext.StaffRoleAssignments.AsNoTracking()
                .Where(a => a.StaffID == me.StaffID)
                .Join(DbContext.StaffRoles, a => a.RoleID, r => r.RoleID, (a, r) => r.RoleName)
                .ToListAsync();
            isCook = (names.Contains("Chef") || names.Contains("Cook"))
                && !names.Contains("Cafeteria Manager")
                && !names.Contains("Meal Collection Operator");
        }
    }
'@
    $c = [regex]::Replace($c, '(var isProcurementStaff = User\.IsInRole\("Procurement Staff"\);)', { param($m) $m.Value + "`r`n" + $code })
    $c = $c -replace '(?s)([ \t]*<a asp-controller="(?:FoodCategory|FoodItem|MealCollection)"\s+asp-action="(?:Index|History)".*?</a>)', "@if (!isCook)`r`n{`r`n`$1`r`n}"
}

[IO.File]::WriteAllText($p, $c, (New-Object Text.UTF8Encoding($true)))
Write-Host "Sidebar updated."
