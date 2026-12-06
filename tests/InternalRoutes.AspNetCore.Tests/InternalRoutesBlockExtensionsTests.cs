using InternalRoutes.AspNetCore.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InternalRoutes.AspNetCore.Tests;

public sealed class InternalRoutesBlockExtensionsTests
{
  private const string PublicHost = "api.example.com";

  [Theory]
  [InlineData("/internal/users/register", PublicHost, StatusCodes.Status404NotFound)]
  [InlineData("/internal/users/register", "api:8080", StatusCodes.Status200OK)]
  [InlineData("/connect/token", PublicHost, StatusCodes.Status200OK)]
  public async Task UseInternalRoutesBlock_WithPublicHostInSettings_ReturnsStatusForTheCaller(string path, string host, int expected)
  {
    var configuration = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal) { ["InternalRoutes:BlockedHosts:0"] = PublicHost })
        .Build();
    var app = new ApplicationBuilder(new ServiceCollection().AddLogging().BuildServiceProvider());
    app.UseInternalRoutesBlock(configuration);
    app.Run(context =>
    {
      context.Response.StatusCode = StatusCodes.Status200OK;
      return Task.CompletedTask;
    });
    var context = new DefaultHttpContext();
    context.Request.Path = new PathString(path);
    context.Request.Host = new HostString(host);

    await app.Build()(context);

    Assert.Equal(expected, context.Response.StatusCode);
  }
}
