using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.Data
{
    /// <summary>
    /// Development-only, explicitly opt-in, insert-only sample data seeder.
    /// Never updates or deletes existing records, never creates Identity accounts,
    /// never writes to wwwroot/uploads or wwwroot/images, never seeds PurchasePayment,
    /// Recipio, or Food Safety records, and executes inside a single DB transaction.
    /// </summary>
    public static class SampleDataSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();

            var logger = scope.ServiceProvider
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("SampleDataSeeder");

            var context = scope.ServiceProvider
                .GetRequiredService<CafeteriaDbContext>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            // Read-only lookup: never create or modify Identity accounts/roles.
            var adminUsers = await userManager.GetUsersInRoleAsync("Admin");
            var adminUser = adminUsers.OrderBy(u => u.Email).FirstOrDefault();

            if (adminUser == null)
            {
                logger.LogWarning(
                    "SampleDataSeeder skipped: no existing Admin account was found to satisfy required audit foreign keys. No accounts were created.");
                return;
            }

            var adminUserId = adminUser.Id;
            var counts = new Dictionary<string, (int Inserted, int Skipped)>(StringComparer.Ordinal);

            // Deterministic anchor based on the current calendar month so dashboards
            // look fresh while repeated runs within the same month are 100% idempotent.
            var currentMonthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var prevMonthStart = currentMonthStart.AddMonths(-1);
            var prevMonthEnd = currentMonthStart.AddDays(-1);
            var currentMonthEnd = currentMonthStart.AddMonths(1).AddDays(-1);
            var yearStart = new DateTime(currentMonthStart.Year, 1, 1);
            var yearEnd = new DateTime(currentMonthStart.Year, 12, 31);
            var anchorNow = currentMonthStart.AddHours(9);

            await using var transaction = await context.Database.BeginTransactionAsync();

            try
            {
                // -----------------------------------------------------------------
                // 1. Departments & Employees
                // -----------------------------------------------------------------
                var departmentSeeds = new[]
                {
                    new { Name = "Software Engineering", Desc = "Core product engineering and platform teams" },
                    new { Name = "Human Resources", Desc = "People operations, talent, and workplace experience" },
                    new { Name = "Finance & Accounts", Desc = "Corporate accounting, budgeting, and payroll" },
                    new { Name = "Operations & Admin", Desc = "Facilities, logistics, and daily office operations" },
                    new { Name = "Sales & Marketing", Desc = "Client growth, partnerships, and communications" }
                };

                var departmentsByName = (await context.Departments.ToListAsync())
                    .GroupBy(d => d.DepartmentName, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                int deptInserted = 0, deptSkipped = 0;
                foreach (var seed in departmentSeeds)
                {
                    if (departmentsByName.ContainsKey(seed.Name))
                    {
                        deptSkipped++;
                        continue;
                    }

                    var entity = new Department
                    {
                        DepartmentName = seed.Name,
                        Description = seed.Desc
                    };
                    context.Departments.Add(entity);
                    departmentsByName[seed.Name] = entity;
                    deptInserted++;
                }
                await context.SaveChangesAsync();
                counts["Department"] = (deptInserted, deptSkipped);

                var employeeSeeds = new[]
                {
                    new { Name = "Tanvir Ahmed", Email = "tanvir.ahmed@cafeteria-demo.local", Phone = "01711000101", Dept = "Software Engineering" },
                    new { Name = "Nusrat Jahan", Email = "nusrat.jahan@cafeteria-demo.local", Phone = "01711000102", Dept = "Software Engineering" },
                    new { Name = "Rakibul Hasan", Email = "rakibul.hasan@cafeteria-demo.local", Phone = "01711000103", Dept = "Software Engineering" },
                    new { Name = "Farhana Yasmin", Email = "farhana.yasmin@cafeteria-demo.local", Phone = "01711000104", Dept = "Software Engineering" },
                    new { Name = "Mehedi Karim", Email = "mehedi.karim@cafeteria-demo.local", Phone = "01711000105", Dept = "Human Resources" },
                    new { Name = "Sadia Afrin", Email = "sadia.afrin@cafeteria-demo.local", Phone = "01711000106", Dept = "Human Resources" },
                    new { Name = "Mahmudul Islam", Email = "mahmudul.islam@cafeteria-demo.local", Phone = "01711000107", Dept = "Finance & Accounts" },
                    new { Name = "Tahmina Akter", Email = "tahmina.akter@cafeteria-demo.local", Phone = "01711000108", Dept = "Finance & Accounts" },
                    new { Name = "Ariful Rahman", Email = "ariful.rahman@cafeteria-demo.local", Phone = "01711000109", Dept = "Operations & Admin" },
                    new { Name = "Sharmin Sultana", Email = "sharmin.sultana@cafeteria-demo.local", Phone = "01711000110", Dept = "Operations & Admin" },
                    new { Name = "Imran Hossain", Email = "imran.hossain@cafeteria-demo.local", Phone = "01711000111", Dept = "Sales & Marketing" },
                    new { Name = "Tasnim Chowdhury", Email = "tasnim.chowdhury@cafeteria-demo.local", Phone = "01711000112", Dept = "Sales & Marketing" },
                    new { Name = "Sabbir Mahmud", Email = "sabbir.mahmud@cafeteria-demo.local", Phone = "01811000113", Dept = "Software Engineering" },
                    new { Name = "Maliha Zaman", Email = "maliha.zaman@cafeteria-demo.local", Phone = "01811000114", Dept = "Operations & Admin" },
                    new { Name = "Fahim Siddiqui", Email = "fahim.siddiqui@cafeteria-demo.local", Phone = "01911000115", Dept = "Sales & Marketing" }
                };

                var existingEmployees = await context.Employees.ToListAsync();
                var empEmails = existingEmployees
                    .Where(e => !string.IsNullOrWhiteSpace(e.Email))
                    .Select(e => e.Email!)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                var empNamePhones = existingEmployees
                    .Select(e => $"{e.EmployeeName}|{e.Phone}")
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                int empInserted = 0, empSkipped = 0;
                foreach (var seed in employeeSeeds)
                {
                    if (empEmails.Contains(seed.Email) ||
                        empNamePhones.Contains($"{seed.Name}|{seed.Phone}"))
                    {
                        empSkipped++;
                        continue;
                    }

                    var entity = new Employee
                    {
                        EmployeeName = seed.Name,
                        Email = seed.Email,
                        Phone = seed.Phone,
                        DepartmentId = departmentsByName[seed.Dept].DepartmentId
                    };
                    context.Employees.Add(entity);
                    existingEmployees.Add(entity);
                    empEmails.Add(seed.Email);
                    empNamePhones.Add($"{seed.Name}|{seed.Phone}");
                    empInserted++;
                }
                await context.SaveChangesAsync();
                counts["Employee"] = (empInserted, empSkipped);

                // -----------------------------------------------------------------
                // 2. Staff Roles, Cafeteria Staff & Role Assignments
                // -----------------------------------------------------------------
                var staffRoleSeeds = new[]
                {
                    new { Name = "Head Chef", Desc = "Leads daily menu preparation and kitchen quality" },
                    new { Name = "Sous Chef", Desc = "Supervises prep stations and curry/rice production" },
                    new { Name = "Prep Assistant", Desc = "Handles washing, cutting, and mise en place" },
                    new { Name = "Serving Staff", Desc = "Manages lunch counter service and refills" },
                    new { Name = "Storekeeper", Desc = "Receives groceries and tracks FEFO inventory" }
                };

                var staffRolesByName = await context.StaffRoles
                    .ToDictionaryAsync(r => r.RoleName, StringComparer.OrdinalIgnoreCase);

                int roleInserted = 0, roleSkipped = 0;
                foreach (var seed in staffRoleSeeds)
                {
                    if (staffRolesByName.ContainsKey(seed.Name))
                    {
                        roleSkipped++;
                        continue;
                    }

                    var entity = new StaffRole
                    {
                        RoleName = seed.Name,
                        Description = seed.Desc
                    };
                    context.StaffRoles.Add(entity);
                    staffRolesByName[seed.Name] = entity;
                    roleInserted++;
                }
                await context.SaveChangesAsync();
                counts["StaffRole"] = (roleInserted, roleSkipped);

                var staffSeeds = new[]
                {
                    new { Name = "Kamrul Islam", Nid = "1986269012301", Gender = "Male", Dob = new DateTime(1986, 4, 12), Phone = "01722000201", Address = "Mirpur 10, Dhaka", Joined = new DateTime(2023, 2, 1), Salary = 42000m, Role = "Head Chef" },
                    new { Name = "Rezaul Karim", Nid = "1990269012302", Gender = "Male", Dob = new DateTime(1990, 8, 25), Phone = "01722000202", Address = "Uttara Sector 7, Dhaka", Joined = new DateTime(2023, 6, 15), Salary = 32000m, Role = "Sous Chef" },
                    new { Name = "Rina Begum", Nid = "1994269012303", Gender = "Female", Dob = new DateTime(1994, 1, 18), Phone = "01822000203", Address = "Mohakhali, Dhaka", Joined = new DateTime(2024, 1, 10), Salary = 20000m, Role = "Prep Assistant" },
                    new { Name = "Sohel Mia", Nid = "1995269012304", Gender = "Male", Dob = new DateTime(1995, 11, 5), Phone = "01922000204", Address = "Badda, Dhaka", Joined = new DateTime(2024, 3, 1), Salary = 18500m, Role = "Serving Staff" },
                    new { Name = "Parvin Akter", Nid = "1992269012305", Gender = "Female", Dob = new DateTime(1992, 7, 30), Phone = "01622000205", Address = "Banani, Dhaka", Joined = new DateTime(2024, 5, 12), Salary = 19000m, Role = "Serving Staff" },
                    new { Name = "Jashim Uddin", Nid = "1989269012306", Gender = "Male", Dob = new DateTime(1989, 3, 9), Phone = "01722000206", Address = "Tejgaon, Dhaka", Joined = new DateTime(2023, 9, 1), Salary = 27000m, Role = "Storekeeper" }
                };

                var staffByNid = await context.CafeteriaStaff
                    .ToDictionaryAsync(s => s.NIDNumber, StringComparer.OrdinalIgnoreCase);

                int staffInserted = 0, staffSkipped = 0;
                foreach (var seed in staffSeeds)
                {
                    if (staffByNid.ContainsKey(seed.Nid))
                    {
                        staffSkipped++;
                        continue;
                    }

                    var entity = new CafeteriaStaff
                    {
                        StaffName = seed.Name,
                        NIDNumber = seed.Nid,
                        Gender = seed.Gender,
                        DateOfBirth = seed.Dob,
                        PhoneNumber = seed.Phone,
                        Address = seed.Address,
                        JoiningDate = seed.Joined,
                        Salary = seed.Salary,
                        Status = true
                    };
                    context.CafeteriaStaff.Add(entity);
                    staffByNid[seed.Nid] = entity;
                    staffInserted++;
                }
                await context.SaveChangesAsync();
                counts["CafeteriaStaff"] = (staffInserted, staffSkipped);

                var existingAssignments = (await context.StaffRoleAssignments
                    .Select(a => new { a.StaffID, a.RoleID })
                    .ToListAsync())
                    .Select(a => (a.StaffID, a.RoleID))
                    .ToHashSet();

                int assignInserted = 0, assignSkipped = 0;
                foreach (var seed in staffSeeds)
                {
                    var staffId = staffByNid[seed.Nid].StaffID;
                    var roleId = staffRolesByName[seed.Role].RoleID;
                    if (!existingAssignments.Add((staffId, roleId)))
                    {
                        assignSkipped++;
                        continue;
                    }

                    context.StaffRoleAssignments.Add(new StaffRoleAssignment
                    {
                        StaffID = staffId,
                        RoleID = roleId
                    });
                    assignInserted++;
                }
                await context.SaveChangesAsync();
                counts["StaffRoleAssignment"] = (assignInserted, assignSkipped);

                // -----------------------------------------------------------------
                // 3. Food Categories & Food Items (ImagePath left null safely)
                // -----------------------------------------------------------------
                var categorySeeds = new[]
                {
                    new { Name = "Rice & Pulao", Desc = "Steamed rice, polao, fried rice, and khichuri staples" },
                    new { Name = "Chicken Dishes", Desc = "Traditional Bangladeshi chicken curries and roasts" },
                    new { Name = "Fish Dishes", Desc = "Freshwater river fish curries and fried specialties" },
                    new { Name = "Beef & Egg", Desc = "Slow-cooked beef curries and egg preparations" },
                    new { Name = "Lentils & Dal", Desc = "Comforting daily dal and lentil soups" },
                    new { Name = "Vegetables & Bhorta", Desc = "Seasonal vegetable mixes and spiced bhortas" },
                    new { Name = "Fresh Salads", Desc = "Crisp cucumber, carrot, tomato, and mixed salads" }
                };

                var categoriesByName = (await context.FoodCategories.ToListAsync())
                    .GroupBy(c => c.CategoryName, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                int catInserted = 0, catSkipped = 0;
                foreach (var seed in categorySeeds)
                {
                    if (categoriesByName.ContainsKey(seed.Name))
                    {
                        catSkipped++;
                        continue;
                    }

                    var entity = new FoodCategory
                    {
                        CategoryName = seed.Name,
                        Description = seed.Desc,
                        ImagePath = null
                    };
                    context.FoodCategories.Add(entity);
                    categoriesByName[seed.Name] = entity;
                    catInserted++;
                }
                await context.SaveChangesAsync();
                counts["FoodCategory"] = (catInserted, catSkipped);

                var foodItemSeeds = new[]
                {
                    new { Name = "Steamed Miniket Rice", Cat = "Rice & Pulao", Desc = "Fluffy daily steamed Miniket rice" },
                    new { Name = "Vegetable Fried Rice", Cat = "Rice & Pulao", Desc = "Wok-tossed rice with mixed seasonal vegetables" },
                    new { Name = "Bhuna Khichuri", Cat = "Rice & Pulao", Desc = "Aromatic rice and roasted moong dal khichuri" },
                    new { Name = "Chicken Curry", Cat = "Chicken Dishes", Desc = "Homestyle Bangladeshi chicken curry with potatoes" },
                    new { Name = "Chicken Roast", Cat = "Chicken Dishes", Desc = "Mild spiced festive chicken roast" },
                    new { Name = "Rui Fish Curry", Cat = "Fish Dishes", Desc = "Rui fish simmered in tomato, onion, and cumin gravy" },
                    new { Name = "Katla Fish Bhuna", Cat = "Fish Dishes", Desc = "Rich onion-based Katla fish bhuna" },
                    new { Name = "Beef Kala Bhuna", Cat = "Beef & Egg", Desc = "Slow-roasted dark spiced beef bhuna" },
                    new { Name = "Egg Curry", Cat = "Beef & Egg", Desc = "Boiled egg cooked in light spiced gravy" },
                    new { Name = "Thick Masoor Dal", Cat = "Lentils & Dal", Desc = "Red lentil dal tempered with garlic and cumin" },
                    new { Name = "Mixed Vegetable Curry", Cat = "Vegetables & Bhorta", Desc = "Seasonal vegetables cooked with light turmeric" },
                    new { Name = "Aloo Bhorta", Cat = "Vegetables & Bhorta", Desc = "Mashed potato with mustard oil, onion, and chili" },
                    new { Name = "Cucumber Salad", Cat = "Fresh Salads", Desc = "Chilled sliced cucumber with lemon and green chili" },
                    new { Name = "Carrot Salad", Cat = "Fresh Salads", Desc = "Fresh julienned carrot tossed with lime" },
                    new { Name = "Tomato Salad", Cat = "Fresh Salads", Desc = "Ripe tomato slices with red onion and coriander" },
                    new { Name = "Mixed Vegetable Salad", Cat = "Fresh Salads", Desc = "Crisp cucumber, carrot, tomato, and onion medley" }
                };

                var existingFoodKeys = (await context.FoodItems
                    .Select(f => new { f.FoodName, f.CategoryID })
                    .ToListAsync())
                    .Select(f => $"{f.FoodName}|{f.CategoryID}")
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                int fiInserted = 0, fiSkipped = 0;
                foreach (var seed in foodItemSeeds)
                {
                    var catId = categoriesByName[seed.Cat].CategoryID;
                    var key = $"{seed.Name}|{catId}";
                    if (!existingFoodKeys.Add(key))
                    {
                        fiSkipped++;
                        continue;
                    }

                    context.FoodItems.Add(new FoodItem
                    {
                        FoodName = seed.Name,
                        CategoryID = catId,
                        Description = seed.Desc,
                        ImagePath = null,
                        IsActive = true
                    });
                    fiInserted++;
                }
                await context.SaveChangesAsync();
                counts["FoodItem"] = (fiInserted, fiSkipped);

                var allFoodItems = await context.FoodItems.ToListAsync();
                var foodItemByName = allFoodItems
                    .GroupBy(f => f.FoodName, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                // -----------------------------------------------------------------
                // 4. Ingredients & Nutrition Profiles
                // -----------------------------------------------------------------
                var ingredientSeeds = new[]
                {
                    new { Name = "Miniket Rice", Unit = "kg", Cal = 365m, Prot = 7.1m, Carb = 80.0m, Fat = 0.7m, Fiber = 1.3m, Sugar = 0.1m, Sodium = 5m, Basis = "100g" },
                    new { Name = "Masoor Dal", Unit = "kg", Cal = 352m, Prot = 24.6m, Carb = 63.4m, Fat = 1.1m, Fiber = 10.7m, Sugar = 2.0m, Sodium = 6m, Basis = "100g" },
                    new { Name = "Chicken Breast", Unit = "kg", Cal = 165m, Prot = 31.0m, Carb = 0.0m, Fat = 3.6m, Fiber = 0.0m, Sugar = 0.0m, Sodium = 74m, Basis = "100g" },
                    new { Name = "Rui Fish", Unit = "kg", Cal = 97m, Prot = 16.6m, Carb = 0.0m, Fat = 3.1m, Fiber = 0.0m, Sugar = 0.0m, Sodium = 55m, Basis = "100g" },
                    new { Name = "Beef Boneless", Unit = "kg", Cal = 250m, Prot = 26.0m, Carb = 0.0m, Fat = 15.0m, Fiber = 0.0m, Sugar = 0.0m, Sodium = 72m, Basis = "100g" },
                    new { Name = "Egg", Unit = "pcs", Cal = 155m, Prot = 13.0m, Carb = 1.1m, Fat = 11.0m, Fiber = 0.0m, Sugar = 1.1m, Sodium = 124m, Basis = "100g" },
                    new { Name = "Potato", Unit = "kg", Cal = 77m, Prot = 2.0m, Carb = 17.5m, Fat = 0.1m, Fiber = 2.2m, Sugar = 0.8m, Sodium = 6m, Basis = "100g" },
                    new { Name = "Onion", Unit = "kg", Cal = 40m, Prot = 1.1m, Carb = 9.3m, Fat = 0.1m, Fiber = 1.7m, Sugar = 4.2m, Sodium = 4m, Basis = "100g" },
                    new { Name = "Garlic", Unit = "kg", Cal = 149m, Prot = 6.4m, Carb = 33.1m, Fat = 0.5m, Fiber = 2.1m, Sugar = 1.0m, Sodium = 17m, Basis = "100g" },
                    new { Name = "Ginger", Unit = "kg", Cal = 80m, Prot = 1.8m, Carb = 17.8m, Fat = 0.8m, Fiber = 2.0m, Sugar = 1.7m, Sodium = 13m, Basis = "100g" },
                    new { Name = "Tomato", Unit = "kg", Cal = 18m, Prot = 0.9m, Carb = 3.9m, Fat = 0.2m, Fiber = 1.2m, Sugar = 2.6m, Sodium = 5m, Basis = "100g" },
                    new { Name = "Cucumber", Unit = "kg", Cal = 15m, Prot = 0.7m, Carb = 3.6m, Fat = 0.1m, Fiber = 0.5m, Sugar = 1.7m, Sodium = 2m, Basis = "100g" },
                    new { Name = "Carrot", Unit = "kg", Cal = 41m, Prot = 0.9m, Carb = 9.6m, Fat = 0.2m, Fiber = 2.8m, Sugar = 4.7m, Sodium = 69m, Basis = "100g" },
                    new { Name = "Soybean Oil", Unit = "L", Cal = 884m, Prot = 0.0m, Carb = 0.0m, Fat = 100.0m, Fiber = 0.0m, Sugar = 0.0m, Sodium = 0m, Basis = "100g" },
                    new { Name = "Mustard Oil", Unit = "L", Cal = 884m, Prot = 0.0m, Carb = 0.0m, Fat = 100.0m, Fiber = 0.0m, Sugar = 0.0m, Sodium = 0m, Basis = "100g" },
                    new { Name = "Turmeric Powder", Unit = "kg", Cal = 312m, Prot = 9.7m, Carb = 67.1m, Fat = 3.3m, Fiber = 22.7m, Sugar = 3.2m, Sodium = 27m, Basis = "100g" }
                };

                var ingredientsByName = await context.Ingredients
                    .ToDictionaryAsync(i => i.IngredientName, StringComparer.OrdinalIgnoreCase);

                int ingInserted = 0, ingSkipped = 0;
                foreach (var seed in ingredientSeeds)
                {
                    if (ingredientsByName.ContainsKey(seed.Name))
                    {
                        ingSkipped++;
                        continue;
                    }

                    var entity = new Ingredient
                    {
                        IngredientName = seed.Name,
                        Unit = seed.Unit,
                        IsActive = true,
                        ImagePath = null
                    };
                    context.Ingredients.Add(entity);
                    ingredientsByName[seed.Name] = entity;
                    ingInserted++;
                }
                await context.SaveChangesAsync();
                counts["Ingredient"] = (ingInserted, ingSkipped);

                var nutritionByKey = await context.IngredientNutritions
                    .ToDictionaryAsync(n => $"{n.IngredientId}|{n.ProfileName}", StringComparer.OrdinalIgnoreCase);

                int nutInserted = 0, nutSkipped = 0;
                foreach (var seed in ingredientSeeds)
                {
                    var ingId = ingredientsByName[seed.Name].IngredientId;
                    var key = $"{ingId}|Default";
                    if (nutritionByKey.ContainsKey(key))
                    {
                        nutSkipped++;
                        continue;
                    }

                    var entity = new IngredientNutrition
                    {
                        IngredientId = ingId,
                        ProfileName = "Default",
                        Calories = seed.Cal,
                        Protein = seed.Prot,
                        Carbohydrates = seed.Carb,
                        Fat = seed.Fat,
                        Fiber = seed.Fiber,
                        Sugar = seed.Sugar,
                        Sodium = seed.Sodium,
                        NutritionUnit = "100g",
                        NutritionBasis = seed.Basis,
                        DataSource = "Sample Seed Reference",
                        ConversionIsApproximate = true,
                        UpdatedAt = anchorNow
                    };
                    context.IngredientNutritions.Add(entity);
                    nutritionByKey[key] = entity;
                    nutInserted++;
                }
                await context.SaveChangesAsync();
                counts["IngredientNutrition"] = (nutInserted, nutSkipped);

                // -----------------------------------------------------------------
                // 5. Recipes & Recipe Ingredients (ImagePath left null safely)
                // -----------------------------------------------------------------
                var recipeSeeds = new[]
                {
                    new
                    {
                        Name = "Bangladeshi Chicken Curry",
                        Desc = "Homestyle chicken curry cooked with onion, garlic, ginger, and potato",
                        Serving = 50, Prep = 25, Cook = 45,
                        Steps = "1. Marinate chicken with turmeric and salt. 2. Saute onion, garlic, and ginger in soybean oil. 3. Add chicken and potatoes, simmer until tender.",
                        Items = new[] { ("Chicken Breast", 6.500m, "kg"), ("Potato", 2.000m, "kg"), ("Onion", 1.500m, "kg"), ("Garlic", 0.250m, "kg"), ("Ginger", 0.200m, "kg"), ("Soybean Oil", 0.600m, "L"), ("Turmeric Powder", 0.080m, "kg") }
                    },
                    new
                    {
                        Name = "Rui Fish Curry",
                        Desc = "Freshwater Rui fish cooked in light tomato and onion gravy",
                        Serving = 50, Prep = 20, Cook = 35,
                        Steps = "1. Lightly fry turmeric-coated Rui pieces in mustard oil. 2. Cook onion, tomato, and garlic paste. 3. Simmer fish gently until gravy thickens.",
                        Items = new[] { ("Rui Fish", 6.000m, "kg"), ("Tomato", 1.800m, "kg"), ("Onion", 1.200m, "kg"), ("Garlic", 0.150m, "kg"), ("Mustard Oil", 0.500m, "L"), ("Turmeric Powder", 0.060m, "kg") }
                    },
                    new
                    {
                        Name = "Thick Masoor Dal",
                        Desc = "Daily red lentil soup tempered with fried garlic and onion",
                        Serving = 60, Prep = 10, Cook = 30,
                        Steps = "1. Rinse and boil masoor dal with turmeric until soft. 2. Whisk smooth. 3. Temper with sliced onion and garlic in soybean oil.",
                        Items = new[] { ("Masoor Dal", 3.000m, "kg"), ("Onion", 0.600m, "kg"), ("Garlic", 0.150m, "kg"), ("Soybean Oil", 0.250m, "L"), ("Turmeric Powder", 0.040m, "kg") }
                    },
                    new
                    {
                        Name = "Vegetable Fried Rice",
                        Desc = "Light office lunch fried rice with carrot and onion",
                        Serving = 50, Prep = 20, Cook = 25,
                        Steps = "1. Cook and cool Miniket rice. 2. Stir-fry diced carrot and onion in soybean oil. 3. Toss rice over high heat with light seasoning.",
                        Items = new[] { ("Miniket Rice", 5.500m, "kg"), ("Carrot", 1.200m, "kg"), ("Onion", 0.800m, "kg"), ("Soybean Oil", 0.450m, "L") }
                    },
                    new
                    {
                        Name = "Beef Kala Bhuna",
                        Desc = "Slow-cooked spiced boneless beef dish for special lunch days",
                        Serving = 40, Prep = 30, Cook = 90,
                        Steps = "1. Mix beef with onion, garlic, ginger, and oil. 2. Slow cook until deep brown and tender. 3. Finish with mustard oil.",
                        Items = new[] { ("Beef Boneless", 6.000m, "kg"), ("Onion", 2.000m, "kg"), ("Garlic", 0.300m, "kg"), ("Ginger", 0.250m, "kg"), ("Mustard Oil", 0.500m, "L") }
                    },
                    new
                    {
                        Name = "Homestyle Egg Curry",
                        Desc = "Boiled eggs simmered in tomato-onion gravy",
                        Serving = 50, Prep = 15, Cook = 25,
                        Steps = "1. Boil and peel eggs. 2. Prepare onion, tomato, and turmeric gravy in soybean oil. 3. Simmer eggs for 10 minutes.",
                        Items = new[] { ("Egg", 50.000m, "pcs"), ("Tomato", 1.500m, "kg"), ("Onion", 1.200m, "kg"), ("Soybean Oil", 0.350m, "L"), ("Turmeric Powder", 0.050m, "kg") }
                    },
                    new
                    {
                        Name = "Aloo Bhorta",
                        Desc = "Classic mashed potato with raw onion and mustard oil",
                        Serving = 60, Prep = 15, Cook = 25,
                        Steps = "1. Boil and mash potatoes while warm. 2. Fold in finely sliced onion and mustard oil.",
                        Items = new[] { ("Potato", 5.000m, "kg"), ("Onion", 0.700m, "kg"), ("Mustard Oil", 0.250m, "L") }
                    },
                    new
                    {
                        Name = "Mixed Vegetable Salad",
                        Desc = "Crisp lunch salad of cucumber, carrot, tomato, and onion",
                        Serving = 60, Prep = 20, Cook = 0,
                        Steps = "1. Wash all vegetables thoroughly. 2. Slice cucumber, carrot, tomato, and onion. 3. Toss fresh before serving.",
                        Items = new[] { ("Cucumber", 2.500m, "kg"), ("Carrot", 1.500m, "kg"), ("Tomato", 2.000m, "kg"), ("Onion", 0.600m, "kg") }
                    }
                };

                var recipesByName = (await context.Recipes.ToListAsync())
                    .GroupBy(r => r.RecipeName, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                int recInserted = 0, recSkipped = 0;
                foreach (var seed in recipeSeeds)
                {
                    if (recipesByName.ContainsKey(seed.Name))
                    {
                        recSkipped++;
                        continue;
                    }

                    var entity = new Recipe
                    {
                        RecipeName = seed.Name,
                        Description = seed.Desc,
                        ServingSize = seed.Serving,
                        PreparationTimeMinutes = seed.Prep,
                        CookingTimeMinutes = seed.Cook,
                        PreparationInstructions = seed.Steps,
                        ImagePath = null
                    };
                    context.Recipes.Add(entity);
                    recipesByName[seed.Name] = entity;
                    recInserted++;
                }
                await context.SaveChangesAsync();
                counts["Recipe"] = (recInserted, recSkipped);

                var existingRecipeIngKeys = (await context.RecipeIngredients
                    .Select(ri => new { ri.RecipeId, ri.IngredientId, ri.IngredientNutritionId })
                    .ToListAsync())
                    .ToList();
                var recipeIngSet = existingRecipeIngKeys
                    .Select(x => $"{x.RecipeId}|{x.IngredientId}")
                    .ToHashSet(StringComparer.Ordinal);
                var recipeNutSet = existingRecipeIngKeys
                    .Where(x => x.IngredientNutritionId.HasValue)
                    .Select(x => $"{x.RecipeId}|{x.IngredientNutritionId!.Value}")
                    .ToHashSet(StringComparer.Ordinal);

                int riInserted = 0, riSkipped = 0;
                foreach (var seed in recipeSeeds)
                {
                    var recipeId = recipesByName[seed.Name].RecipeId;
                    foreach (var (ingName, qty, unit) in seed.Items)
                    {
                        var ingId = ingredientsByName[ingName].IngredientId;
                        var nutKey = $"{ingId}|Default";
                        int? nutId = nutritionByKey.TryGetValue(nutKey, out var nut) ? nut.IngredientNutritionId : null;

                        if (recipeIngSet.Contains($"{recipeId}|{ingId}") ||
                            (nutId.HasValue && recipeNutSet.Contains($"{recipeId}|{nutId.Value}")))
                        {
                            riSkipped++;
                            continue;
                        }

                        context.RecipeIngredients.Add(new RecipeIngredient
                        {
                            RecipeId = recipeId,
                            IngredientId = ingId,
                            IngredientNutritionId = nutId,
                            Quantity = qty,
                            Unit = unit
                        });
                        recipeIngSet.Add($"{recipeId}|{ingId}");
                        if (nutId.HasValue)
                        {
                            recipeNutSet.Add($"{recipeId}|{nutId.Value}");
                        }
                        riInserted++;
                    }
                }
                await context.SaveChangesAsync();
                counts["RecipeIngredient"] = (riInserted, riSkipped);

                // -----------------------------------------------------------------
                // 6. Daily Menus & Menu Items (10 previous-month weekdays + current month start)
                // -----------------------------------------------------------------
                var menuDates = new[]
                {
                    prevMonthStart.AddDays(0),
                    prevMonthStart.AddDays(1),
                    prevMonthStart.AddDays(2),
                    prevMonthStart.AddDays(6),
                    prevMonthStart.AddDays(7),
                    prevMonthStart.AddDays(13),
                    prevMonthStart.AddDays(14),
                    prevMonthStart.AddDays(20),
                    prevMonthStart.AddDays(21),
                    prevMonthStart.AddDays(27),
                    currentMonthStart,
                    currentMonthStart.AddDays(1)
                };

                var menusByDate = (await context.DailyMenus.ToListAsync())
                    .GroupBy(m => m.MenuDate.Date)
                    .ToDictionary(g => g.Key, g => g.First());

                var menuTemplates = new[]
                {
                    new { Desc = "Classic Rice, Chicken Curry & Dal Lunch", Items = new[] { "Steamed Miniket Rice", "Chicken Curry", "Thick Masoor Dal", "Cucumber Salad" } },
                    new { Desc = "Traditional Rui Fish & Bhorta Lunch", Items = new[] { "Steamed Miniket Rice", "Rui Fish Curry", "Aloo Bhorta", "Tomato Salad" } },
                    new { Desc = "Fried Rice & Chicken Roast Special", Items = new[] { "Vegetable Fried Rice", "Chicken Roast", "Mixed Vegetable Salad" } },
                    new { Desc = "Executive Beef Kala Bhuna & Khichuri", Items = new[] { "Bhuna Khichuri", "Beef Kala Bhuna", "Carrot Salad" } },
                    new { Desc = "Balanced Egg Curry & Mixed Veg Lunch", Items = new[] { "Steamed Miniket Rice", "Egg Curry", "Mixed Vegetable Curry", "Thick Masoor Dal", "Mixed Vegetable Salad" } }
                };

                int dmInserted = 0, dmSkipped = 0;
                for (int i = 0; i < menuDates.Length; i++)
                {
                    var d = menuDates[i].Date;
                    if (menusByDate.ContainsKey(d))
                    {
                        dmSkipped++;
                        continue;
                    }

                    var tpl = menuTemplates[i % menuTemplates.Length];
                    var entity = new DailyMenu
                    {
                        MenuDate = d,
                        Description = tpl.Desc,
                        IsPublished = true
                    };
                    context.DailyMenus.Add(entity);
                    menusByDate[d] = entity;
                    dmInserted++;
                }
                await context.SaveChangesAsync();
                counts["DailyMenu"] = (dmInserted, dmSkipped);

                var existingMenuItemKeys = (await context.DailyMenuItems
                    .Select(mi => new { mi.MenuID, mi.FoodItemID })
                    .ToListAsync())
                    .Select(mi => (mi.MenuID, mi.FoodItemID))
                    .ToHashSet();

                int dmiInserted = 0, dmiSkipped = 0;
                for (int i = 0; i < menuDates.Length; i++)
                {
                    var menu = menusByDate[menuDates[i].Date];
                    var tpl = menuTemplates[i % menuTemplates.Length];
                    foreach (var itemName in tpl.Items)
                    {
                        if (!foodItemByName.TryGetValue(itemName, out var foodItem))
                        {
                            dmiSkipped++;
                            continue;
                        }

                        if (!existingMenuItemKeys.Add((menu.MenuID, foodItem.FoodItemId)))
                        {
                            dmiSkipped++;
                            continue;
                        }

                        context.DailyMenuItems.Add(new DailyMenuItem
                        {
                            MenuID = menu.MenuID,
                            FoodItemID = foodItem.FoodItemId
                        });
                        dmiInserted++;
                    }
                }
                await context.SaveChangesAsync();
                counts["DailyMenuItem"] = (dmiInserted, dmiSkipped);

                // -----------------------------------------------------------------
                // 7. Daily Meal Demand, Meal Tokens, Meal Collections & Feedback
                // -----------------------------------------------------------------
                var existingDemandDates = (await context.DailyMealDemands
                    .Select(d => d.DemandDate.Date)
                    .ToListAsync())
                    .ToHashSet();

                int demInserted = 0, demSkipped = 0;
                for (int i = 0; i < menuDates.Length; i++)
                {
                    var d = menuDates[i].Date;
                    if (!existingDemandDates.Add(d))
                    {
                        demSkipped++;
                        continue;
                    }

                    context.DailyMealDemands.Add(new DailyMealDemand
                    {
                        DemandDate = d,
                        ExpectedMeals = 10 + (i % 5) * 2,
                        CreatedAt = d.AddHours(8)
                    });
                    demInserted++;
                }
                await context.SaveChangesAsync();
                counts["DailyMealDemand"] = (demInserted, demSkipped);

                var orderedEmployees = existingEmployees
                    .OrderBy(e => e.EmployeeId)
                    .Take(12)
                    .ToList();

                var existingTokenNumbers = (await context.MealTokens
                    .Select(t => t.TokenNumber)
                    .ToListAsync())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                var existingTokenEmpDates = (await context.MealTokens
                    .Select(t => new { t.EmployeeID, t.TokenDate })
                    .ToListAsync())
                    .Select(t => (t.EmployeeID, t.TokenDate.Date))
                    .ToHashSet();

                var existingCollectionKeys = (await context.MealCollections
                    .Select(c => new { c.EmployeeID, c.CollectionDate })
                    .ToListAsync())
                    .Select(c => (c.EmployeeID, c.CollectionDate.Date))
                    .ToHashSet();

                var activeTokenDates = menuDates.Take(6).ToArray();
                int tokInserted = 0, tokSkipped = 0;
                int colInserted = 0, colSkipped = 0;

                for (int di = 0; di < activeTokenDates.Length; di++)
                {
                    var d = activeTokenDates[di].Date;
                    for (int ei = 0; ei < Math.Min(8, orderedEmployees.Count); ei++)
                    {
                        var emp = orderedEmployees[(ei + di) % orderedEmployees.Count];
                        var tokenNumber = $"TK-{d:yyyyMMdd}-{emp.EmployeeId:D3}";
                        bool isActiveTodaySample = di == activeTokenDates.Length - 1 && ei >= 6;

                        if (existingTokenNumbers.Contains(tokenNumber) ||
                            existingTokenEmpDates.Contains((emp.EmployeeId, d)))
                        {
                            tokSkipped++;
                        }
                        else
                        {
                            context.MealTokens.Add(new MealToken
                            {
                                EmployeeID = emp.EmployeeId,
                                TokenNumber = tokenNumber,
                                TokenDate = d,
                                Status = isActiveTodaySample ? "Active" : "Used",
                                GeneratedAt = d.AddHours(9).AddMinutes(ei * 5),
                                UsedAt = isActiveTodaySample ? null : d.AddHours(13).AddMinutes(ei * 4),
                                CelebrationShown = !isActiveTodaySample
                            });
                            existingTokenNumbers.Add(tokenNumber);
                            existingTokenEmpDates.Add((emp.EmployeeId, d));
                            tokInserted++;
                        }

                        if (!isActiveTodaySample)
                        {
                            if (existingCollectionKeys.Contains((emp.EmployeeId, d)))
                            {
                                colSkipped++;
                            }
                            else
                            {
                                context.MealCollections.Add(new MealCollection
                                {
                                    EmployeeID = emp.EmployeeId,
                                    CollectionDate = d,
                                    CollectionTime = new TimeSpan(13, ei * 4, 0),
                                    Status = "Approved"
                                });
                                existingCollectionKeys.Add((emp.EmployeeId, d));
                                colInserted++;
                            }
                        }
                    }
                }
                await context.SaveChangesAsync();
                counts["MealToken"] = (tokInserted, tokSkipped);
                counts["MealCollection"] = (colInserted, colSkipped);

                var feedbackComments = new[]
                {
                    new { Rating = 5, Text = "Chicken curry and warm Miniket rice were delicious today." },
                    new { Rating = 4, Text = "Good portion size and fresh cucumber salad." },
                    new { Rating = 5, Text = "Rui fish curry tasted just like homestyle cooking." },
                    new { Rating = 4, Text = "Dal was well seasoned; queue moved quickly." },
                    new { Rating = 3, Text = "Good lunch overall, slightly less salt would be ideal." },
                    new { Rating = 5, Text = "Beef kala bhuna and khichuri made a fantastic lunch." },
                    new { Rating = 4, Text = "Clean dining counter and crisp vegetable salad." },
                    new { Rating = 4, Text = "Loved the fried rice option for variety." },
                    new { Rating = 5, Text = "Aloo bhorta was a great addition alongside fish curry." },
                    new { Rating = 4, Text = "Consistent quality and timely serving." }
                };

                var usedCollectionIds = (await context.EmployeeFeedbacks
                    .Where(f => f.CollectionID.HasValue)
                    .Select(f => f.CollectionID!.Value)
                    .ToListAsync())
                    .ToHashSet();

                var candidateCollections = await context.MealCollections
                    .OrderBy(c => c.CollectionDate)
                    .ThenBy(c => c.CollectionID)
                    .Take(feedbackComments.Length)
                    .ToListAsync();

                int fbInserted = 0, fbSkipped = 0;
                for (int i = 0; i < candidateCollections.Count && i < feedbackComments.Length; i++)
                {
                    var col = candidateCollections[i];
                    if (usedCollectionIds.Contains(col.CollectionID))
                    {
                        fbSkipped++;
                        continue;
                    }

                    var fb = feedbackComments[i];
                    context.EmployeeFeedbacks.Add(new EmployeeFeedback
                    {
                        CollectionID = col.CollectionID,
                        UserId = null,
                        MealDate = col.CollectionDate.Date,
                        Rating = fb.Rating,
                        Comments = fb.Text,
                        SubmittedAt = col.CollectionDate.Date.AddHours(14).AddMinutes(i * 3)
                    });
                    usedCollectionIds.Add(col.CollectionID);
                    fbInserted++;
                }
                await context.SaveChangesAsync();
                counts["EmployeeFeedback"] = (fbInserted, fbSkipped);

                // -----------------------------------------------------------------
                // 8. Kitchen Tasks
                // -----------------------------------------------------------------
                var staffList = staffByNid.Values.OrderBy(s => s.StaffName).ToList();
                if (staffList.Count > 0)
                {
                    var taskSeeds = new[]
                    {
                        new { Date = prevMonthStart.AddDays(27), Title = "Prepare Miniket Rice Batch", Desc = "Wash and steam rice for lunch service", Status = "Completed", Priority = "High", StaffIdx = 0 },
                        new { Date = prevMonthStart.AddDays(27), Title = "Cook Rui Fish Curry", Desc = "Prepare gravy and simmer fish portions", Status = "Completed", Priority = "High", StaffIdx = 1 },
                        new { Date = currentMonthStart, Title = "Prep Fresh Salad Station", Desc = "Slice cucumber, carrot, tomato, and onion", Status = "In Progress", Priority = "Medium", StaffIdx = 2 },
                        new { Date = currentMonthStart, Title = "Set Up Lunch Serving Counter", Desc = "Arrange chafing dishes, ladles, and napkins", Status = "Pending", Priority = "Medium", StaffIdx = 3 },
                        new { Date = currentMonthStart.AddDays(1), Title = "Audit FEFO Dry Store Shelves", Desc = "Check expiry dates on rice, dal, and oils", Status = "Pending", Priority = "Low", StaffIdx = 5 },
                        new { Date = currentMonthStart.AddDays(1), Title = "Marinate Chicken for Lunch", Desc = "Prep turmeric-ginger marinade for next service", Status = "Pending", Priority = "High", StaffIdx = 0 }
                    };

                    var existingTaskKeys = (await context.KitchenTasks
                        .Select(t => new { t.TaskDate, t.TaskTitle })
                        .ToListAsync())
                        .Select(t => $"{t.TaskDate:yyyy-MM-dd}|{t.TaskTitle}")
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);

                    int ktInserted = 0, ktSkipped = 0;
                    foreach (var seed in taskSeeds)
                    {
                        var key = $"{seed.Date:yyyy-MM-dd}|{seed.Title}";
                        if (!existingTaskKeys.Add(key))
                        {
                            ktSkipped++;
                            continue;
                        }

                        var assignedStaff = staffList[seed.StaffIdx % staffList.Count];
                        context.KitchenTasks.Add(new KitchenTask
                        {
                            TaskTitle = seed.Title,
                            Description = seed.Desc,
                            TaskDate = seed.Date.Date,
                            AssignedToStaffID = assignedStaff.StaffID,
                            Status = seed.Status,
                            Priority = seed.Priority,
                            CreatedByUserId = adminUserId,
                            CreatedAt = seed.Date.Date.AddHours(7)
                        });
                        ktInserted++;
                    }
                    await context.SaveChangesAsync();
                    counts["KitchenTask"] = (ktInserted, ktSkipped);
                }

                // -----------------------------------------------------------------
                // 9. Suppliers
                // -----------------------------------------------------------------
                var supplierSeeds = new[]
                {
                    new { Name = "Padma Agro Traders", Contact = "Anwar Hossain", Phone = "01733000301", Email = "sales@padmaagro-demo.local", Address = "Karwan Bazar, Dhaka" },
                    new { Name = "Bengal Poultry Supply", Contact = "Farid Uddin", Phone = "01733000302", Email = "orders@bengalpoultry-demo.local", Address = "Mohammadpur Krishi Market, Dhaka" },
                    new { Name = "Meghna River Fisheries", Contact = "Liton Das", Phone = "01833000303", Email = "info@meghnafish-demo.local", Address = "Jatrabari Fish Market, Dhaka" },
                    new { Name = "Dhaka Fresh Produce", Contact = "Rubel Mia", Phone = "01933000304", Email = "contact@dhakafresh-demo.local", Address = "Mirpur 1 Wholesale Market, Dhaka" },
                    new { Name = "Shonar Bangla Oil & Spice", Contact = "Nasir Ahmed", Phone = "01633000305", Email = "supply@shonaroil-demo.local", Address = "Chawk Bazar, Dhaka" }
                };

                var suppliersByName = (await context.Suppliers.ToListAsync())
                    .GroupBy(s => s.SupplierName, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                int supInserted = 0, supSkipped = 0;
                foreach (var seed in supplierSeeds)
                {
                    if (suppliersByName.ContainsKey(seed.Name))
                    {
                        supSkipped++;
                        continue;
                    }

                    var entity = new Supplier
                    {
                        SupplierName = seed.Name,
                        ContactPerson = seed.Contact,
                        Phone = seed.Phone,
                        Email = seed.Email,
                        Address = seed.Address,
                        IsActive = true
                    };
                    context.Suppliers.Add(entity);
                    suppliersByName[seed.Name] = entity;
                    supInserted++;
                }
                await context.SaveChangesAsync();
                counts["Supplier"] = (supInserted, supSkipped);

                // -----------------------------------------------------------------
                // 10. Inventory Categories, Items, FEFO Batches & Stock Transactions
                // -----------------------------------------------------------------
                var invCatSeeds = new[]
                {
                    new { Name = "Grains & Lentils", Desc = "Rice, dal, and dry staples" },
                    new { Name = "Meat, Fish & Egg", Desc = "Chilled and frozen protein supplies" },
                    new { Name = "Fresh Vegetables", Desc = "Daily vegetables and salad produce" },
                    new { Name = "Oils & Spices", Desc = "Cooking oils and dry ground spices" }
                };

                var invCatsByName = (await context.InventoryCategories.ToListAsync())
                    .GroupBy(c => c.CategoryName, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                int icInserted = 0, icSkipped = 0;
                foreach (var seed in invCatSeeds)
                {
                    if (invCatsByName.ContainsKey(seed.Name))
                    {
                        icSkipped++;
                        continue;
                    }

                    var entity = new InventoryCategory
                    {
                        CategoryName = seed.Name,
                        Description = seed.Desc,
                        IsActive = true
                    };
                    context.InventoryCategories.Add(entity);
                    invCatsByName[seed.Name] = entity;
                    icInserted++;
                }
                await context.SaveChangesAsync();
                counts["InventoryCategory"] = (icInserted, icSkipped);

                var invItemSeeds = new[]
                {
                    new { Name = "Miniket Rice", Code = "INV-RICE-01", Cat = "Grains & Lentils", Unit = "kg", Min = 25m, Reorder = 40m, Ing = "Miniket Rice", Sup = "Padma Agro Traders", Qty = 100m, Remain = 75m, ExpDays = 180 },
                    new { Name = "Masoor Dal", Code = "INV-DAL-01", Cat = "Grains & Lentils", Unit = "kg", Min = 10m, Reorder = 20m, Ing = "Masoor Dal", Sup = "Padma Agro Traders", Qty = 40m, Remain = 28m, ExpDays = 150 },
                    new { Name = "Chicken Breast", Code = "INV-CHKN-01", Cat = "Meat, Fish & Egg", Unit = "kg", Min = 10m, Reorder = 15m, Ing = "Chicken Breast", Sup = "Bengal Poultry Supply", Qty = 30m, Remain = 12m, ExpDays = 5 },
                    new { Name = "Rui Fish", Code = "INV-FISH-01", Cat = "Meat, Fish & Egg", Unit = "kg", Min = 8m, Reorder = 15m, Ing = "Rui Fish", Sup = "Meghna River Fisheries", Qty = 25m, Remain = 10m, ExpDays = 4 },
                    new { Name = "Beef Boneless", Code = "INV-BEEF-01", Cat = "Meat, Fish & Egg", Unit = "kg", Min = 8m, Reorder = 12m, Ing = "Beef Boneless", Sup = "Bengal Poultry Supply", Qty = 20m, Remain = 14m, ExpDays = 7 },
                    new { Name = "Egg", Code = "INV-EGG-01", Cat = "Meat, Fish & Egg", Unit = "pcs", Min = 120m, Reorder = 200m, Ing = "Egg", Sup = "Bengal Poultry Supply", Qty = 300m, Remain = 180m, ExpDays = 12 },
                    new { Name = "Potato", Code = "INV-POT-01", Cat = "Fresh Vegetables", Unit = "kg", Min = 15m, Reorder = 25m, Ing = "Potato", Sup = "Dhaka Fresh Produce", Qty = 50m, Remain = 32m, ExpDays = 25 },
                    new { Name = "Onion", Code = "INV-ONI-01", Cat = "Fresh Vegetables", Unit = "kg", Min = 15m, Reorder = 25m, Ing = "Onion", Sup = "Dhaka Fresh Produce", Qty = 45m, Remain = 20m, ExpDays = 20 },
                    new { Name = "Tomato", Code = "INV-TOM-01", Cat = "Fresh Vegetables", Unit = "kg", Min = 8m, Reorder = 12m, Ing = "Tomato", Sup = "Dhaka Fresh Produce", Qty = 20m, Remain = 6m, ExpDays = 4 },
                    new { Name = "Cucumber", Code = "INV-CUC-01", Cat = "Fresh Vegetables", Unit = "kg", Min = 6m, Reorder = 10m, Ing = "Cucumber", Sup = "Dhaka Fresh Produce", Qty = 15m, Remain = 8m, ExpDays = 6 },
                    new { Name = "Carrot", Code = "INV-CAR-01", Cat = "Fresh Vegetables", Unit = "kg", Min = 6m, Reorder = 10m, Ing = "Carrot", Sup = "Dhaka Fresh Produce", Qty = 18m, Remain = 11m, ExpDays = 10 },
                    new { Name = "Soybean Oil", Code = "INV-OIL-01", Cat = "Oils & Spices", Unit = "L", Min = 15m, Reorder = 25m, Ing = "Soybean Oil", Sup = "Shonar Bangla Oil & Spice", Qty = 40m, Remain = 26m, ExpDays = 240 },
                    new { Name = "Mustard Oil", Code = "INV-OIL-02", Cat = "Oils & Spices", Unit = "L", Min = 5m, Reorder = 10m, Ing = "Mustard Oil", Sup = "Shonar Bangla Oil & Spice", Qty = 16m, Remain = 9m, ExpDays = 210 },
                    new { Name = "Turmeric Powder", Code = "INV-SPC-01", Cat = "Oils & Spices", Unit = "kg", Min = 2m, Reorder = 4m, Ing = "Turmeric Powder", Sup = "Shonar Bangla Oil & Spice", Qty = 6m, Remain = 4.5m, ExpDays = 300 }
                };

                var existingInvItems = await context.InventoryItems.ToListAsync();
                var invItemsByName = existingInvItems
                    .GroupBy(i => i.ItemName, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                // InventoryItem.IngredientId has a unique filtered index (1-to-1 optional).
                var claimedIngredientIds = existingInvItems
                    .Where(i => i.IngredientId.HasValue)
                    .Select(i => i.IngredientId!.Value)
                    .ToHashSet();

                int iiInserted = 0, iiSkipped = 0;
                foreach (var seed in invItemSeeds)
                {
                    if (invItemsByName.ContainsKey(seed.Name))
                    {
                        iiSkipped++;
                        continue;
                    }

                    int? linkIngredientId = null;
                    if (ingredientsByName.TryGetValue(seed.Ing, out var ing) &&
                        claimedIngredientIds.Add(ing.IngredientId))
                    {
                        linkIngredientId = ing.IngredientId;
                    }

                    var entity = new InventoryItem
                    {
                        ItemName = seed.Name,
                        ItemCode = seed.Code,
                        InventoryCategoryId = invCatsByName[seed.Cat].InventoryCategoryId,
                        Unit = seed.Unit,
                        MinimumStockLevel = seed.Min,
                        ReorderLevel = seed.Reorder,
                        Description = $"Cafeteria stock item for {seed.Name}",
                        IsActive = true,
                        IngredientId = linkIngredientId
                    };
                    context.InventoryItems.Add(entity);
                    invItemsByName[seed.Name] = entity;
                    iiInserted++;
                }
                await context.SaveChangesAsync();
                counts["InventoryItem"] = (iiInserted, iiSkipped);

                var existingBatches = await context.InventoryBatches.ToListAsync();
                var batchByKey = existingBatches
                    .Where(b => !string.IsNullOrWhiteSpace(b.BatchNumber))
                    .GroupBy(b => $"{b.InventoryItemId}|{b.BatchNumber}", StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                int ibInserted = 0, ibSkipped = 0;
                foreach (var seed in invItemSeeds)
                {
                    var itemId = invItemsByName[seed.Name].InventoryItemId;
                    var batchNo = $"B-{currentMonthStart:yyyyMM}-{seed.Code}";
                    var key = $"{itemId}|{batchNo}";
                    if (batchByKey.ContainsKey(key))
                    {
                        ibSkipped++;
                        continue;
                    }

                    var entity = new InventoryBatch
                    {
                        InventoryItemId = itemId,
                        BatchNumber = batchNo,
                        ReceivedQuantity = seed.Qty,
                        RemainingQuantity = seed.Remain,
                        ReceivedDate = prevMonthEnd.AddDays(-2),
                        ExpiryDate = currentMonthStart.AddDays(seed.ExpDays),
                        SupplierId = suppliersByName[seed.Sup].SupplierId,
                        Notes = "Initial sample stock batch (FEFO tracking)"
                    };
                    context.InventoryBatches.Add(entity);
                    batchByKey[key] = entity;
                    ibInserted++;
                }
                await context.SaveChangesAsync();
                counts["InventoryBatch"] = (ibInserted, ibSkipped);

                var existingTxKeys = (await context.StockTransactions
                    .Select(t => new { t.InventoryItemId, t.InventoryBatchId, t.TransactionType, t.Notes })
                    .ToListAsync())
                    .Select(t => $"{t.InventoryItemId}|{t.InventoryBatchId}|{t.TransactionType}|{t.Notes}")
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                int stInserted = 0, stSkipped = 0;
                foreach (var seed in invItemSeeds)
                {
                    var itemId = invItemsByName[seed.Name].InventoryItemId;
                    var batch = batchByKey[$"{itemId}|B-{currentMonthStart:yyyyMM}-{seed.Code}"];
                    var inNote = $"Opening stock receipt {batch.BatchNumber}";
                    var inKey = $"{itemId}|{batch.InventoryBatchId}|StockIn|{inNote}";
                    if (existingTxKeys.Add(inKey))
                    {
                        context.StockTransactions.Add(new StockTransaction
                        {
                            InventoryItemId = itemId,
                            InventoryBatchId = batch.InventoryBatchId,
                            TransactionType = "StockIn",
                            Quantity = seed.Qty,
                            TransactionDate = prevMonthEnd.AddDays(-2).AddHours(10),
                            Notes = inNote,
                            PerformedByUserId = adminUserId
                        });
                        stInserted++;
                    }
                    else
                    {
                        stSkipped++;
                    }

                    var usedQty = seed.Qty - seed.Remain;
                    if (usedQty > 0)
                    {
                        var outNote = $"Kitchen consumption {batch.BatchNumber}";
                        var outKey = $"{itemId}|{batch.InventoryBatchId}|StockOut|{outNote}";
                        if (existingTxKeys.Add(outKey))
                        {
                            context.StockTransactions.Add(new StockTransaction
                            {
                                InventoryItemId = itemId,
                                InventoryBatchId = batch.InventoryBatchId,
                                TransactionType = "StockOut",
                                Quantity = usedQty,
                                TransactionDate = prevMonthEnd.AddHours(8),
                                Notes = outNote,
                                PerformedByUserId = adminUserId
                            });
                            stInserted++;
                        }
                        else
                        {
                            stSkipped++;
                        }
                    }
                }
                await context.SaveChangesAsync();
                counts["StockTransaction"] = (stInserted, stSkipped);

                // -----------------------------------------------------------------
                // 11. Grocery Purchases & Items (NO PurchasePayment rows - Option A)
                // -----------------------------------------------------------------
                var purchaseSeeds = new[]
                {
                    new
                    {
                        Number = $"PO-{prevMonthStart:yyyyMM}-101",
                        Supplier = "Padma Agro Traders",
                        Date = prevMonthStart.AddDays(3),
                        Notes = "Monthly rice and dal bulk replenishment",
                        Items = new[]
                        {
                            ("Miniket Rice", 100m, "kg", 76m),
                            ("Masoor Dal", 40m, "kg", 132m)
                        }
                    },
                    new
                    {
                        Number = $"PO-{prevMonthStart:yyyyMM}-102",
                        Supplier = "Bengal Poultry Supply",
                        Date = prevMonthStart.AddDays(10),
                        Notes = "Protein delivery for cafeteria lunch menu",
                        Items = new[]
                        {
                            ("Chicken Breast", 30m, "kg", 310m),
                            ("Egg", 300m, "pcs", 12m)
                        }
                    },
                    new
                    {
                        Number = $"PO-{prevMonthStart:yyyyMM}-103",
                        Supplier = "Meghna River Fisheries",
                        Date = prevMonthStart.AddDays(17),
                        Notes = "Fresh river fish supply",
                        Items = new[]
                        {
                            ("Rui Fish", 25m, "kg", 380m)
                        }
                    },
                    new
                    {
                        Number = $"PO-{prevMonthStart:yyyyMM}-104",
                        Supplier = "Shonar Bangla Oil & Spice",
                        Date = prevMonthStart.AddDays(24),
                        Notes = "Cooking oil and turmeric restock",
                        Items = new[]
                        {
                            ("Soybean Oil", 40m, "L", 172m),
                            ("Mustard Oil", 16m, "L", 285m),
                            ("Turmeric Powder", 6m, "kg", 390m)
                        }
                    }
                };

                var existingPurchaseNumbers = (await context.GroceryPurchases
                    .Select(p => p.PurchaseNumber)
                    .ToListAsync())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                int gpInserted = 0, gpSkipped = 0;
                int gpiInserted = 0;
                foreach (var seed in purchaseSeeds)
                {
                    if (existingPurchaseNumbers.Contains(seed.Number))
                    {
                        gpSkipped++;
                        continue;
                    }

                    var total = seed.Items.Sum(i => i.Item2 * i.Item4);
                    var purchase = new GroceryPurchase
                    {
                        PurchaseNumber = seed.Number,
                        SupplierId = suppliersByName[seed.Supplier].SupplierId,
                        PurchaseDate = seed.Date.Date,
                        TotalAmount = total,
                        Notes = seed.Notes,
                        CreatedByUserId = adminUserId
                    };

                    foreach (var (itemName, qty, unit, unitPrice) in seed.Items)
                    {
                        purchase.PurchaseItems.Add(new GroceryPurchaseItem
                        {
                            InventoryItemId = invItemsByName[itemName].InventoryItemId,
                            Quantity = qty,
                            Unit = unit,
                            UnitPrice = unitPrice,
                            TotalPrice = qty * unitPrice,
                            BatchNumber = $"POB-{seed.Number}",
                            ExpiryDate = seed.Date.AddDays(90)
                        });
                        gpiInserted++;
                    }

                    context.GroceryPurchases.Add(purchase);
                    existingPurchaseNumbers.Add(seed.Number);
                    gpInserted++;
                }
                await context.SaveChangesAsync();
                counts["GroceryPurchase"] = (gpInserted, gpSkipped);
                counts["GroceryPurchaseItem"] = (gpiInserted, 0);

                // Intentionally skipped per Option A: PurchasePayment (0 records inserted).

                // -----------------------------------------------------------------
                // 12. Food Waste (satisfies Prepared >= Served + EdibleSurplus + Unsafe)
                // -----------------------------------------------------------------
                var wasteSeeds = new[]
                {
                    new { Date = prevMonthStart.AddDays(2), Food = "Steamed Miniket Rice", Prepared = 12000m, Served = 10900m, Surplus = 700m, Unsafe = 400m, Reason = "Slightly over-estimated attendance" },
                    new { Date = prevMonthStart.AddDays(6), Food = "Chicken Curry", Prepared = 9500m, Served = 8800m, Surplus = 500m, Unsafe = 200m, Reason = "Minor end-of-service leftover" },
                    new { Date = prevMonthStart.AddDays(13), Food = "Rui Fish Curry", Prepared = 8500m, Served = 7950m, Surplus = 400m, Unsafe = 150m, Reason = "Late lunch cancellations" },
                    new { Date = prevMonthStart.AddDays(20), Food = "Vegetable Fried Rice", Prepared = 11000m, Served = 10300m, Surplus = 550m, Unsafe = 150m, Reason = "Balanced demand variation" },
                    new { Date = prevMonthStart.AddDays(27), Food = "Mixed Vegetable Salad", Prepared = 4000m, Served = 3450m, Surplus = 200m, Unsafe = 350m, Reason = "Perishable salad trimming and wilting" }
                };

                var existingWasteKeys = (await context.FoodWastes
                    .Select(w => new { w.WasteDate, w.FoodName })
                    .ToListAsync())
                    .Select(w => $"{w.WasteDate:yyyy-MM-dd}|{w.FoodName}")
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                int fwInserted = 0, fwSkipped = 0;
                foreach (var seed in wasteSeeds)
                {
                    var key = $"{seed.Date:yyyy-MM-dd}|{seed.Food}";
                    if (!existingWasteKeys.Add(key))
                    {
                        fwSkipped++;
                        continue;
                    }

                    context.FoodWastes.Add(new FoodWaste
                    {
                        WasteDate = seed.Date.Date,
                        FoodName = seed.Food,
                        PreparedQuantityGrams = seed.Prepared,
                        ServedQuantityGrams = seed.Served,
                        EdibleSurplusGrams = seed.Surplus,
                        UnsafeWasteGrams = seed.Unsafe,
                        WasteReason = seed.Reason,
                        Notes = "Recorded during post-lunch reconciliation",
                        RecordedByUserId = adminUserId,
                        CreatedAt = seed.Date.Date.AddHours(15)
                    });
                    fwInserted++;
                }
                await context.SaveChangesAsync();
                counts["FoodWaste"] = (fwInserted, fwSkipped);

                // -----------------------------------------------------------------
                // 13. Expense & Budget (uses existing HasData ExpenseCategory 1..10)
                //     Manual operational expenses only (SourceType = "Manual",
                //     GroceryPurchaseId = null, PurchasePaymentId = null).
                // -----------------------------------------------------------------
                var expCategoriesByCode = await context.ExpenseCategories
                    .ToDictionaryAsync(c => c.Code, StringComparer.OrdinalIgnoreCase);

                var budgetSeeds = new[]
                {
                    new { Code = "GROCERY", Period = "Monthly", Start = prevMonthStart, End = prevMonthEnd, Amount = 120000m },
                    new { Code = "GAS", Period = "Monthly", Start = prevMonthStart, End = prevMonthEnd, Amount = 18000m },
                    new { Code = "ELECTRICITY", Period = "Monthly", Start = prevMonthStart, End = prevMonthEnd, Amount = 25000m },
                    new { Code = "CLEANING_HYGIENE", Period = "Monthly", Start = prevMonthStart, End = prevMonthEnd, Amount = 10000m },
                    new { Code = "GROCERY", Period = "Monthly", Start = currentMonthStart, End = currentMonthEnd, Amount = 125000m },
                    new { Code = "GROCERY", Period = "Yearly", Start = yearStart, End = yearEnd, Amount = 1500000m }
                };

                var existingBudgetKeys = (await context.Budgets
                    .Select(b => new { b.ExpenseCategoryId, b.PeriodType, b.StartDate })
                    .ToListAsync())
                    .Select(b => $"{b.ExpenseCategoryId}|{b.PeriodType}|{b.StartDate:yyyy-MM-dd}")
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                int budInserted = 0, budSkipped = 0;
                foreach (var seed in budgetSeeds)
                {
                    if (!expCategoriesByCode.TryGetValue(seed.Code, out var cat))
                    {
                        budSkipped++;
                        continue;
                    }

                    var key = $"{cat.ExpenseCategoryId}|{seed.Period}|{seed.Start:yyyy-MM-dd}";
                    if (!existingBudgetKeys.Add(key))
                    {
                        budSkipped++;
                        continue;
                    }

                    context.Budgets.Add(new Budget
                    {
                        ExpenseCategoryId = cat.ExpenseCategoryId,
                        PeriodType = seed.Period,
                        Amount = seed.Amount,
                        StartDate = seed.Start.Date,
                        EndDate = seed.End.Date,
                        IsActive = true,
                        CreatedByUserId = adminUserId,
                        CreatedAt = anchorNow.ToUniversalTime()
                    });
                    budInserted++;
                }
                await context.SaveChangesAsync();
                counts["Budget"] = (budInserted, budSkipped);

                var expenseSeeds = new[]
                {
                    new { Code = "GAS", Title = "Commercial LPG Cylinder Refill", Date = prevMonthStart.AddDays(5), Amount = 14500m, Desc = "Monthly kitchen cooking gas cylinders", Method = "Cash", Ref = $"CASH-GAS-{prevMonthStart:yyyyMM}-01", PaidDate = prevMonthStart.AddDays(5), PayAmount = 14500m },
                    new { Code = "ELECTRICITY", Title = "Cafeteria Kitchen Electricity Bill", Date = prevMonthStart.AddDays(12), Amount = 21800m, Desc = "Cold storage, refrigeration, and dining hall power", Method = "Bank Transfer", Ref = $"BEFTN-ELEC-{prevMonthStart:yyyyMM}-01", PaidDate = prevMonthStart.AddDays(14), PayAmount = 21800m },
                    new { Code = "WATER", Title = "Purified Drinking Water Supply", Date = prevMonthStart.AddDays(15), Amount = 6200m, Desc = "Monthly 20L dispenser jars for cafeteria", Method = "Cash", Ref = $"CASH-WTR-{prevMonthStart:yyyyMM}-01", PaidDate = prevMonthStart.AddDays(15), PayAmount = 6200m },
                    new { Code = "CLEANING_HYGIENE", Title = "Sanitizers & Dishwashing Supplies", Date = prevMonthStart.AddDays(18), Amount = 7400m, Desc = "Food-grade detergent, sanitizer, and paper towels", Method = "Bank Transfer", Ref = $"BEFTN-CLN-{prevMonthStart:yyyyMM}-01", PaidDate = prevMonthStart.AddDays(19), PayAmount = 7400m },
                    new { Code = "MAINTENANCE", Title = "Commercial Fridge Servicing", Date = prevMonthStart.AddDays(22), Amount = 5500m, Desc = "Preventive compressor maintenance", Method = "Cash", Ref = $"CASH-MNT-{prevMonthStart:yyyyMM}-01", PaidDate = prevMonthStart.AddDays(22), PayAmount = 3000m }
                };

                var existingManualExpenses = await context.Expenses
                    .Where(e => e.SourceType == "Manual")
                    .ToListAsync();
                var expenseByKey = existingManualExpenses
                    .GroupBy(e => $"{e.Title}|{e.ExpenseCategoryId}|{e.ExpenseDate:yyyy-MM-dd}", StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                int expInserted = 0, expSkipped = 0;
                foreach (var seed in expenseSeeds)
                {
                    if (!expCategoriesByCode.TryGetValue(seed.Code, out var cat))
                    {
                        expSkipped++;
                        continue;
                    }

                    var key = $"{seed.Title}|{cat.ExpenseCategoryId}|{seed.Date:yyyy-MM-dd}";
                    if (expenseByKey.ContainsKey(key))
                    {
                        expSkipped++;
                        continue;
                    }

                    var entity = new Expense
                    {
                        Title = seed.Title,
                        ExpenseCategoryId = cat.ExpenseCategoryId,
                        Amount = seed.Amount,
                        ExpenseDate = seed.Date.Date,
                        Description = seed.Desc,
                        SupplierId = null,
                        ReceiptPath = null,
                        CreatedByUserId = adminUserId,
                        SourceType = "Manual",
                        GroceryPurchaseId = null,
                        IsVoided = false,
                        VoidedAt = null,
                        VoidReason = null,
                        CreatedAt = seed.Date.Date.AddHours(11).ToUniversalTime()
                    };
                    context.Expenses.Add(entity);
                    expenseByKey[key] = entity;
                    expInserted++;
                }
                await context.SaveChangesAsync();
                counts["Expense"] = (expInserted, expSkipped);

                var existingExpPayKeys = (await context.ExpensePayments
                    .Select(p => new { p.ExpenseId, p.Reference })
                    .ToListAsync())
                    .Select(p => $"{p.ExpenseId}|{p.Reference}")
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                int epInserted = 0, epSkipped = 0;
                foreach (var seed in expenseSeeds)
                {
                    if (!expCategoriesByCode.TryGetValue(seed.Code, out var cat))
                    {
                        epSkipped++;
                        continue;
                    }

                    var expKey = $"{seed.Title}|{cat.ExpenseCategoryId}|{seed.Date:yyyy-MM-dd}";
                    var exp = expenseByKey[expKey];
                    var payKey = $"{exp.ExpenseId}|{seed.Ref}";
                    if (!existingExpPayKeys.Add(payKey))
                    {
                        epSkipped++;
                        continue;
                    }

                    context.ExpensePayments.Add(new ExpensePayment
                    {
                        ExpenseId = exp.ExpenseId,
                        Amount = seed.PayAmount,
                        PaymentDate = seed.PaidDate.Date,
                        PaymentMethod = seed.Method,
                        Reference = seed.Ref,
                        PurchasePaymentId = null,
                        RecordedByUserId = adminUserId,
                        CreatedAt = seed.PaidDate.Date.AddHours(12).ToUniversalTime()
                    });
                    epInserted++;
                }
                await context.SaveChangesAsync();
                counts["ExpensePayment"] = (epInserted, epSkipped);

                await transaction.CommitAsync();

                foreach (var (table, stat) in counts)
                {
                    logger.LogInformation(
                        "SampleDataSeeder [{Table}]: inserted={Inserted}, skipped={Skipped}",
                        table,
                        stat.Inserted,
                        stat.Skipped);
                }

                logger.LogInformation(
                    "SampleDataSeeder completed successfully. Excluded: PurchasePayment (Option A), Recipio, Food Safety, Identity accounts.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "SampleDataSeeder failed and rolled back all pending sample inserts.");
                throw;
            }
        }
    }
}
