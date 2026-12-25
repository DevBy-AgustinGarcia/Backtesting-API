namespace PortfolioAnalytics.Application.DTOs;

/// <summary>
/// API response model for a backtest run. Metrics are null until the run completes;
/// AnnualizedReturn and SharpeRatio stay null when the period is shorter than one year.
/// </summary>
public sealed record BacktestRunResponse
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public string Symbol { get; init; } = string.Empty;
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public decimal InitialCapital { get; init; }
    public string? Source { get; init; }
    public string StrategyType { get; init; } = "BuyAndHold";
    public string Status { get; init; } = "Queued";
    /// <summary>Why the run failed; null for any other status.</summary>
    public string? FailureReason { get; init; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; init; }
    public decimal? TotalReturn { get; init; }
    public decimal? AnnualizedReturn { get; init; }
    public decimal? MaxDrawdown { get; init; }
    public decimal? SharpeRatio { get; init; }
    public decimal? Volatility { get; init; }
    public int? TradeCount { get; init; }
}
