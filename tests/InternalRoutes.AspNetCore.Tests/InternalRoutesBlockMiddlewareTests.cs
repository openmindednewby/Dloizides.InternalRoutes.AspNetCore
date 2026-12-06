using InternalRoutes.AspNetCore.Middleware;
using InternalRoutes.AspNetCore.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace InternalRoutes.AspNetCore.Tests;

public sealed class InternalRoutesBlockMiddlewareTests
{
  private const string InternalPath = "/internal/v1/items";
  private const string InClusterHost = "api:8080";
  private const string PublicHost = "api.example.com";

  [Theory]
  [InlineData("api.example.com")]
  [InlineData("www.api.example.com")]
  [InlineData("selfhost.example.com")]
  [InlineData("api.example.com:443")]
  [InlineData("API.Example.COM")]
  [InlineData("api.example.com.")]
  [InlineData("api.example.com.:443")]
  public async Task Invoke_WithInternalPathOnBlockedHost_Returns404(string host)
  {
    var status = await StatusOfAsync(InternalPath, host, forwardedHost: null);

    Assert.Equal(StatusCodes.Status404NotFound, status);
  }

  [Theory]
  [InlineData("api.example.com")]
  [InlineData("www.api.example.com")]
  [InlineData("selfhost.example.com")]
  [InlineData("SelfHost.example.com:443")]
  [InlineData("evil.example, api.example.com")]
  [InlineData("api.example.com, bff:8080")]
  public async Task Invoke_WithInternalPathForwardedFromBlockedHost_Returns404(string forwardedHost)
  {
    var status = await StatusOfAsync(InternalPath, InClusterHost, forwardedHost);

    Assert.Equal(StatusCodes.Status404NotFound, status);
  }

  [Theory]
  [InlineData("api")]
  [InlineData("console.example.com")]
  [InlineData("")]
  public async Task Invoke_WithSpoofedForwardedHostOnBlockedHost_Returns404(string forwardedHost)
  {
    var status = await StatusOfAsync(InternalPath, PublicHost, forwardedHost);

    Assert.Equal(StatusCodes.Status404NotFound, status);
  }

  [Theory]
  [InlineData("/internal")]
  [InlineData("/Internal/v1/applicants")]
  [InlineData("//internal/v1/items")]
  [InlineData("/%69nternal/v1/applicants")]
  [InlineData("/x/../internal/v1/items")]
  [InlineData("/./internal/v1/items")]
  [InlineData("/internal/v1/items/..%2F..%2F..%2Fv1")]
  [InlineData("/x%2F..%2Finternal/v1/applicants")]
  [InlineData("/\\internal\\v1")]
  public async Task Invoke_WithInternalPathSpelling_Returns404(string path)
  {
    var status = await StatusOfAsync(path, PublicHost, forwardedHost: null);

    Assert.Equal(StatusCodes.Status404NotFound, status);
  }

  [Theory]
  [InlineData("api:8080", null)]
  [InlineData("api.default.svc.cluster.local:8080", null)]
  [InlineData("10.0.0.2:30332", null)]
  [InlineData("api:8080", "console.example.com")]
  public async Task Invoke_WithInternalPathFromOtherCaller_PassesThrough(string host, string? forwardedHost)
  {
    var status = await StatusOfAsync(InternalPath, host, forwardedHost);

    Assert.Equal(StatusCodes.Status200OK, status);
  }

  [Theory]
  [InlineData("/")]
  [InlineData("/internalx")]
  [InlineData("/v1/internal/items")]
  public async Task Invoke_WithOtherPathOnBlockedHost_PassesThrough(string path)
  {
    var status = await StatusOfAsync(path, PublicHost, forwardedHost: null);

    Assert.Equal(StatusCodes.Status200OK, status);
  }

  [Theory]
  [InlineData("xn--bcher-kva.example", "xn--bcher-kva.example")]
  [InlineData("xn--bcher-kva.example", "XN--BCHER-KVA.example:443")]
  [InlineData("bücher.example", "xn--bcher-kva.example")]
  public async Task Invoke_WithInternationalHostName_Returns404(string blockedHost, string hostHeader)
  {
    var options = new InternalRoutesOptions { BlockedHosts = { blockedHost } };
    var parsedHost = HostString.FromUriComponent(hostHeader).Value ?? hostHeader;

    var direct = await StatusOfAsync(InternalPath, parsedHost, forwardedHost: null, options);
    var forwarded = await StatusOfAsync(InternalPath, InClusterHost, hostHeader, options);

    Assert.Equal(StatusCodes.Status404NotFound, direct);
    Assert.Equal(StatusCodes.Status404NotFound, forwarded);
  }

  [Fact]
  public async Task Invoke_WithMistypedHostInSettings_StillBlocksTheOtherHosts()
  {
    var options = new InternalRoutesOptions { BlockedHosts = { "xn--99999999.example", PublicHost } };

    var status = await StatusOfAsync(InternalPath, PublicHost, forwardedHost: null, options);

    Assert.Equal(StatusCodes.Status404NotFound, status);
  }

  [Fact]
  public async Task Invoke_WithNoBlockedHosts_PassesThrough()
  {
    var status = await StatusOfAsync(InternalPath, PublicHost, forwardedHost: null, new InternalRoutesOptions());

    Assert.Equal(StatusCodes.Status200OK, status);
  }

  private static InternalRoutesOptions ThreePublicHosts() => new()
  {
    BlockedHosts = { "api.example.com", "www.api.example.com", "selfhost.example.com" },
  };

  private static async Task<int> StatusOfAsync(
      string path, string host, string? forwardedHost, InternalRoutesOptions? options = null)
  {
    var context = new DefaultHttpContext();
    context.Request.Path = new PathString(path);
    context.Request.Host = new HostString(host);
    if (forwardedHost is not null)
      context.Request.Headers["X-Forwarded-Host"] = forwardedHost;

    await new InternalRoutesBlockMiddleware(_ => Task.CompletedTask, Options.Create(options ?? ThreePublicHosts()))
        .InvokeAsync(context);

    return context.Response.StatusCode;
  }
}
