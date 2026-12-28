import json
import ijson

JSON_PATH = r"E:\FoodData_Central_sr_legacy_food_json_2018-04\FoodData_Central_sr_legacy_food_json_2018-04.json"

FDC_IDS = {
    171052, 171447, 171077, 171474,
    172385, 172373, 169230, 169231,
    170497, 172337, 170000, 170026,
    173468, 174277, 171411, 172231
}

REQUIRED_NUTRIENTS = {
    1008: "Energy (kcal)",
    1003: "Protein",
    1005: "Carbohydrates",
    1004: "Fat",
    1079: "Fiber",
    2000: "Total Sugars",
    1093: "Sodium"
}

found = set()

print("Starting USDA verification...\n")

with open(JSON_PATH, "rb") as file:
    for food in ijson.items(file, "SRLegacyFoods.item"):

        fdc_id = food.get("fdcId")

        if fdc_id not in FDC_IDS:
            continue

        found.add(fdc_id)

        nutrients = {}

        for item in food.get("foodNutrients", []):
            nutrient = item.get("nutrient", {})
            nutrient_id = nutrient.get("id")

            if nutrient_id is not None:
                nutrients[nutrient_id] = item.get("amount")

        print("=" * 70)
        print("FDC ID:", fdc_id)
        print("Description:", food.get("description"))
        print("Data Type:", food.get("dataType"))

        print("\nRequired Nutrients:")

        for nutrient_id, name in REQUIRED_NUTRIENTS.items():
            amount = nutrients.get(nutrient_id)

            status = (
                "FOUND"
                if amount is not None
                else "MISSING"
            )

            print(f"{name}: {amount} [{status}]")

print("\n" + "=" * 70)
print("VERIFICATION SUMMARY")

for fdc_id in sorted(FDC_IDS):
    print(
        f"{fdc_id}:",
        "FOUND" if fdc_id in found else "NOT FOUND"
    )

print("\nTotal mapped records found:", len(found))
print("Total mapped FDC IDs:", len(FDC_IDS))