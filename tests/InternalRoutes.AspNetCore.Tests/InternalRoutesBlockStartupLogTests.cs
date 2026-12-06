using InternalRoutes.AspNetCore.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace InternalRoutes.AspNetCore.Tests;

public sealed class InternalRoutesBlockStartupLogTests
{
  [Theory]
  [InlineData("a.example", "b.example", "/internal answers 404 on these hosts: a.example, b.example")]
  [InlineData(null, null, "/internal answers 404 on these hosts: (none)")]
  public async Task UseInternalRoutesBlock_WithConfiguredHosts_LogsThemOnce(string? first, string? second, string expected)
  {
    using var log = new RecordingLoggerProvider();
    var builder = WebApplication.CreateSlimBuilder();
    builder.Logging.ClearProviders().AddProvider(log);
    await using var app = builder.Build();
    var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
    {
      ["InternalRoutes:BlockedHosts:0"] = first,
      ["InternalRoutes:BlockedHosts:1"] = second,
    }.Where(setting => setting.Value is not null)).Build();

    app.UseInternalRoutesBlock(configuration);

    Assert.Equal([expected], log.Messages);
  }

  private sealed class RecordingLoggerProvider : ILoggerProvider, ILogger
  {
    public List<string> Messages { get; } = [];

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Messages.Add(formatter(state, exception));

    public void Dispose()
    {
    }
  }
}
