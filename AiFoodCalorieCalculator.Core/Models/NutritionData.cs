namespace AiFoodCalorieCalculator.Core.Models

///    <summary>
///     Reprezentacia vyzivovych udajov pre jedlo
///    </summary>
{
    public class NutritionData
    {
        public String FoodName { get; set; } = String.Empty;
        public int Calories { get; set; }
        public double Protein { get; set; }
        public double Carbs { get; set; }
        public double Fat {  get; set; }
        public int Confidence { get; set; }

        public override string ToString()
        {
            //Pouzitie $""" pre zachovanie formatovania bez pouzivanie \n
            return
                $"""
                Food: {FoodName} 
                Calories: {Calories}kcal 
                Protein: {Protein}g 
                Carbs: {Carbs}g Fats: 
                {Fat}g 
                Confidence {Confidence}%
                """;
        }
    }
}
