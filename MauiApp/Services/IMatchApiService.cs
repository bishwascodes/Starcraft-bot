using MauiApp.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public interface IMatchApiService
{
    Task<List<MatchModel>> GetAllMatchesAsync(
        string? strategy = null,
        string? result = null,
        DateTime? from = null,
        DateTime? to = null,
        int limit = 50);
    Task<MatchModel?> GetMatchByIdAsync(int id);
    Task<MatchStatisticsModel> GetStatisticsAsync();
    Task<MatchModel?> GetOngoingMatchAsync();
    Task<MatchModel?> UpdateMatchAsync(int id, UpdateMatchModel updateModel);
    Task<List<StrategyPerformanceModel>> GetStrategyPerformanceAsync();
}
