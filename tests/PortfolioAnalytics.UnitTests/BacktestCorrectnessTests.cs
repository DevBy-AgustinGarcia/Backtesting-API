using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using PortfolioAnalytics.Api.Backtesting;
using PortfolioAnalytics.Api.Controllers;
using PortfolioAnalytics.Application.Commands;
using PortfolioAnalytics.Application.DTOs;
using PortfolioAnalytics.Application.Handlers;
using PortfolioAnalytics.Application.Services;
using PortfolioAnalytics.Domain.Entities;
using PortfolioAnalytics.Domain.Interfaces;
using PortfolioAnalytics.Domain.Services;
using PortfolioAnalytics.Infrastructure.Repositories;

namespace PortfolioAnalytics.UnitTests;

// Protects backtest results from bad prices: who can write them, which ones are accepted,
// how sources are kept apart, and what the user sees when a run fails.
public sealed class BacktestCorrectnessTests
{
    private static readonly DateOnly Start = new(2024, 1, 1);

    [Theory]
    [InlineData(0, 110, 90, 100, 1)]     // open is not positive
    [InlineData(100, 110, 0, 100, 1)]    // low is not positive
    [InlineData(100, 110, 90, -5, 1)]    // close is not positive
    [InlineData(100, 110, 90, 111, 1)]   // close above high
    [InlineData(100, 110, 90, 89, 1)]    // close below low
    [InlineData(111, 110, 90, 100, 1)]   // open above high
    [InlineData(89, 110, 90, 100, 1)]    // open below low
    [InlineData(100, 110, 90, 100, -1)]  // negative volume
    public void MarketDataPoint_WithImpossibleValues_Throws(int open, int high, int low, int close, int volume)
    {
        Assert.Throws<ArgumentException>(() =>
            new MarketDataPoint("AAPL", Start, open, high, low, close, volume, "test"));
    }

    [Fact]
    public void MarketDataPoint_WithFlatPriceAndNoVolume_IsAccepted()
    {
        var point = new MarketDataPoint("AAPL", Start, 100m, 100m, 100m, 100m, 0m, "test");

        Assert.Equal(100m, point.Close);
    }

    [Fact]
    public async Task RunBacktest_WithSource_IgnoresPricesFromOtherSources()
    {
        var repository = await CreateRepositoryWithTwoSourcesAsync();
        var handler = new RunBacktestHandler(repository, new BacktestCalculator());

        var metrics = await handler.HandleAsync(CreateCommand() with { Source = "YAHOO" });

        Assert.Equal(0.10m, metrics.TotalReturn);
    }

    [Fact]
    public async Task Worker_WithMixedSources_FailsWithReasonAndNoMetrics()
    {
        var run = await ExecuteAsync(await CreateRepositoryWithTwoSourcesAsync());

        Assert.Equal("Failed", run.Status);
        Assert.Contains("manual, yahoo", run.FailureReason);
        Assert.Null(run.TotalReturn);
    }

    [Fact]
    public async Task Worker_WithoutMarketData_FailsWithReason()
    {
        var run = await ExecuteAsync(new InMemoryMarketDataRepository());

        Assert.Equal("Failed", run.Status);
        Assert.Contains("No market data available", run.FailureReason);
    }

    // Internal errors may carry connection strings or paths, so they never reach the user.
    [Fact]
    public async Task Worker_WithUnexpectedError_HidesInternalDetails()
    {
        var run = await ExecuteAsync(new BrokenRepository());

        Assert.Equal("Failed", run.Status);
        Assert.Equal("The backtest failed unexpectedly.", run.FailureReason);
    }

    [Theory]
    [InlineData("Production", false)]
    [InlineData("Development", true)]
    public async Task SyncMarketData_OnlyWritesInDevelopment(string environmentName, bool isStored)
    {
        var repository = new InMemoryMarketDataRepository();
        var controller = new MarketDataController(
            new SyncMarketDataHandler(repository),
            new GetMarketDataBySymbolHandler(repository),
            new HostingEnvironment { EnvironmentName = environmentName });
        var request = new MarketDataPointRequest
        {
            Symbol = "AAPL", Date = Start, Open = 100m, High = 100m, Low = 100m, Close = 100m
        };

        var response = await controller.SyncAsync(new[] { request }, CancellationToken.None);
        var stored = await repository.GetBySymbolAsync("AAPL", Start, Start);

        Assert.Equal(isStored, stored.Any());
        Assert.Equal(isStored, response.Result is OkObjectResult);
        Assert.Equal(!isStored, response.Result is NotFoundResult);
    }

    private static RunBacktestCommand CreateCommand() =>
        new(Guid.NewGuid(), "AAPL", Start, Start.AddDays(1)) { RunId = Guid.NewGuid() };

    private static async Task<InMemoryMarketDataRepository> CreateRepositoryWithTwoSourcesAsync()
    {
        var repository = new InMemoryMarketDataRepository();
        await repository.AddRangeAsync(new[]
        {
            new MarketDataPoint("AAPL", Start, 100m, 100m, 100m, 100m, 1m, "yahoo"),
            new MarketDataPoint("AAPL", Start.AddDays(1), 110m, 110m, 110m, 110m, 1m, "yahoo"),
            new MarketDataPoint("AAPL", Start.AddDays(1), 999m, 999m, 999m, 999m, 1m, "manual")
        });
        return repository;
    }

    // Runs one queued backtest through the real worker and returns its final state.
    private static async Task<BacktestRunResponse> ExecuteAsync(IMarketDataRepository repository)
    {
        var command = CreateCommand();
        var store = new BacktestExecutionStore();
        store.Save(new BacktestRunResponse { Id = command.RunId, UserId = command.UserId });
        var queue = new BacktestExecutionQueue(1);
        await queue.EnqueueAsync(new BacktestWorkItem(command.RunId, command.UserId, command));
        using var worker = new BacktestExecutionWorker(
            queue,
            new RunBacktestHandler(repository, new BacktestCalculator()),
            store,
            NullLogger<BacktestExecutionWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        for (var attempt = 0; attempt < 200 && store.GetById(command.RunId, command.UserId)!.CompletedAt is null; attempt++)
        {
            await Task.Delay(10);
        }

        await worker.StopAsync(CancellationToken.None);
        return store.GetById(command.RunId, command.UserId)!;
    }

    private sealed class BrokenRepository : IMarketDataRepository
    {
        public Task AddRangeAsync(IEnumerable<MarketDataPoint> points, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IEnumerable<MarketDataPoint>> GetBySymbolAsync(string symbol, DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Host=secret-db;Password=secret");
    }
}
