namespace PortfolioAnalytics.Domain.Exceptions;

/// <summary>
/// The market data cannot produce a reliable backtest. Its message is shown to the user as the failure reason.
/// </summary>
public sealed class BacktestDataException(string message) : InvalidOperationException(message);
