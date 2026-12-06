using System.Net;
using System.Net.Sockets;
using System.Text;
using InternalRoutes.AspNetCore.Middleware;
using InternalRoutes.AspNetCore.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace InternalRoutes.AspNetCore.Tests;

/// <summary>Sends raw request lines, because HttpClient rewrites dot segments before they leave.</summary>
public sealed class InternalRoutesBlockOnKestrelTests
{
  private const string PublicHost = "api.example.com";

  [Theory]
  [InlineData("/internal/v1/items")]
  [InlineData("/Internal/v1/applicants")]
  [InlineData("//internal/v1/items")]
  [InlineData("/%69nternal/v1/applicants")]
  [InlineData("/x/../internal/v1/items")]
  [InlineData("/x/%2e%2e/internal/v1/items")]
  [InlineData("http://api.example.com/internal/v1/items")]
  public async Task Get_WithInternalTargetOnBlockedHost_Returns404(string target)
  {
    var statusLine = await StatusLineAsync(target, PublicHost);

    Assert.Equal("HTTP/1.1 404 Not Found", statusLine);
  }

  [Theory]
  [InlineData("xn--99999999.example", "")]
  [InlineData("api:8080", "X-Forwarded-Host: xn--99999999.example\r\n")]
  public async Task Get_WithInvalidInternationalHost_Returns404(string host, string extraHeaders)
  {
    var statusLine = await StatusLineAsync("/internal/v1/items", host, extraHeaders);

    Assert.Equal("HTTP/1.1 404 Not Found", statusLine);
  }

  [Fact]
  public async Task Get_WithAbsoluteTargetNamingAnotherHost_Returns400()
  {
    var statusLine = await StatusLineAsync("http://api/internal/v1/items", PublicHost);

    Assert.Equal("HTTP/1.1 400 Bad Request", statusLine);
  }

  [Theory]
  [InlineData("/internal/v1/items", "api:8080")]
  [InlineData("/internalx", "api.example.com")]
  [InlineData("/internal/../v1/me", "api.example.com")]
  public async Task Get_WithAllowedTarget_Returns200(string target, string host)
  {
    var statusLine = await StatusLineAsync(target, host);

    Assert.Equal("HTTP/1.1 200 OK", statusLine);
  }

  private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

  private static async Task<string?> StatusLineAsync(string target, string host, string extraHeaders = "")
  {
    using var timeout = new CancellationTokenSource(RequestTimeout);
    var builder = WebApplication.CreateSlimBuilder();
    builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, port: 0));
    builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
    builder.Services.Configure<InternalRoutesOptions>(options => options.BlockedHosts.Add(PublicHost));
    await using var app = builder.Build();
    app.UseMiddleware<InternalRoutesBlockMiddleware>();
    app.Run(context => context.Response.WriteAsync("reached", context.RequestAborted));
    await app.StartAsync(timeout.Token);

    using var client = new TcpClient();
    await client.ConnectAsync(IPAddress.Loopback, new Uri(app.Urls.Single()).Port, timeout.Token);
    await using var stream = client.GetStream();
    await stream.WriteAsync(Encoding.ASCII.GetBytes($"GET {target} HTTP/1.1\r\nHost: {host}\r\n{extraHeaders}Connection: close\r\n\r\n"), timeout.Token);
    using var reader = new StreamReader(stream);
    return await reader.ReadLineAsync(timeout.Token);
  }
}
