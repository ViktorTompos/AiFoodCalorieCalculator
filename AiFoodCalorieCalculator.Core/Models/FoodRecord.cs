namespace AiFoodCalorieCalculator.Core.Models
/// <summary>
/// Reprezentuje ulozene jedlo s metadata
/// </summary>
{
    public class FoodRecord
    {
        public String Id { get; set; }
        public NutritionData Nutrition { get; set; } = new();
        public string ImagePath { get; set; } = String.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public String Notes { get; set; } = String.Empty;
    }
}
