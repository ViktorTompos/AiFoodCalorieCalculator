using System.Text;
using System.Text.Json;
using AiFoodCalorieCalculator.Core.Models;

namespace AiFoodCalorieCalculator.Core.Services
/// <summary>
/// Klient na komunikaciu s Google Gemini API
/// </summary>
{
    public class GeminiApiClient
    {
        //readonly aby sa za behu programu nemenili
        private readonly string _apiKey;
        private readonly HttpClient _httpClient;
        //Generovanie ApiUrl pre Google Gemini API
        private const string ApiUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent";

        public GeminiApiClient(string apiKey)
        {
            if (string.IsNullOrEmpty(apiKey))
                throw new ArgumentNullException("API Key can't be empty ", nameof(apiKey));

            _apiKey = apiKey;
            _httpClient = new HttpClient();
        }
        ///<summary>
        /// Analyzuje fotku jedla a vrati vyzivove informacie
        /// </summary>
        public async Task<NutritionData> AnalyzeFoodImageAsync(string ImagePath)
        {
            try
            {
                //Pokusime sa nacitat obrazok
                if (!File.Exists(ImagePath))
                    throw new FileNotFoundException($"Image not found: {ImagePath}");

                byte[] imageBytes = File.ReadAllBytes(ImagePath);
                string base64Image = Convert.ToBase64String(imageBytes);

                //Typ obrazka
                string mimeType = GetMimeType(ImagePath);

                //Gemini request podla dokumentacie https://ai.google.dev/api/generate-content#json-mode
                var request = new
                {
                    contents = new[]        //Array objektov
                    {
                        new
                        {
                            parts = new object[]   //Aray casti (teda text + obrazok)
                            {
                                new         //Text
                                {
                                    text = @"Analyze this food image and provide nutritional information.
                                         Return ONLY a JSON object (no markdown, no extra text) with this exact structure:
                                         {
                                           ""foodName"": ""Name of the food"",
                                           ""calories"": 0,
                                           ""protein"": 0.0,
                                           ""carbs"": 0.0,
                                           ""fat"": 0.0,
                                           ""confidence"": 85
                                         }
                                         Be as accurate as possible. If you're not sure about something, lower the confidence score.
                                         Values should be per serving/portion shown in image."
                                },
                                new      //Obrazok
                                {
                                    inlineData = new
                                    {
                                        mimeType = mimeType,
                                        data = base64Image
                                    }
                                }
                            }
                        }
                    }
                };
                //Posleme request
                string jsonRequest = JsonSerializer.Serialize(request); //Convert na JSON
                var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

                string fullUrl = $"{ApiUrl}?key={_apiKey}";
                HttpResponseMessage response = await _httpClient.PostAsync(fullUrl, content);

                if (!response.IsSuccessStatusCode)
                {
                    string errorContent = await response.Content.ReadAsStringAsync();
                    throw new HttpRequestException($"Gemini API error: {response.StatusCode} - {errorContent}");
                }

                string responseContent = await response.Content.ReadAsStringAsync();
                return ParseGeminiResponse(responseContent);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Error while analyzing image ", ex);
            }
        }
        /// <summary>
        /// Parsuje JSON odpoved od Gemini
        /// </summary>
        private NutritionData ParseGeminiResponse(string responseContent)
        {
            try
            {
                using var doc = JsonDocument.Parse(responseContent); //using aby nemol memory leak
                var root = doc.RootElement; //struktura ktoru sme si spravili vyssie

                //Do textu dame odpovede
                var candidates = root.GetProperty("candidates");
                var firstCandidate = candidates[0];
                var content = firstCandidate.GetProperty("content");
                var parts = content.GetProperty("parts");
                var text = parts[0].GetProperty("text").GetString();

                if (string.IsNullOrEmpty(text))
                    throw new InvalidOperationException("Gemini returned empty answer.");

                //Parsovanie JSON z textu
                using var nutritionDoc = JsonDocument.Parse(text);
                var nutritionRoot = nutritionDoc.RootElement;

                var nutrition = new NutritionData
                {
                    FoodName = nutritionRoot.GetProperty("foodName").GetString() ?? "Unknown food",
                    Calories = nutritionRoot.GetProperty("calories").GetInt32(),
                    Protein = nutritionRoot.GetProperty("protein").GetDouble(),
                    Carbs = nutritionRoot.GetProperty("carbs").GetDouble(),
                    Fat = nutritionRoot.GetProperty("fat").GetDouble(),
                    Confidence = nutritionRoot.GetProperty("confidence").GetInt32()
                };
                return nutrition;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Couldn't parse answer from Gemini", ex);
            }
        }

        /// <summary>
        /// Urcuje MIME type na zaklade rozsirenia suboru
        /// </summary>
        private string GetMimeType(string filePath)
        {
            return Path.GetExtension(filePath).ToLower() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "image/jpeg"
            };
        }
    }
}
