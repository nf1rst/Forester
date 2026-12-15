using System;
using Forester.Domain.Entities;

namespace Forester.Application.Helper;

public class SinglePredictionResponse
{
    public int prediction { get; set; }
}

public class BatchPredictionResponse
{
    public List<int> predictions { get; set; } = new();
}

public interface IFastAPIClient
{
    Task<int> PredictAsync(UserInput input);
    Task<string> GetModelVersion();
    Task<BatchPredictionResponse> PredictBatchAsync(List<UserInput> inputs);
}
