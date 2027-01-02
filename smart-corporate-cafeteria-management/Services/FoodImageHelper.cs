namespace smart_corporate_cafeteria_management.Services
{
    /// <summary>
    /// Centralized image resolver for food categories, food items, ingredients,
    /// recipes, and inventory rows.
    ///
    /// Priority:
    /// 1. Record's own Admin-uploaded ImagePath under /uploads/food/ (or safe local /images/).
    /// 2. Unambiguous verified local dish photo (strictly never assigning chicken to fish, beef, egg, or salad).
    /// 3. Item-specific neutral offline SVG placeholder under /images/placeholders/.
    /// 4. Entity-level neutral offline SVG placeholder.
    ///
    /// All four legacy signatures are preserved for full backward compatibility.
    /// </summary>
    public static class FoodImageHelper
    {
        private const string FoodDefault = "/images/placeholders/food-default.svg";
        private const string CategoryDefault = "/images/placeholders/category-default.svg";
        private const string IngredientDefault = "/images/placeholders/ingredient-default.svg";
        private const string RecipeDefault = "/images/placeholders/recipe-default.svg";

        private const string FishDefault = "/images/placeholders/fish-default.svg";
        private const string BeefDefault = "/images/placeholders/beef-default.svg";
        private const string EggDefault = "/images/placeholders/egg-default.svg";
        private const string SaladDefault = "/images/placeholders/salad-default.svg";
        private const string OilDefault = "/images/placeholders/oil-default.svg";
        private const string SpiceDefault = "/images/placeholders/spice-default.svg";

        // ============================================================
        // NEW DB-FIRST RESOLVERS (UPLOADED IMAGE ALWAYS WINS)
        // ============================================================

        public static string ResolveFoodImage(
            string? uploadedImagePath,
            string? foodName,
            string? categoryName = null)
        {
            if (IsSafeLocalImagePath(uploadedImagePath))
                return uploadedImagePath!.Trim();

            return GetFoodImage(foodName, categoryName);
        }

        public static string ResolveCategoryImage(
            string? uploadedImagePath,
            string? categoryName)
        {
            if (IsSafeLocalImagePath(uploadedImagePath))
                return uploadedImagePath!.Trim();

            return GetCategoryImage(categoryName);
        }

        public static string ResolveIngredientImage(
            string? uploadedImagePath,
            string? ingredientName,
            string? categoryName = null)
        {
            if (IsSafeLocalImagePath(uploadedImagePath))
                return uploadedImagePath!.Trim();

            return GetIngredientImage(ingredientName, categoryName);
        }

        public static string ResolveRecipeImage(
            string? uploadedImagePath,
            string? recipeName)
        {
            if (IsSafeLocalImagePath(uploadedImagePath))
                return uploadedImagePath!.Trim();

            string matched = GetFoodImage(recipeName, null);
            return matched == FoodDefault ? RecipeDefault : matched;
        }

        public static string GetSafeFallback(string? nameOrCategory, string entityType = "food")
        {
            string kind = (entityType ?? "food").Trim().ToLowerInvariant();
            string text = (nameOrCategory ?? string.Empty).Trim().ToLowerInvariant();

            if (ContainsAny(text, "fish", "salmon", "hilsha", "ilish", "rui", "katla", "tilapia", "pangas", "prawn", "shrimp", "mach", "seafood"))
                return FishDefault;

            if (ContainsAny(text, "egg", "dim", "omelette", "omelet"))
                return EggDefault;

            if (ContainsAny(text, "beef", "mutton", "lamb", "goat", "khashi", "gorur"))
                return BeefDefault;

            if (ContainsAny(text, "salad", "slaw", "raita", "kachumber"))
                return SaladDefault;

            if (ContainsAny(text, "oil", "soybean", "mustard oil", "ghee"))
                return OilDefault;

            if (ContainsAny(text, "spice", "masala", "turmeric", "cumin", "chili", "chilli", "coriander", "garlic", "ginger"))
                return SpiceDefault;

            return kind switch
            {
                "category" => CategoryDefault,
                "ingredient" => IngredientDefault,
                "recipe" => RecipeDefault,
                _ => FoodDefault
            };
        }

        // ============================================================
        // BACKWARD-COMPATIBLE EXISTING SIGNATURES (NO BREAKING CHANGES)
        // ============================================================

        public static string GetFoodImage(string? foodName, string? categoryName = null)
        {
            string name = (foodName ?? string.Empty).Trim().ToLowerInvariant();
            string cat = (categoryName ?? string.Empty).Trim().ToLowerInvariant();

            // 1. Fish / seafood — checked FIRST, strictly neutral fish SVG (never chicken)
            if (ContainsAny(name, "fish", "salmon", "hilsha", "ilish", "rui", "katla", "tilapia", "pangas", "prawn", "shrimp", "mach", "seafood"))
                return FishDefault;

            // 2. Egg — strictly neutral egg SVG (never chicken)
            if (ContainsAny(name, "egg", "dim", "omelette", "omelet"))
                return EggDefault;

            // 3. Beef / mutton / lamb — strictly neutral beef SVG (never chicken)
            if (ContainsAny(name, "beef", "mutton", "lamb", "goat", "khashi", "gorur"))
                return BeefDefault;

            // 4. Salads — only cucumber salad uses the cucumber-tomato salad photo; others get neutral salad SVG
            if (ContainsAny(name, "cucumber salad", "shosha salad", "garden salad"))
                return "/images/menu-salad.jpg";

            if (ContainsAny(name, "salad", "slaw", "raita", "kachumber", "coleslaw"))
                return SaladDefault;

            // 5. Rice dishes — fried rice / biryani get neutral food placeholder until Admin uploads a photo
            if (ContainsAny(name, "fried rice", "egg rice", "biryani", "biriyani", "polao", "pulao", "tehari", "kacchi"))
                return FoodDefault;

            if (ContainsAny(name, "khichuri", "khichdi"))
                return "/images/dal-editorial.jpg";

            if (ContainsAny(name, "plain rice", "steamed rice", "white rice", "basmati rice", "bhat") || name == "rice")
                return "/images/menu-rice.jpg";

            // 6. Chicken — local roasted chicken photo strictly for chicken items only
            if (ContainsAny(name, "chicken", "murgi", "poultry"))
                return "/images/menu-protein.jpg";

            // 7. Dal / lentils
            if (ContainsAny(name, "dal", "daal", "lentil", "masoor", "moong", "mug dal"))
                return "/images/menu-dal.jpg";

            // 8. Mixed vegetables — avoid assigning generic mixed photo to single unrelated veg if named otherwise
            if (ContainsAny(name, "mixed veg", "mixed vegetable", "seasonal veg", "vegetable"))
                return "/images/menu-vegetables.jpg";

            if (ContainsAny(name, "bhaji", "bhorta", "bortha", "cauliflower", "broccoli", "carrot", "cabbage", "spinach", "shak", "potato", "alu", "eggplant", "begun", "okra", "pumpkin", "gourd"))
                return IngredientDefault;

            // 9. Safe category fallback (strictly neutral for ambiguous categories like "Meat and Fish")
            return GetCategoryImage(cat);
        }

        public static string GetCategoryImage(string? categoryName)
        {
            string cat = (categoryName ?? string.Empty).Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(cat))
                return CategoryDefault;

            // Ambiguous combined categories must use neutral category placeholder, never chicken!
            if (cat.Contains("meat") && cat.Contains("fish"))
                return CategoryDefault;

            if (ContainsAny(cat, "fish", "seafood"))
                return FishDefault;

            if (ContainsAny(cat, "beef", "mutton", "lamb"))
                return BeefDefault;

            if (ContainsAny(cat, "egg"))
                return EggDefault;

            if (ContainsAny(cat, "chicken", "poultry"))
                return "/images/menu-protein.jpg";

            if (ContainsAny(cat, "fried rice", "biryani", "polao", "pulao"))
                return CategoryDefault;

            if (cat == "rice" || ContainsAny(cat, "plain rice", "steamed rice"))
                return "/images/menu-rice.jpg";

            if (ContainsAny(cat, "dal", "lentil"))
                return "/images/menu-dal.jpg";

            if (ContainsAny(cat, "salad"))
                return SaladDefault;

            if (ContainsAny(cat, "vegetable", "veg", "bhaji"))
                return "/images/menu-vegetables.jpg";

            if (ContainsAny(cat, "oil"))
                return OilDefault;

            if (ContainsAny(cat, "spice", "herb", "condiment"))
                return SpiceDefault;

            return CategoryDefault;
        }

        public static string GetCategoryFallback(string? categoryName)
        {
            // Never return chicken for ambiguous or fish/egg/beef/salad categories.
            return GetCategoryImage(categoryName);
        }

        public static string GetIngredientImage(string? ingredientName, string? categoryName = null)
        {
            string name = (ingredientName ?? string.Empty).Trim().ToLowerInvariant();
            string cat = (categoryName ?? string.Empty).Trim().ToLowerInvariant();

            if (ContainsAny(name, "oil", "soybean oil", "mustard oil", "olive oil", "cooking oil", "ghee") ||
                cat.Contains("oil"))
                return OilDefault;

            if (ContainsAny(name, "fish", "hilsha", "ilish", "rui", "katla", "tilapia", "prawn", "shrimp", "salmon"))
                return FishDefault;

            if (ContainsAny(name, "egg", "dim"))
                return EggDefault;

            if (ContainsAny(name, "beef", "mutton", "lamb", "goat"))
                return BeefDefault;

            if (ContainsAny(name, "chicken", "murgi", "poultry"))
                return "/images/menu-protein.jpg";

            if (ContainsAny(name, "spice", "masala", "turmeric", "holud", "cumin", "jira", "coriander powder",
                    "chili", "chilli", "morich", "pepper", "cinnamon", "cardamom", "clove", "bay leaf", "salt"))
                return SpiceDefault;

            if (ContainsAny(name, "rice", "basmati", "polao", "lentil", "dal", "daal", "masoor", "moong",
                    "flour", "atta", "maida", "sugar", "grain", "pulse", "oat"))
                return "/images/feature-grains.jpg";

            if (ContainsAny(name, "herb", "coriander", "cilantro", "mint", "parsley", "basil", "asparagus", "zucchini"))
                return "/images/feature-herbs.jpg";

            // Single everyday produce items use neutral ingredient SVG until an exact photo is uploaded
            if (ContainsAny(name, "onion", "garlic", "ginger", "potato", "alu", "tomato", "carrot",
                    "cucumber", "lettuce", "cabbage", "cauliflower", "spinach", "lime", "lemon"))
                return IngredientDefault;

            return IngredientDefault;
        }

        private static bool IsSafeLocalImagePath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            string trimmed = path.Trim();
            if (trimmed.Contains("..") || trimmed.Contains('\\'))
                return false;

            return trimmed.StartsWith("/uploads/food/", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("/images/", StringComparison.OrdinalIgnoreCase);
        }

        private static bool ContainsAny(string text, params string[] terms)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            foreach (var term in terms)
            {
                if (text.Contains(term, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }
    }
}
