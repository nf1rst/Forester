using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Forester.Domain.Entities;

namespace Forester.Application.Helper;

public class FastAPIClient(HttpClient client)
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = null };

    public virtual async Task<int> PredictAsync(UserInput userInput)
    {
        var response = await client.PostAsJsonAsync("predict/single", userInput, Options);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<SinglePredictionResponse>();
        return body?.prediction ?? throw new InvalidOperationException("Empty prediction response");
    }

    public virtual async Task<BatchPredictionResponse> PredictBatchAsync(List<UserInput> userInputs)
    {
        var payload = new { instances = userInputs };
        var response = await client.PostAsJsonAsync("predict/batch", payload, Options);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BatchPredictionResponse>()
            ?? throw new InvalidOperationException("Empty prediction response");
    }

    public virtual async Task<string> GetModelVersion()
    {
        string? content = await client.GetStringAsync("/info");
        ModelName? modelName = JsonSerializer.Deserialize<ModelName>(content);
        return modelName?.ModelNameValue ?? "No model availabile at the moment";
    }
    public sealed class ModelName
    {
        [JsonPropertyName("model")]
        public string ModelNameValue { get; set; } = String.Empty;
    }

    public class SinglePredictionResponse
    {
        public int prediction { get; set; }
    }

    public class BatchPredictionResponse
    {
        public List<int> predictions { get; set; } = new();
    }
}
