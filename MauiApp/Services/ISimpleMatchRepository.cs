using MauiApp.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public interface ISimpleMatchRepository
{
    Task<List<MatchModel>> GetMatchesAsync(
        bool forceRefresh = false,
        string? strategy = null,
        string? result = null,
        DateTime? from = null,
        DateTime? to = null,
        int limit = 50);
    Task<MatchStatisticsModel> GetStatisticsAsync(bool forceRefresh = false);
    Task<List<StrategyPerformanceModel>> GetStrategyPerformanceAsync(bool forceRefresh = false);
    bool IsOnline { get; }
    DateTime? LastSyncTime { get; }
}
