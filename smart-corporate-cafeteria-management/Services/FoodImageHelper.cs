namespace smart_corporate_cafeteria_management.Services
{
    /// <summary>
    /// Centralized image resolver for dishes, food categories, ingredients,
    /// inventory items, and cafeteria module rows. Uses local curated assets
    /// under wwwroot/images/ with targeted external photos only for distinct
    /// specialty dishes (plus guaranteed local fallback URLs).
    /// </summary>
    public static class FoodImageHelper
    {
        public static string GetFoodImage(string? foodName, string? categoryName = null)
        {
            string name = (foodName ?? string.Empty).Trim().ToLowerInvariant();
            string cat = (categoryName ?? string.Empty).Trim().ToLowerInvariant();

            // Specialty rice dishes (distinct real dish photos)
            if (name.Contains("fried rice") || name.Contains("egg rice"))
                return "https://images.unsplash.com/photo-1512058564366-18510be2db19?auto=format&fit=crop&w=480&q=80";

            if (name.Contains("biryani") || name.Contains("biriyani") ||
                name.Contains("polao") || name.Contains("pulao") ||
                name.Contains("tehari") || name.Contains("kacchi"))
                return "https://images.unsplash.com/photo-1589302168068-964664d93dc0?auto=format&fit=crop&w=480&q=80";

            if (name.Contains("khichuri") || name.Contains("khichdi"))
                return "/images/dal-editorial.jpg";

            if (name.Contains("rice") || name.Contains("basmati") || name.Contains("panta") || name.Contains("bhat"))
                return "/images/menu-rice.jpg";

            // Fish / seafood
            if (name.Contains("fish") || name.Contains("salmon") || name.Contains("hilsha") ||
                name.Contains("ilish") || name.Contains("rui") || name.Contains("katla") ||
                name.Contains("tilapia") || name.Contains("pangas") || name.Contains("prawn") ||
                name.Contains("shrimp") || name.Contains("mach"))
                return "https://images.unsplash.com/photo-1567121938596-6d9d015d348b?auto=format&fit=crop&w=480&q=80";

            // Poultry / meat
            if (name.Contains("chicken") || name.Contains("beef") || name.Contains("mutton") ||
                name.Contains("lamb") || name.Contains("duck") || name.Contains("roast") ||
                name.Contains("grill") || name.Contains("kebab") || name.Contains("skewer") ||
                name.Contains("meat") || name.Contains("egg") || name.Contains("curry"))
                return "/images/menu-protein.jpg";

            // Dal / lentils / soup
            if (name.Contains("dal") || name.Contains("lentil") || name.Contains("daal") ||
                name.Contains("masoor") || name.Contains("mug") || name.Contains("moong") ||
                name.Contains("soup") || name.Contains("haleem"))
                return "/images/menu-dal.jpg";

            // Salad / fresh sides
            if (name.Contains("salad") || name.Contains("cucumber") || name.Contains("raita") ||
                name.Contains("slaw") || name.Contains("kachumber") || name.Contains("shosha"))
                return "/images/menu-salad.jpg";

            // Vegetables
            if (name.Contains("veg") || name.Contains("bhaji") || name.Contains("bhorta") ||
                name.Contains("bortha") || name.Contains("cauliflower") || name.Contains("broccoli") ||
                name.Contains("carrot") || name.Contains("bean") || name.Contains("cabbage") ||
                name.Contains("spinach") || name.Contains("shak") || name.Contains("potato") ||
                name.Contains("alu") || name.Contains("eggplant") || name.Contains("begun") ||
                name.Contains("okra") || name.Contains("pumpkin") || name.Contains("gourd"))
                return "/images/menu-vegetables.jpg";

            // Fallback based on category
            return GetCategoryImage(cat);
        }

        public static string GetCategoryImage(string? categoryName)
        {
            string cat = (categoryName ?? string.Empty).Trim().ToLowerInvariant();

            if (cat.Contains("fried rice") || cat.Contains("biryani") || cat.Contains("polao"))
                return "https://images.unsplash.com/photo-1512058564366-18510be2db19?auto=format&fit=crop&w=480&q=80";

            if (cat.Contains("rice") || cat.Contains("grain") || cat.Contains("khichuri"))
                return "/images/menu-rice.jpg";

            if (cat.Contains("meat") || cat.Contains("fish") || cat.Contains("protein") ||
                cat.Contains("chicken") || cat.Contains("beef") || cat.Contains("egg"))
                return "/images/menu-protein.jpg";

            if (cat.Contains("veg") || cat.Contains("side") || cat.Contains("bhaji"))
                return "/images/menu-vegetables.jpg";

            if (cat.Contains("dal") || cat.Contains("lentil") || cat.Contains("soup"))
                return "/images/menu-dal.jpg";

            if (cat.Contains("salad") || cat.Contains("fresh") || cat.Contains("fruit"))
                return "/images/menu-salad.jpg";

            if (cat.Contains("spice") || cat.Contains("herb") || cat.Contains("condiment"))
                return "/images/feature-herbs.jpg";

            return "/images/feature-bowls.jpg";
        }

        public static string GetCategoryFallback(string? categoryName)
        {
            string cat = (categoryName ?? string.Empty).Trim().ToLowerInvariant();

            if (cat.Contains("rice") || cat.Contains("grain") || cat.Contains("biryani") || cat.Contains("polao"))
                return "/images/menu-rice.jpg";

            if (cat.Contains("meat") || cat.Contains("fish") || cat.Contains("protein") || cat.Contains("chicken"))
                return "/images/menu-protein.jpg";

            if (cat.Contains("veg"))
                return "/images/menu-vegetables.jpg";

            if (cat.Contains("dal") || cat.Contains("lentil"))
                return "/images/menu-dal.jpg";

            if (cat.Contains("salad") || cat.Contains("fresh"))
                return "/images/menu-salad.jpg";

            return "/images/feature-bowls.jpg";
        }

        public static string GetIngredientImage(string? ingredientName, string? categoryName = null)
        {
            string name = (ingredientName ?? string.Empty).Trim().ToLowerInvariant();
            string cat = (categoryName ?? string.Empty).Trim().ToLowerInvariant();

            if (name.Contains("rice") || name.Contains("basmati") || name.Contains("flour") ||
                name.Contains("atta") || name.Contains("maida") || name.Contains("lentil") ||
                name.Contains("dal") || name.Contains("pulse") || name.Contains("oat") ||
                name.Contains("grain") || name.Contains("sugar") || name.Contains("salt") ||
                cat.Contains("grain") || cat.Contains("dry"))
                return "/images/feature-grains.jpg";

            if (name.Contains("herb") || name.Contains("coriander") || name.Contains("cilantro") ||
                name.Contains("mint") || name.Contains("parsley") || name.Contains("basil") ||
                name.Contains("asparagus") || name.Contains("zucchini") || name.Contains("oil") ||
                name.Contains("spice") || name.Contains("masala") || name.Contains("turmeric") ||
                name.Contains("cumin") || name.Contains("ginger") || name.Contains("garlic") ||
                cat.Contains("spice") || cat.Contains("herb") || cat.Contains("oil"))
                return "/images/feature-herbs.jpg";

            if (name.Contains("chicken") || name.Contains("beef") || name.Contains("mutton") ||
                name.Contains("fish") || name.Contains("meat") || name.Contains("egg") ||
                cat.Contains("meat") || cat.Contains("fish") || cat.Contains("protein"))
                return "/images/menu-protein.jpg";

            if (name.Contains("cucumber") || name.Contains("lettuce") || name.Contains("lime") ||
                name.Contains("lemon") || name.Contains("salad"))
                return "/images/menu-salad.jpg";

            if (name.Contains("tomato") || name.Contains("carrot") || name.Contains("onion") ||
                name.Contains("pepper") || name.Contains("potato") || name.Contains("cabbage") ||
                name.Contains("cauliflower") || name.Contains("bean") || name.Contains("veg") ||
                cat.Contains("produce") || cat.Contains("veg"))
                return "/images/feature-produce.jpg";

            return "/images/feature-produce.jpg";
        }
    }
}
