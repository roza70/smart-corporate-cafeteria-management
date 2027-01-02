using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.Data
{
    public class CafeteriaDbContext : IdentityDbContext<ApplicationUser>
    {
        public CafeteriaDbContext(
            DbContextOptions<CafeteriaDbContext> options)
            : base(options)
        {
        }

        // Employee and Department
        public DbSet<Department> Departments { get; set; }
        public DbSet<Employee> Employees { get; set; }

        // Food and Menu
        public DbSet<FoodCategory> FoodCategories { get; set; }
        public DbSet<FoodItem> FoodItems { get; set; }
        public DbSet<DailyMenu> DailyMenus { get; set; }
        public DbSet<DailyMenuItem> DailyMenuItems { get; set; }

        // Kitchen, Recipe, Ingredient and Supplier
        public DbSet<Recipe> Recipes { get; set; }
        public DbSet<Ingredient> Ingredients { get; set; }
        public DbSet<RecipeIngredient> RecipeIngredients { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<IngredientNutrition> IngredientNutritions { get; set; }

        // Quick Ingredient Planner
        public DbSet<IngredientPlan> IngredientPlans { get; set; }
        public DbSet<IngredientPlanItem> IngredientPlanItems { get; set; }

        // Cafeteria Staff and Roles
        public DbSet<CafeteriaStaff> CafeteriaStaff { get; set; }
        public DbSet<StaffRole> StaffRoles { get; set; }
        public DbSet<StaffRoleAssignment> StaffRoleAssignments { get; set; }

        // Meal Collection and Daily Token
        public DbSet<MealCollection> MealCollections { get; set; }
        public DbSet<MealToken> MealTokens { get; set; }

        // Daily Meal Demand and Kitchen Task
        public DbSet<DailyMealDemand> DailyMealDemands { get; set; }
        public DbSet<KitchenTask> KitchenTasks { get; set; }

        // Inventory Management
        public DbSet<InventoryCategory> InventoryCategories { get; set; }
        public DbSet<InventoryItem> InventoryItems { get; set; }
        public DbSet<InventoryBatch> InventoryBatches { get; set; }
        public DbSet<StockTransaction> StockTransactions { get; set; }

        // Grocery Purchase Management
        public DbSet<GroceryPurchase> GroceryPurchases { get; set; }
        public DbSet<GroceryPurchaseItem> GroceryPurchaseItems { get; set; }

        // Purchase Payment Management
        public DbSet<PurchasePayment> PurchasePayments { get; set; }

        // Expense and Budget Management
        public DbSet<ExpenseCategory> ExpenseCategories { get; set; }
        public DbSet<Budget> Budgets { get; set; }
        public DbSet<Expense> Expenses { get; set; }
        public DbSet<ExpensePayment> ExpensePayments { get; set; }

        // Food Waste
        public DbSet<FoodWaste> FoodWastes { get; set; }

        // Employee Feedback
        public DbSet<EmployeeFeedback> EmployeeFeedbacks { get; set; }

        // Recipio conversation history
        public DbSet<RecipioConversation> RecipioConversations { get; set; }
        public DbSet<RecipioMessage> RecipioMessages { get; set; }

        // Food Safety & Hygiene
        public DbSet<HygieneChecklist> HygieneChecklists { get; set; }
        public DbSet<HygieneExecution> HygieneExecutions { get; set; }
        public DbSet<TemperatureReading> TemperatureReadings { get; set; }
        public DbSet<FoodInspection> FoodInspections { get; set; }
        public DbSet<SafetyIssue> SafetyIssues { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // ASP.NET Core Identity
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<RecipioConversation>(entity =>
            {
                entity.ToTable("RecipioConversations");
                entity.HasKey(e => e.RecipioConversationId);
                entity.Property(e => e.UserId).HasMaxLength(450).IsRequired();
                entity.Property(e => e.Title).HasMaxLength(120).IsRequired();
                entity.Property(e => e.CreatedAtUtc).IsRequired();
                entity.Property(e => e.UpdatedAtUtc).IsRequired();
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => new { e.UserId, e.UpdatedAtUtc })
                    .HasDatabaseName("IX_RecipioConversations_User_UpdatedAt");
            });

            modelBuilder.Entity<RecipioMessage>(entity =>
            {
                entity.ToTable("RecipioMessages");
                entity.HasKey(e => e.RecipioMessageId);
                entity.Property(e => e.Role).HasMaxLength(20).IsRequired();
                entity.Property(e => e.Content).IsRequired();
                entity.Property(e => e.SourcesJson);
                entity.Property(e => e.CreatedAtUtc).IsRequired();
                entity.HasOne(e => e.Conversation)
                    .WithMany(e => e.Messages)
                    .HasForeignKey(e => e.RecipioConversationId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => new { e.RecipioConversationId, e.CreatedAtUtc })
                    .HasDatabaseName("IX_RecipioMessages_Conversation_CreatedAt");
            });

            // ApplicationUser - Employee relationship
            modelBuilder.Entity<ApplicationUser>()
                .HasOne<Employee>()
                .WithOne()
                .HasForeignKey<ApplicationUser>(u => u.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_ApplicationUser_Employee");

            // ApplicationUser - CafeteriaStaff relationship
            modelBuilder.Entity<ApplicationUser>()
                .HasOne<CafeteriaStaff>()
                .WithOne()
                .HasForeignKey<ApplicationUser>(u => u.StaffID)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_ApplicationUser_CafeteriaStaff");

            // Department
            modelBuilder.Entity<Department>(entity =>
            {
                entity.ToTable("Department");
                entity.HasKey(e => e.DepartmentId);

                entity.Property(e => e.DepartmentId)
                    .HasColumnName("DepartmentID");

                entity.Property(e => e.DepartmentName)
                    .HasMaxLength(100)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.Description)
                    .HasMaxLength(255)
                    .IsUnicode(false);
            });

            // Employee
            modelBuilder.Entity<Employee>(entity =>
            {
                entity.ToTable("Employee");
                entity.HasKey(e => e.EmployeeId);

                entity.Property(e => e.EmployeeId)
                    .HasColumnName("EmployeeID");

                entity.Property(e => e.EmployeeName)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.Email)
                    .HasMaxLength(150)
                    .IsUnicode(false);

                entity.Property(e => e.Phone)
                    .HasMaxLength(20)
                    .IsUnicode(false);

                entity.HasOne(e => e.Department)
                    .WithMany(e => e.Employees)
                    .HasForeignKey(e => e.DepartmentId)
                    .HasConstraintName("FK_Employee_Department");
            });

            // FoodCategory
            modelBuilder.Entity<FoodCategory>(entity =>
            {
                entity.ToTable("FoodCategory");
                entity.HasKey(e => e.CategoryID);

                entity.Property(e => e.CategoryName)
                    .HasMaxLength(100)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.Description)
                    .HasMaxLength(255)
                    .IsUnicode(false);

                entity.Property(e => e.ImagePath)
                    .HasMaxLength(300);
            });

            // FoodItem
            modelBuilder.Entity<FoodItem>(entity =>
            {
                entity.ToTable("FoodItem");
                entity.HasKey(e => e.FoodItemId);

                entity.Property(e => e.FoodItemId)
                    .HasColumnName("FoodItemID");

                entity.Property(e => e.FoodName)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.CategoryID)
                    .IsRequired();

                entity.Property(e => e.Description)
                    .HasMaxLength(255)
                    .IsUnicode(false);

                entity.Property(e => e.ImagePath)
                    .HasMaxLength(300);

                entity.Property(e => e.IsActive)
                    .HasDefaultValue(true)
                    .IsRequired();

                entity.HasOne(e => e.FoodCategory)
                    .WithMany(e => e.FoodItems)
                    .HasForeignKey(e => e.CategoryID);
            });

            // DailyMenu
            modelBuilder.Entity<DailyMenu>(entity =>
            {
                entity.ToTable("DailyMenu");
                entity.HasKey(e => e.MenuID);

                entity.Property(e => e.MenuDate)
                    .HasColumnType("date")
                    .IsRequired();

                entity.Property(e => e.Description)
                    .HasMaxLength(255)
                    .IsUnicode(false);
            });

            // DailyMenuItem
            modelBuilder.Entity<DailyMenuItem>(entity =>
            {
                entity.ToTable("DailyMenuItem");
                entity.HasKey(e => e.MenuItemID);

                entity.HasOne(e => e.DailyMenu)
                    .WithMany(e => e.DailyMenuItems)
                    .HasForeignKey(e => e.MenuID);

                entity.HasOne(e => e.FoodItem)
                    .WithMany()
                    .HasForeignKey(e => e.FoodItemID);

                entity.HasIndex(e => new { e.MenuID, e.FoodItemID })
                    .IsUnique()
                    .HasDatabaseName("UQ_DailyMenuItem_Menu_Food");
            });

            // MealCollection
            modelBuilder.Entity<MealCollection>(entity =>
            {
                entity.ToTable("MealCollections");
                entity.HasKey(mc => mc.CollectionID);

                entity.HasOne(mc => mc.Employee)
                    .WithMany()
                    .HasForeignKey(mc => mc.EmployeeID);
            });

            // ======================================
            // EMPLOYEE FEEDBACK
            // ======================================

            modelBuilder.Entity<EmployeeFeedback>(entity =>
            {
                entity.ToTable("EmployeeFeedbacks");

                entity.HasKey(e => e.FeedbackId);

                entity.Property(e => e.Rating)
                    .IsRequired();

                entity.Property(e => e.Comments)
                    .HasMaxLength(1000);

                entity.Property(e => e.SubmittedAt)
                    .IsRequired();

                entity.HasOne(e => e.MealCollection)
                    .WithOne()
                    .HasForeignKey<EmployeeFeedback>(e => e.CollectionID)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_EmployeeFeedback_MealCollection");

                entity.HasIndex(e => e.CollectionID)
                    .IsUnique()
                    .HasFilter("[CollectionID] IS NOT NULL")
                    .HasDatabaseName("UQ_EmployeeFeedback_CollectionID");

                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_EmployeeFeedback_ApplicationUser");
            });

            // MealToken
            modelBuilder.Entity<MealToken>(entity =>
            {
                entity.ToTable("MealToken");
                entity.HasKey(e => e.TokenID);

                entity.Property(e => e.TokenNumber)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.TokenDate)
                    .HasColumnType("date")
                    .IsRequired();

                entity.Property(e => e.Status)
                    .HasMaxLength(20)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.GeneratedAt)
                    .IsRequired();

                entity.HasOne(e => e.Employee)
                    .WithMany()
                    .HasForeignKey(e => e.EmployeeID)
                    .HasConstraintName("FK_MealToken_Employee");

                entity.HasIndex(e => e.TokenNumber)
                    .IsUnique();

                entity.HasIndex(e => new { e.EmployeeID, e.TokenDate })
                    .IsUnique();
            });

            // CafeteriaStaff
            modelBuilder.Entity<CafeteriaStaff>(entity =>
            {
                entity.ToTable("CafeteriaStaff");
                entity.HasKey(e => e.StaffID);

                entity.Property(e => e.StaffName)
                    .HasMaxLength(100)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.NIDNumber)
                    .HasMaxLength(20)
                    .IsUnicode(false)
                    .IsRequired();

                entity.HasIndex(e => e.NIDNumber)
                    .IsUnique();

                entity.Property(e => e.Gender)
                    .HasMaxLength(10)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.DateOfBirth)
                    .HasColumnType("date");

                entity.Property(e => e.PhoneNumber)
                    .HasMaxLength(20)
                    .IsUnicode(false);

                entity.Property(e => e.Address)
                    .HasMaxLength(255)
                    .IsUnicode(false);

                entity.Property(e => e.JoiningDate)
                    .HasColumnType("date");

                entity.Property(e => e.Salary)
                    .HasPrecision(10, 2);

                entity.Property(e => e.Status)
                    .HasDefaultValue(true);
            });

            // StaffRole
            modelBuilder.Entity<StaffRole>(entity =>
            {
                entity.ToTable("StaffRole");
                entity.HasKey(e => e.RoleID);

                entity.Property(e => e.RoleName)
                    .HasMaxLength(50)
                    .IsUnicode(false)
                    .IsRequired();

                entity.HasIndex(e => e.RoleName)
                    .IsUnique();

                entity.Property(e => e.Description)
                    .HasMaxLength(255)
                    .IsUnicode(false);
            });

            // StaffRoleAssignment
            modelBuilder.Entity<StaffRoleAssignment>(entity =>
            {
                entity.ToTable("StaffRoleAssignment");
                entity.HasKey(e => e.AssignmentID);

                entity.HasOne(e => e.CafeteriaStaff)
                    .WithMany(e => e.StaffRoleAssignments)
                    .HasForeignKey(e => e.StaffID)
                    .HasConstraintName("FK_StaffRoleAssignment_CafeteriaStaff");

                entity.HasOne(e => e.StaffRole)
                    .WithMany(e => e.StaffRoleAssignments)
                    .HasForeignKey(e => e.RoleID)
                    .HasConstraintName("FK_StaffRoleAssignment_StaffRole");

                entity.HasIndex(e => new { e.StaffID, e.RoleID })
                    .IsUnique();
            });

            // Recipe
            modelBuilder.Entity<Recipe>(entity =>
            {
                entity.ToTable("Recipe");
                entity.HasKey(e => e.RecipeId);

                entity.Property(e => e.RecipeId)
                    .HasColumnName("RecipeID");

                entity.Property(e => e.RecipeName)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.Description)
                    .HasMaxLength(255)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.ServingSize)
                    .IsRequired();

                entity.Property(e => e.PreparationTimeMinutes)
                    .HasDefaultValue(0)
                    .IsRequired();

                entity.Property(e => e.CookingTimeMinutes)
                    .HasDefaultValue(0)
                    .IsRequired();

                entity.Property(e => e.PreparationInstructions)
                    .HasColumnType("varchar(max)")
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.ImagePath)
                    .HasMaxLength(300);

                entity.HasMany(e => e.RecipeIngredients)
                    .WithOne(e => e.Recipe)
                    .HasForeignKey(e => e.RecipeId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("FK_RecipeIngredient_Recipe");
            });

            // Ingredient
            modelBuilder.Entity<Ingredient>(entity =>
            {
                entity.ToTable("Ingredient");
                entity.HasKey(e => e.IngredientId);

                entity.Property(e => e.IngredientId)
                    .HasColumnName("IngredientID");

                entity.Property(e => e.IngredientName)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.Unit)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.IsActive)
                    .HasDefaultValue(true)
                    .IsRequired();

                entity.Property(e => e.ImagePath)
                    .HasMaxLength(300);

                entity.HasIndex(e => e.IngredientName)
                    .IsUnique()
                    .HasDatabaseName("UQ_Ingredient_IngredientName");

                entity.HasMany(e => e.RecipeIngredients)
                    .WithOne(e => e.Ingredient)
                    .HasForeignKey(e => e.IngredientId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_RecipeIngredient_Ingredient");

                // One Ingredient can have multiple Nutrition Profiles
                entity.HasMany(e => e.IngredientNutritions)
                    .WithOne(e => e.Ingredient)
                    .HasForeignKey(e => e.IngredientId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("FK_IngredientNutrition_Ingredient");
            });

            // RecipeIngredient
            modelBuilder.Entity<RecipeIngredient>(entity =>
            {
                entity.ToTable("RecipeIngredient");
                entity.HasKey(e => e.RecipeIngredientId);

                entity.Property(e => e.RecipeIngredientId)
                    .HasColumnName("RecipeIngredientID");

                entity.Property(e => e.Quantity)
                    .HasPrecision(18, 3)
                    .IsRequired();

                entity.Property(e => e.Unit)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .IsRequired();

                // A Recipe can use different Nutrition Profiles of the same Ingredient.
                entity.HasOne(e => e.IngredientNutrition)
                    .WithMany()
                    .HasForeignKey(e => e.IngredientNutritionId)
                    .OnDelete(DeleteBehavior.SetNull)
                    .HasConstraintName("FK_RecipeIngredient_IngredientNutrition");

                // Only selected Nutrition Profiles must be unique within a Recipe.
                // Legacy RecipeIngredient rows with NULL profile IDs remain valid.
                entity.HasIndex(e => new
                {
                    e.RecipeId,
                    e.IngredientNutritionId
                })
                .IsUnique()
                .HasFilter("[IngredientNutritionId] IS NOT NULL")
                .HasDatabaseName("UQ_RecipeIngredient_Recipe_NutritionProfile");
            });

            // Quick Ingredient Planner - IngredientPlan
            modelBuilder.Entity<IngredientPlan>(entity =>
            {
                entity.ToTable("IngredientPlan");
                entity.HasKey(e => e.IngredientPlanId);

                entity.Property(e => e.PlanName)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.Notes)
                    .HasMaxLength(500)
                    .IsUnicode(false);

                entity.Property(e => e.CreatedAt)
                    .IsRequired();

                entity.Property(e => e.CreatedByUserId)
                    .IsRequired();

                entity.HasOne(e => e.CreatedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.CreatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_IngredientPlan_ApplicationUser");

                entity.HasMany(e => e.Items)
                    .WithOne(e => e.IngredientPlan)
                    .HasForeignKey(e => e.IngredientPlanId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("FK_IngredientPlanItem_IngredientPlan");
            });

            // Quick Ingredient Planner - IngredientPlanItem
            modelBuilder.Entity<IngredientPlanItem>(entity =>
            {
                entity.ToTable("IngredientPlanItem");
                entity.HasKey(e => e.IngredientPlanItemId);

                entity.Property(e => e.IngredientNameSnapshot)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.Quantity)
                    .HasPrecision(18, 3)
                    .IsRequired();

                entity.Property(e => e.UnitSnapshot)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .IsRequired();

                entity.HasOne(e => e.Ingredient)
                    .WithMany()
                    .HasForeignKey(e => e.IngredientId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_IngredientPlanItem_Ingredient");
            });

            // Supplier
            modelBuilder.Entity<Supplier>(entity =>
            {
                entity.ToTable("Supplier");
                entity.HasKey(e => e.SupplierId);

                entity.Property(e => e.SupplierId)
                    .HasColumnName("SupplierID");

                entity.Property(e => e.SupplierName)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.ContactPerson)
                    .HasMaxLength(100)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.Phone)
                    .HasMaxLength(20)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.Email)
                    .HasMaxLength(150)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.Address)
                    .HasMaxLength(255)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.IsActive)
                    .HasDefaultValue(true)
                    .IsRequired();
            });

            // Kitchen Task
            modelBuilder.Entity<KitchenTask>(entity =>
            {
                entity.ToTable("KitchenTask");
                entity.HasKey(e => e.TaskID);

                entity.Property(e => e.TaskTitle)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(e => e.Description)
                    .HasMaxLength(500);

                entity.Property(e => e.TaskDate)
                    .HasColumnType("date")
                    .IsRequired();

                entity.Property(e => e.Status)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(e => e.Priority)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(e => e.CreatedAt)
                    .IsRequired();

                entity.HasOne(e => e.AssignedToStaff)
                    .WithMany()
                    .HasForeignKey(e => e.AssignedToStaffID)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_KitchenTask_CafeteriaStaff");

                entity.HasOne(e => e.CreatedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.CreatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_KitchenTask_ApplicationUser");
            });

            // Daily Meal Demand
            modelBuilder.Entity<DailyMealDemand>(entity =>
            {
                entity.ToTable("DailyMealDemand");
                entity.HasKey(e => e.DemandID);

                entity.Property(e => e.DemandDate)
                    .HasColumnType("date")
                    .IsRequired();

                entity.Property(e => e.ExpectedMeals)
                    .IsRequired();

                entity.Property(e => e.CreatedAt)
                    .IsRequired();

                entity.HasIndex(e => e.DemandDate)
                    .IsUnique()
                    .HasDatabaseName("UQ_DailyMealDemand_DemandDate");
            });

            // ======================================
            // INVENTORY MANAGEMENT
            // ======================================

            // Inventory Category
            modelBuilder.Entity<InventoryCategory>(entity =>
            {
                entity.ToTable("InventoryCategory");
                entity.HasKey(e => e.InventoryCategoryId);

                entity.Property(e => e.CategoryName)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(e => e.Description)
                    .HasMaxLength(300);

                entity.Property(e => e.IsActive)
                    .HasDefaultValue(true)
                    .IsRequired();
            });

            // Inventory Item
            modelBuilder.Entity<InventoryItem>(entity =>
            {
                entity.ToTable("InventoryItem");
                entity.HasKey(e => e.InventoryItemId);

                entity.Property(e => e.ItemName)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(e => e.ItemCode)
                    .HasMaxLength(100);

                entity.Property(e => e.Unit)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(e => e.MinimumStockLevel)
                    .HasPrecision(18, 2)
                    .HasDefaultValue(0);

                entity.Property(e => e.ReorderLevel)
                    .HasPrecision(18, 2)
                    .HasDefaultValue(0);

                entity.Property(e => e.Description)
                    .HasMaxLength(500);

                entity.Property(e => e.IsActive)
                    .HasDefaultValue(true)
                    .IsRequired();

                entity.HasOne(e => e.InventoryCategory)
                    .WithMany(e => e.InventoryItems)
                    .HasForeignKey(e => e.InventoryCategoryId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_InventoryItem_InventoryCategory");

                entity.HasOne(e => e.Ingredient)
                    .WithOne()
                    .HasForeignKey<InventoryItem>(e => e.IngredientId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_InventoryItem_Ingredient");
            });

            // Inventory Batch
            modelBuilder.Entity<InventoryBatch>(entity =>
            {
                entity.ToTable("InventoryBatch");
                entity.HasKey(e => e.InventoryBatchId);

                entity.Property(e => e.BatchNumber)
                    .HasMaxLength(100);

                entity.Property(e => e.ReceivedQuantity)
                    .HasPrecision(18, 2)
                    .IsRequired();

                entity.Property(e => e.RemainingQuantity)
                    .HasPrecision(18, 2)
                    .IsRequired();

                entity.Property(e => e.ReceivedDate)
                    .HasColumnType("date")
                    .IsRequired();

                entity.Property(e => e.ExpiryDate)
                    .HasColumnType("date");

                entity.Property(e => e.Notes)
                    .HasMaxLength(500);

                entity.HasOne(e => e.InventoryItem)
                    .WithMany(e => e.InventoryBatches)
                    .HasForeignKey(e => e.InventoryItemId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_InventoryBatch_InventoryItem");

                entity.HasOne(e => e.Supplier)
                    .WithMany()
                    .HasForeignKey(e => e.SupplierId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_InventoryBatch_Supplier");
            });

            // Stock Transaction
            modelBuilder.Entity<StockTransaction>(entity =>
            {
                entity.ToTable("StockTransaction");
                entity.HasKey(e => e.StockTransactionId);

                entity.Property(e => e.TransactionType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(e => e.Quantity)
                    .HasPrecision(18, 2)
                    .IsRequired();

                entity.Property(e => e.TransactionDate)
                    .IsRequired();

                entity.Property(e => e.Notes)
                    .HasMaxLength(500);

                entity.HasOne(e => e.InventoryItem)
                    .WithMany(e => e.StockTransactions)
                    .HasForeignKey(e => e.InventoryItemId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_StockTransaction_InventoryItem");

                entity.HasOne(e => e.InventoryBatch)
                    .WithMany()
                    .HasForeignKey(e => e.InventoryBatchId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_StockTransaction_InventoryBatch");

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(e => e.PerformedByUserId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_StockTransaction_ApplicationUser");
            });

            // ======================================
            // GROCERY PURCHASE MANAGEMENT
            // ======================================

            // Grocery Purchase
            modelBuilder.Entity<GroceryPurchase>(entity =>
            {
                entity.ToTable("GroceryPurchase");

                entity.HasKey(e => e.PurchaseId);

                entity.Property(e => e.PurchaseNumber)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.HasIndex(e => e.PurchaseNumber)
                    .IsUnique()
                    .HasDatabaseName("UQ_GroceryPurchase_PurchaseNumber");

                entity.Property(e => e.PurchaseDate)
                    .HasColumnType("date")
                    .IsRequired();

                entity.Property(e => e.TotalAmount)
                    .HasPrecision(18, 2)
                    .IsRequired();

                entity.Property(e => e.Notes)
                    .HasMaxLength(500);

                entity.Property(e => e.CreatedByUserId)
                    .IsRequired();

                entity.HasOne(e => e.Supplier)
                    .WithMany()
                    .HasForeignKey(e => e.SupplierId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_GroceryPurchase_Supplier");

                entity.HasOne(e => e.CreatedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.CreatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_GroceryPurchase_ApplicationUser");

                entity.HasMany(e => e.PurchaseItems)
                    .WithOne(e => e.GroceryPurchase)
                    .HasForeignKey(e => e.PurchaseId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("FK_GroceryPurchaseItem_GroceryPurchase");
            });

            // Grocery Purchase Item
            modelBuilder.Entity<GroceryPurchaseItem>(entity =>
            {
                entity.ToTable("GroceryPurchaseItem");

                entity.HasKey(e => e.PurchaseItemId);

                entity.Property(e => e.Quantity)
                    .HasPrecision(18, 2)
                    .IsRequired();

                entity.Property(e => e.Unit)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(e => e.UnitPrice)
                    .HasPrecision(18, 2)
                    .IsRequired();

                entity.Property(e => e.TotalPrice)
                    .HasPrecision(18, 2)
                    .IsRequired();

                entity.Property(e => e.BatchNumber)
                    .HasMaxLength(100);

                entity.Property(e => e.ExpiryDate)
                    .HasColumnType("date");

                entity.HasOne(e => e.InventoryItem)
                    .WithMany()
                    .HasForeignKey(e => e.InventoryItemId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_GroceryPurchaseItem_InventoryItem");
            });

            // ======================================
            // PURCHASE PAYMENT MANAGEMENT
            // ======================================

            modelBuilder.Entity<PurchasePayment>(entity =>
            {
                entity.ToTable("PurchasePayment");

                entity.HasKey(e => e.PurchasePaymentId);

                entity.Property(e => e.Amount)
                    .HasColumnType("decimal(18,2)")
                    .IsRequired();

                entity.Property(e => e.MerchantTransactionId)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.HasIndex(e => e.MerchantTransactionId)
                    .IsUnique()
                    .HasDatabaseName("UQ_PurchasePayment_MerchantTransactionId");

                entity.Property(e => e.GatewayTransactionId)
                    .HasMaxLength(100);

                entity.Property(e => e.Status)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(e => e.PaymentMethod)
                    .HasMaxLength(50);

                entity.Property(e => e.InitiatedByUserId)
                    .IsRequired();

                entity.HasOne(e => e.GroceryPurchase)
                    .WithMany()
                    .HasForeignKey(e => e.PurchaseId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_PurchasePayment_GroceryPurchase");

                entity.HasOne(e => e.InitiatedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.InitiatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_PurchasePayment_ApplicationUser");
            });

            // Ingredient Nutrition - Multiple Profiles per Ingredient
            modelBuilder.Entity<IngredientNutrition>(entity =>
            {
                entity.ToTable("IngredientNutrition");

                entity.HasKey(e => e.IngredientNutritionId);

                entity.Property(e => e.ProfileName)
                    .HasMaxLength(100)
                    .HasDefaultValue("Default")
                    .IsRequired();

                entity.Property(e => e.Calories).HasPrecision(18, 2);
                entity.Property(e => e.Protein).HasPrecision(18, 2);
                entity.Property(e => e.Carbohydrates).HasPrecision(18, 2);
                entity.Property(e => e.Fat).HasPrecision(18, 2);
                entity.Property(e => e.Fiber).HasPrecision(18, 2);
                entity.Property(e => e.Sugar).HasPrecision(18, 2);
                entity.Property(e => e.Sodium).HasPrecision(18, 2);

                entity.Property(e => e.NutritionUnit)
                    .HasMaxLength(10)
                    .IsRequired();

                // USDA FoodData Central Reference
                entity.Property(e => e.FdcId);

                entity.Property(e => e.UsdaDataType)
                    .HasMaxLength(30);

                entity.Property(e => e.UsdaFoodDescription)
                    .HasMaxLength(200);

                entity.Property(e => e.DataSource)
                    .HasMaxLength(100);

                // Nutrition Conversion Reference
                entity.Property(e => e.NutritionBasis)
                    .HasMaxLength(10)
                    .IsRequired();

                entity.Property(e => e.DensityGPerMl)
                    .HasPrecision(18, 4);

                entity.Property(e => e.ConversionSource)
                    .HasMaxLength(150);

                entity.Property(e => e.ConversionIsApproximate)
                    .HasDefaultValue(false)
                    .IsRequired();

                entity.Property(e => e.UpdatedAt)
                    .IsRequired();

                // Profile names must be unique for each Ingredient.
                entity.HasIndex(e => new
                {
                    e.IngredientId,
                    e.ProfileName
                })
                .IsUnique()
                .HasDatabaseName("UQ_IngredientNutrition_Ingredient_Profile");
            });

            // Expense Category
            modelBuilder.Entity<ExpenseCategory>(entity =>
            {
                entity.ToTable("ExpenseCategory");
                entity.HasKey(e => e.ExpenseCategoryId);

                entity.Property(e => e.Name)
                    .HasMaxLength(100)
                    .IsRequired();
                entity.Property(e => e.Code)
                    .HasMaxLength(50)
                    .IsRequired();
                entity.Property(e => e.Description)
                    .HasMaxLength(500);
                entity.Property(e => e.CreatedAt)
                    .IsRequired();

                entity.HasIndex(e => e.Code)
                    .IsUnique()
                    .HasDatabaseName("UQ_ExpenseCategory_Code");

                var seedCreatedAt = new DateTime(
                    2026, 12, 28, 0, 0, 0, DateTimeKind.Utc);

                entity.HasData(
                    new ExpenseCategory
                    {
                        ExpenseCategoryId = 1,
                        Name = "Grocery & Food Ingredients",
                        Code = "GROCERY",
                        IsActive = true,
                        IsSystem = true,
                        CreatedAt = seedCreatedAt
                    },
                    new ExpenseCategory
                    {
                        ExpenseCategoryId = 2,
                        Name = "Gas & Fuel",
                        Code = "GAS",
                        IsActive = true,
                        IsSystem = true,
                        CreatedAt = seedCreatedAt
                    },
                    new ExpenseCategory
                    {
                        ExpenseCategoryId = 3,
                        Name = "Electricity",
                        Code = "ELECTRICITY",
                        IsActive = true,
                        IsSystem = true,
                        CreatedAt = seedCreatedAt
                    },
                    new ExpenseCategory
                    {
                        ExpenseCategoryId = 4,
                        Name = "Water",
                        Code = "WATER",
                        IsActive = true,
                        IsSystem = true,
                        CreatedAt = seedCreatedAt
                    },
                    new ExpenseCategory
                    {
                        ExpenseCategoryId = 5,
                        Name = "Maintenance & Repair",
                        Code = "MAINTENANCE",
                        IsActive = true,
                        IsSystem = true,
                        CreatedAt = seedCreatedAt
                    },
                    new ExpenseCategory
                    {
                        ExpenseCategoryId = 6,
                        Name = "Transportation & Delivery",
                        Code = "TRANSPORT",
                        IsActive = true,
                        IsSystem = true,
                        CreatedAt = seedCreatedAt
                    },
                    new ExpenseCategory
                    {
                        ExpenseCategoryId = 7,
                        Name = "Other Expenses",
                        Code = "OTHER",
                        IsActive = true,
                        IsSystem = true,
                        CreatedAt = seedCreatedAt
                    },
                    new ExpenseCategory
                    {
                        ExpenseCategoryId = 8,
                        Name = "Cleaning & Hygiene",
                        Code = "CLEANING_HYGIENE",
                        IsActive = true,
                        IsSystem = true,
                        CreatedAt = seedCreatedAt
                    },
                    new ExpenseCategory
                    {
                        ExpenseCategoryId = 9,
                        Name = "Kitchen Consumables",
                        Code = "KITCHEN_CONSUMABLES",
                        IsActive = true,
                        IsSystem = true,
                        CreatedAt = seedCreatedAt
                    },
                    new ExpenseCategory
                    {
                        ExpenseCategoryId = 10,
                        Name = "Kitchen Equipment & Utensils",
                        Code = "KITCHEN_EQUIPMENT",
                        IsActive = true,
                        IsSystem = true,
                        CreatedAt = seedCreatedAt
                    });
            });

            // Budget
            modelBuilder.Entity<Budget>(entity =>
            {
                entity.ToTable("Budget", table =>
                {
                    table.HasCheckConstraint(
                        "CK_Budget_Amount_Positive",
                        "[Amount] > 0");
                    table.HasCheckConstraint(
                        "CK_Budget_DateRange",
                        "[EndDate] >= [StartDate]");
                    table.HasCheckConstraint(
                        "CK_Budget_PeriodType",
                        "[PeriodType] IN ('Monthly', 'Yearly')");
                });

                entity.HasKey(e => e.BudgetId);

                entity.Property(e => e.PeriodType)
                    .HasMaxLength(10)
                    .IsRequired();

                entity.Property(e => e.Amount)
                    .HasPrecision(18, 2)
                    .IsRequired();

                entity.Property(e => e.StartDate)
                    .HasColumnType("date")
                    .IsRequired();

                entity.Property(e => e.EndDate)
                    .HasColumnType("date")
                    .IsRequired();

                entity.Property(e => e.CreatedByUserId)
                    .HasMaxLength(450)
                    .IsRequired();

                entity.Property(e => e.CreatedAt)
                    .IsRequired();

                entity.HasOne(e => e.ExpenseCategory)
                    .WithMany(e => e.Budgets)
                    .HasForeignKey(e => e.ExpenseCategoryId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_Budget_ExpenseCategory");

                entity.HasOne(e => e.CreatedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.CreatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_Budget_ApplicationUser");

                entity.HasIndex(e => new
                {
                    e.ExpenseCategoryId,
                    e.PeriodType,
                    e.StartDate
                })
                    .IsUnique()
                    .HasDatabaseName("UQ_Budget_Category_Period_StartDate");

                entity.HasIndex(e => new
                {
                    e.ExpenseCategoryId,
                    e.IsActive,
                    e.StartDate,
                    e.EndDate
                })
                    .HasDatabaseName("IX_Budget_Category_Active_Dates");
            });

            // Expense
            modelBuilder.Entity<Expense>(entity =>
            {
                entity.ToTable("Expense", table =>
                {
                    table.HasCheckConstraint(
                        "CK_Expense_Amount_Positive",
                        "[Amount] > 0");

                    table.HasCheckConstraint(
                        "CK_Expense_SourceType",
                        "[SourceType] IN ('Manual', 'GroceryPurchase')");

                    table.HasCheckConstraint(
                        "CK_Expense_SourcePurchaseMatch",
                        "([SourceType] = 'Manual' AND [GroceryPurchaseId] IS NULL) OR " +
                        "([SourceType] = 'GroceryPurchase' AND [GroceryPurchaseId] IS NOT NULL)");

                    table.HasCheckConstraint(
                        "CK_Expense_VoidFields",
                        "([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidReason] IS NULL) OR " +
                        "([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL " +
                        "AND LEN(LTRIM(RTRIM([VoidReason]))) > 0)");
                });

                entity.HasKey(e => e.ExpenseId);

                entity.Property(e => e.Title)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(e => e.Amount)
                    .HasPrecision(18, 2)
                    .IsRequired();

                entity.Property(e => e.ExpenseDate)
                    .HasColumnType("date")
                    .IsRequired();

                entity.Property(e => e.Description)
                    .HasMaxLength(1000);

                entity.Property(e => e.ReceiptPath)
                    .HasMaxLength(500);

                entity.Property(e => e.CreatedByUserId)
                    .HasMaxLength(450)
                    .IsRequired();

                entity.Property(e => e.SourceType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(e => e.VoidedAt)
                    .HasColumnType("datetime2");

                entity.Property(e => e.VoidReason)
                    .HasMaxLength(500);

                entity.Property(e => e.CreatedAt)
                    .IsRequired();

                entity.HasOne(e => e.ExpenseCategory)
                    .WithMany(e => e.Expenses)
                    .HasForeignKey(e => e.ExpenseCategoryId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_Expense_ExpenseCategory");

                entity.HasOne(e => e.Supplier)
                    .WithMany()
                    .HasForeignKey(e => e.SupplierId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_Expense_Supplier");

                entity.HasOne(e => e.CreatedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.CreatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_Expense_ApplicationUser");

                entity.HasOne(e => e.GroceryPurchase)
                    .WithOne()
                    .HasForeignKey<Expense>(e => e.GroceryPurchaseId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_Expense_GroceryPurchase");

                entity.HasIndex(e => e.GroceryPurchaseId)
                    .IsUnique()
                    .HasFilter("[GroceryPurchaseId] IS NOT NULL")
                    .HasDatabaseName("UQ_Expense_GroceryPurchase");

                entity.HasIndex(e => new
                {
                    e.ExpenseCategoryId,
                    e.ExpenseDate,
                    e.IsVoided
                })
                    .HasDatabaseName("IX_Expense_Category_Date_Voided");

                entity.HasIndex(e => e.SupplierId)
                    .HasDatabaseName("IX_Expense_SupplierId");

                entity.HasIndex(e => e.CreatedByUserId)
                    .HasDatabaseName("IX_Expense_CreatedByUserId");
            });

            // Expense Payment
            modelBuilder.Entity<ExpensePayment>(entity =>
            {
                entity.ToTable("ExpensePayment", table =>
                {
                    table.HasCheckConstraint(
                        "CK_ExpensePayment_Amount_Positive",
                        "[Amount] > 0");
                });

                entity.HasKey(e => e.ExpensePaymentId);

                entity.Property(e => e.Amount)
                    .HasPrecision(18, 2)
                    .IsRequired();

                entity.Property(e => e.PaymentDate)
                    .HasColumnType("date")
                    .IsRequired();

                entity.Property(e => e.PaymentMethod)
                    .HasMaxLength(50);

                entity.Property(e => e.Reference)
                    .HasMaxLength(100);

                entity.Property(e => e.RecordedByUserId)
                    .HasMaxLength(450)
                    .IsRequired();

                entity.Property(e => e.CreatedAt)
                    .IsRequired();

                entity.HasOne(e => e.Expense)
                    .WithMany(e => e.Payments)
                    .HasForeignKey(e => e.ExpenseId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_ExpensePayment_Expense");

                entity.HasOne(e => e.PurchasePayment)
                    .WithOne()
                    .HasForeignKey<ExpensePayment>(e => e.PurchasePaymentId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_ExpensePayment_PurchasePayment");

                entity.HasOne(e => e.RecordedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.RecordedByUserId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FK_ExpensePayment_ApplicationUser");

                entity.HasIndex(e => e.PurchasePaymentId)
                    .IsUnique()
                    .HasFilter("[PurchasePaymentId] IS NOT NULL")
                    .HasDatabaseName("UQ_ExpensePayment_PurchasePayment");

                entity.HasIndex(e => new { e.ExpenseId, e.PaymentDate })
                    .HasDatabaseName("IX_ExpensePayment_Expense_Date");

                entity.HasIndex(e => e.RecordedByUserId)
                    .HasDatabaseName("IX_ExpensePayment_RecordedByUserId");
            });

            // ======================================
            // FOOD SAFETY & HYGIENE
            // ======================================

            modelBuilder.Entity<HygieneChecklist>(entity =>
            {
                entity.ToTable("HygieneChecklists");
                entity.HasKey(c => c.ChecklistId);
                entity.HasOne(c => c.AssignedStaff)
                    .WithMany()
                    .HasForeignKey(c => c.AssignedStaffId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<HygieneExecution>(entity =>
            {
                entity.ToTable("HygieneExecutions");
                entity.HasKey(e => e.ExecutionId);
                entity.Property(e => e.ExecutionDate).HasColumnType("date");
                entity.HasOne(e => e.Checklist)
                    .WithMany(c => c.Executions)
                    .HasForeignKey(e => e.ChecklistId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.RecordedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.RecordedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                // Only one result per checklist per day.
                entity.HasIndex(e => new { e.ChecklistId, e.ExecutionDate }).IsUnique();
            });
        }
    }
}