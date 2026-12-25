using PortfolioAnalytics.Domain.Entities;
using PortfolioAnalytics.Domain.Exceptions;
namespace PortfolioAnalytics.Domain.Services;
/// <summary>Evaluates deterministic buy-and-hold backtests using historical market data.</summary>
public sealed class BacktestCalculator
{
    private const decimal TradingDaysPerYear = 252m;
    private const decimal CalendarDaysPerYear = 365m;
    public PerformanceMetrics EvaluateBuyAndHold(Guid backtestRunId, IEnumerable<MarketDataPoint> series, decimal initialCash = 10_000m)
    {
        ArgumentNullException.ThrowIfNull(series);
        if (backtestRunId == Guid.Empty) throw new ArgumentException("Backtest run identifier is required.", nameof(backtestRunId));
        if (initialCash <= 0m) throw new ArgumentException("Initial cash must be greater than zero.", nameof(initialCash));
        var orderedSeries = series.OrderBy(point => point.Date).ToList();
        if (orderedSeries.Count == 0) throw new ArgumentException("Market data series cannot be empty.", nameof(series));
        EnsureSingleSource(orderedSeries);
        var startPrice = orderedSeries[0].Close;
        var endPrice = orderedSeries[^1].Close;
        var totalReturn = (endPrice - startPrice) / startPrice;
        var annualizedReturn = CalculateAnnualizedReturn(orderedSeries);
        var maxDrawdown = CalculateMaxDrawdown(orderedSeries);
        var returns = CalculateReturns(orderedSeries);
        var volatility = CalculateVolatility(returns);
        // Without an annualized return there is no Sharpe ratio either.
        var sharpeRatio = volatility == 0m && annualizedReturn is not null ? 0m : annualizedReturn / volatility;
        return new PerformanceMetrics(backtestRunId, totalReturn, annualizedReturn, maxDrawdown, sharpeRatio, volatility, returns.Count > 0 ? 1 : 0);
    }
    // Two sources may quote different prices for the same day, so mixing them invents returns.
    private static void EnsureSingleSource(IReadOnlyList<MarketDataPoint> series)
    {
        var sources = series.Select(point => point.Source).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToList();
        if (sources.Count > 1) throw new BacktestDataException($"The market data mixes several sources ({string.Join(", ", sources)}). Choose one source for the backtest.");
    }
    // Returns null below one year: extrapolating a short period produces meaningless yearly figures.
    private static decimal? CalculateAnnualizedReturn(IReadOnlyList<MarketDataPoint> series)
    {
        var days = series[^1].Date.DayNumber - series[0].Date.DayNumber;
        if (days < CalendarDaysPerYear) return null;
        var growth = (double)(series[^1].Close / series[0].Close);
        return (decimal)Math.Pow(growth, (double)(CalendarDaysPerYear / days)) - 1m;
    }
    private static decimal CalculateMaxDrawdown(IReadOnlyList<MarketDataPoint> series)
    {
        var peak = series[0].Close;
        var maxDrawdown = 0m;
        foreach (var point in series)
        {
            if (point.Close > peak) peak = point.Close;
            if (peak == 0m) continue;
            var drawdown = (peak - point.Close) / peak;
            if (drawdown > maxDrawdown) maxDrawdown = drawdown;
        }
        return maxDrawdown;
    }
    private static List<decimal> CalculateReturns(IReadOnlyList<MarketDataPoint> series)
    {
        var returns = new List<decimal>();
        for (var index = 1; index < series.Count; index++)
        {
            var previousClose = series[index - 1].Close;
            if (previousClose != 0m) returns.Add((series[index].Close - previousClose) / previousClose);
        }
        return returns;
    }
    private static decimal CalculateVolatility(IReadOnlyList<decimal> returns)
    {
        if (returns.Count == 0) return 0m;
        var average = returns.Average();
        var variance = returns.Select(value => (value - average) * (value - average)).Average();
        return (decimal)Math.Sqrt((double)variance) * (decimal)Math.Sqrt((double)TradingDaysPerYear);
    }
}