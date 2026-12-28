
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;

namespace smart_corporate_cafeteria_management.Services
{
    public class UsdaNutritionService : IUsdaNutritionService
    {
        private readonly string _jsonFilePath;
        private readonly CafeteriaDbContext _context;

        public UsdaNutritionService(
            IConfiguration configuration,
            CafeteriaDbContext context)
        {
            _jsonFilePath = configuration["USDA:JsonFilePath"]
                ?? throw new InvalidOperationException(
                    "USDA JSON file path is not configured.");

            _context = context;
        }

        // ==========================================
        // DATASET AVAILABILITY
        // ==========================================

        public Task<bool> IsDatasetAvailableAsync()
        {
            return Task.FromResult(File.Exists(_jsonFilePath));
        }

        // ==========================================
        // USDA FOOD RECORD COUNT
        // ==========================================

        public async Task<int> GetFoodRecordCountAsync()
        {
            if (!File.Exists(_jsonFilePath))
            {
                throw new FileNotFoundException(
                    "USDA SR Legacy JSON dataset was not found.",
                    _jsonFilePath);
            }

            await using FileStream stream = File.OpenRead(_jsonFilePath);

            using JsonDocument document =
                await JsonDocument.ParseAsync(stream);

            if (!document.RootElement.TryGetProperty(
                    "SRLegacyFoods",
                    out JsonElement foods) ||
                foods.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidDataException(
                    "Invalid USDA SR Legacy JSON structure.");
            }

            return foods.GetArrayLength();
        }

        // ==========================================
        // USDA NUTRITION IMPORT
        // ==========================================

        public async Task<UsdaImportResult> ImportNutritionAsync()
        {
            if (!File.Exists(_jsonFilePath))
            {
                throw new FileNotFoundException(
                    "USDA SR Legacy JSON dataset was not found.",
                    _jsonFilePath);
            }

            var result = new UsdaImportResult();

            // Load active ingredients from database.
            var ingredients = await _context.Ingredients
                .Where(i => i.IsActive)
                .OrderBy(i => i.IngredientName)
                .ToListAsync();

            result.TotalIngredients = ingredients.Count;

            // Load configured USDA mappings.
            var mappings = GetNutritionMappings();

            var requiredFdcIds = mappings
                .Where(m =>
                    m.FdcId.HasValue &&
                    string.IsNullOrWhiteSpace(m.ReviewReason))
                .Select(m => m.FdcId!.Value)
                .Distinct()
                .ToHashSet();

            // Read USDA JSON dataset.
            await using FileStream stream = File.OpenRead(_jsonFilePath);

            using JsonDocument document =
                await JsonDocument.ParseAsync(stream);

            if (!document.RootElement.TryGetProperty(
                    "SRLegacyFoods",
                    out JsonElement foods) ||
                foods.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidDataException(
                    "Invalid USDA SR Legacy JSON structure.");
            }

            // Keep only required USDA records.
            var foodRecords = new Dictionary<int, JsonElement>();

            foreach (JsonElement food in foods.EnumerateArray())
            {
                if (!food.TryGetProperty(
                        "fdcId",
                        out JsonElement fdcElement))
                {
                    continue;
                }

                if (!fdcElement.TryGetInt32(out int fdcId))
                {
                    continue;
                }

                if (requiredFdcIds.Contains(fdcId))
                {
                    foodRecords[fdcId] = food;
                }
            }

            var profilesToInsert =
                new List<IngredientNutrition>();

            // Process each active ingredient.
            foreach (var ingredient in ingredients)
            {
                var ingredientMappings = mappings
                    .Where(m =>
                        m.IngredientId == ingredient.IngredientId)
                    .ToList();

                if (ingredientMappings.Count == 0)
                {
                    result.NotMatchedCount++;

                    result.Items.Add(new UsdaImportItemResult
                    {
                        IngredientId = ingredient.IngredientId,
                        IngredientName = ingredient.IngredientName,
                        Status = "Not Matched",
                        Message =
                            "No verified USDA mapping is configured."
                    });

                    continue;
                }

                int importedProfiles = 0;
                int existingProfiles = 0;
                int reviewProfiles = 0;

                int? firstFdcId = null;
                string? firstDescription = null;

                var messages = new List<string>();

                foreach (var mapping in ingredientMappings)
                {
                    // ==================================
                    // MANUAL REVIEW REQUIRED
                    // ==================================

                    if (!mapping.FdcId.HasValue ||
                        !string.IsNullOrWhiteSpace(
                            mapping.ReviewReason))
                    {
                        reviewProfiles++;

                        messages.Add(
                            $"{mapping.ProfileName}: " +
                            (mapping.ReviewReason ??
                             "A verified USDA mapping is required."));

                        continue;
                    }

                    // ==================================
                    // USDA RECORD CHECK
                    // ==================================

                    if (!foodRecords.TryGetValue(
                            mapping.FdcId.Value,
                            out JsonElement food))
                    {
                        reviewProfiles++;

                        messages.Add(
                            $"{mapping.ProfileName}: " +
                            "USDA record not found.");

                        continue;
                    }

                    string description =
                        GetStringProperty(food, "description") ?? "";

                    // ==================================
                    // NUTRIENT VALIDATION
                    // ==================================

                    if (!TryReadNutrition(
                            food,
                            out Dictionary<int, decimal> nutrients,
                            out string missingNutrients))
                    {
                        reviewProfiles++;

                        messages.Add(
                            $"{mapping.ProfileName}: " +
                            "Missing USDA nutrients: " +
                            missingNutrients);

                        continue;
                    }

                    firstFdcId ??= mapping.FdcId;
                    firstDescription ??= description;

                    // ==================================
                    // DUPLICATE PROFILE PREVENTION
                    // ==================================

                    bool alreadyExists =
                        await _context.IngredientNutritions.AnyAsync(n =>
                            n.IngredientId == ingredient.IngredientId &&
                            n.ProfileName == mapping.ProfileName);

                    if (alreadyExists)
                    {
                        existingProfiles++;
                        continue;
                    }

                    // ==================================
                    // CREATE NUTRITION PROFILE
                    // ==================================

                    var nutrition = new IngredientNutrition
                    {
                        IngredientId = ingredient.IngredientId,

                        ProfileName = mapping.ProfileName,

                        Calories = nutrients[1008],
                        Protein = nutrients[1003],
                        Carbohydrates = nutrients[1005],
                        Fat = nutrients[1004],
                        Fiber = nutrients[1079],
                        Sugar = nutrients[2000],
                        Sodium = nutrients[1093],

                        NutritionUnit = "100g",
                        NutritionBasis = "100g",

                        FdcId = mapping.FdcId,

                        UsdaDataType =
                            GetStringProperty(food, "dataType")
                            ?? "SR Legacy",

                        UsdaFoodDescription = description,

                        DataSource = "USDA FoodData Central",

                        DensityGPerMl = mapping.DensityGPerMl,

                        ConversionSource =
                            mapping.DensityGPerMl.HasValue
                                ? "USDA SR Legacy Food Portions"
                                : null,

                        ConversionIsApproximate =
                            mapping.DensityGPerMl.HasValue,

                        UpdatedAt = DateTime.Now
                    };

                    profilesToInsert.Add(nutrition);

                    importedProfiles++;
                }

                // ======================================
                // INGREDIENT IMPORT RESULT
                // ======================================

                if (reviewProfiles > 0)
                {
                    result.NeedsReviewCount++;

                    result.Items.Add(new UsdaImportItemResult
                    {
                        IngredientId = ingredient.IngredientId,
                        IngredientName = ingredient.IngredientName,
                        FdcId = firstFdcId,
                        UsdaFoodDescription = firstDescription,
                        Status = "Needs Review",

                        Message =
                            $"Imported profiles: {importedProfiles}. " +
                            $"Already existing: {existingProfiles}. " +
                            string.Join(" | ", messages)
                    });
                }
                else if (importedProfiles > 0)
                {
                    result.ImportedCount++;

                    result.Items.Add(new UsdaImportItemResult
                    {
                        IngredientId = ingredient.IngredientId,
                        IngredientName = ingredient.IngredientName,
                        FdcId = firstFdcId,
                        UsdaFoodDescription = firstDescription,
                        Status = "Imported",

                        Message =
                            $"{importedProfiles} nutrition profile(s) imported."
                    });
                }
                else
                {
                    result.AlreadyExistsCount++;

                    result.Items.Add(new UsdaImportItemResult
                    {
                        IngredientId = ingredient.IngredientId,
                        IngredientName = ingredient.IngredientName,
                        FdcId = firstFdcId,
                        UsdaFoodDescription = firstDescription,
                        Status = "Already Exists",

                        Message =
                            $"{existingProfiles} nutrition profile(s) " +
                            "already exist."
                    });
                }
            }

            // ==========================================
            // SAVE NEW NUTRITION PROFILES
            // ==========================================

            if (profilesToInsert.Count > 0)
            {
                await _context.IngredientNutritions.AddRangeAsync(
                    profilesToInsert);

                await _context.SaveChangesAsync();
            }

            return result;
        }

        // ==========================================
        // USDA NUTRIENT READING
        // ==========================================

        private static bool TryReadNutrition(
            JsonElement food,
            out Dictionary<int, decimal> nutrients,
            out string missingNutrients)
        {
            nutrients = new Dictionary<int, decimal>();

            var requiredNutrientIds = new[]
            {
                1008, // Energy kcal
                1003, // Protein
                1005, // Carbohydrates
                1004, // Fat
                1079, // Fiber
                2000, // Total Sugars
                1093  // Sodium
            };

            if (!food.TryGetProperty(
                    "foodNutrients",
                    out JsonElement foodNutrients) ||
                foodNutrients.ValueKind != JsonValueKind.Array)
            {
                missingNutrients = "foodNutrients array";
                return false;
            }

            foreach (JsonElement item in
                     foodNutrients.EnumerateArray())
            {
                if (!item.TryGetProperty(
                        "nutrient",
                        out JsonElement nutrient))
                {
                    continue;
                }

                if (!nutrient.TryGetProperty(
                        "id",
                        out JsonElement idElement))
                {
                    continue;
                }

                if (!idElement.TryGetInt32(
                        out int nutrientId))
                {
                    continue;
                }

                if (!requiredNutrientIds.Contains(nutrientId))
                {
                    continue;
                }

                if (!item.TryGetProperty(
                        "amount",
                        out JsonElement amountElement))
                {
                    continue;
                }

                if (amountElement.ValueKind != JsonValueKind.Number)
                {
                    continue;
                }

                nutrients[nutrientId] =
                    amountElement.GetDecimal();
            }

            // Avoid capturing the out parameter in LINQ.
            var nutrientIds = nutrients.Keys.ToList();

            var missing = requiredNutrientIds
                .Where(id => !nutrientIds.Contains(id))
                .Select(id => id.ToString())
                .ToList();

            missingNutrients = string.Join(", ", missing);

            return missing.Count == 0;
        }

        // ==========================================
        // JSON STRING PROPERTY
        // ==========================================

        private static string? GetStringProperty(
            JsonElement element,
            string propertyName)
        {
            if (element.TryGetProperty(
                    propertyName,
                    out JsonElement property) &&
                property.ValueKind == JsonValueKind.String)
            {
                return property.GetString();
            }

            return null;
        }

        // ==========================================
        // USDA NUTRITION MAPPINGS
        // ==========================================

        private static List<NutritionMapping>
            GetNutritionMappings()
        {
            return new List<NutritionMapping>
            {
                // Fresh Chicken
                new(2, 171052, "Skinless - meat only"),
                new(2, 171447, "Skin-on - meat and skin"),

                // Bone-in Mixed Chicken
                new(13, 171052, "Skinless - edible meat only"),
                new(13, 171447, "Skin-on - edible meat and skin"),

                // Boneless Chicken
                new(14, 171077, "Boneless breast - skinless"),

                // Chicken Breast
                new(15, 171077, "Skinless"),
                new(15, 171474, "Skin-on"),

                // Chicken Thigh / Leg
                new(16, 172385, "Thigh - meat and skin"),
                new(16, 172373, "Drumstick - meat and skin"),
                new(16, null, "Skinless thigh / leg",
                    "A verified matching skinless record is still needed."),

                // Garlic
                new(5, 169230, "Fresh raw garlic"),

                // Ginger
                new(6, 169231, "Fresh raw ginger root"),

                // Green Chili
                new(9, 170497, "Fresh green chili - raw"),
                new(9, null, "Dried green chili",
                    "A verified matching dried green chili record is still needed."),

                // Mustard Oil
                new(12, 172337, "Pure mustard oil",
                    "Sugar nutrient is not available in the selected USDA record."),

                // Onion
                new(3, 170000, "Raw onion"),

                // Potato
                new(4, 170026, "Raw potato - flesh and skin"),

                // Rice
                new(1, null, "Miniket Siddho rice",
                    "The available generic parboiled rice record is not an exact verified Miniket match."),

                // Salt
                new(8, 173468, "Table salt"),

                // Soya Sauce
                new(11, 174277, "Soy sauce - soy and wheat (shoyu)"),

                // Soybean Oil
                new(7, 171411, "Pure soybean oil",
                    densityGPerMl: 0.9214m),

                // Turmeric Powder
                new(10, 172231, "Ground turmeric powder")
            };
        }

        // ==========================================
        // NUTRITION MAPPING MODEL
        // ==========================================

        private sealed class NutritionMapping
        {
            public int IngredientId { get; }
            public int? FdcId { get; }
            public string ProfileName { get; }
            public string? ReviewReason { get; }
            public decimal? DensityGPerMl { get; }

            public NutritionMapping(
                int ingredientId,
                int? fdcId,
                string profileName,
                string? reviewReason = null,
                decimal? densityGPerMl = null)
            {
                IngredientId = ingredientId;
                FdcId = fdcId;
                ProfileName = profileName;
                ReviewReason = reviewReason;
                DensityGPerMl = densityGPerMl;
            }
        }
    }
}
