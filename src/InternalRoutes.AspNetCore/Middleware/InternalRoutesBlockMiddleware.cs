using InternalRoutes.AspNetCore.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace InternalRoutes.AspNetCore.Middleware;

/// <summary>Answers 404 to <c>/internal</c> paths that arrive through a configured public host.</summary>
public sealed class InternalRoutesBlockMiddleware
{
  private const string InternalSegment = "internal";
  private const string ForwardedHostHeader = "X-Forwarded-Host";

  private static readonly char[] PathSeparators = ['/', '\\'];

  private readonly RequestDelegate _next;
  private readonly HashSet<string> _blockedHosts;

  public InternalRoutesBlockMiddleware(RequestDelegate next, IOptions<InternalRoutesOptions> options)
  {
    _next = next;
    _blockedHosts = options.Value.BlockedHosts
        .Select(HostName)
        .Where(host => host.Length > 0)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);
  }

  public Task InvokeAsync(HttpContext context)
  {
    if (_blockedHosts.Count == 0 || !IsInternal(context.Request.Path) || !CameThroughBlockedHost(context.Request))
      return _next(context);

    context.Response.StatusCode = StatusCodes.Status404NotFound;
    return Task.CompletedTask;
  }

  private bool CameThroughBlockedHost(HttpRequest request) =>
      IsBlocked(request.Headers.Host.ToString())
      || request.Headers[ForwardedHostHeader].SelectMany(value => (value ?? string.Empty).Split(',')).Any(IsBlocked);

  private bool IsBlocked(string host) =>
      ParseHost(host) is not { } name || _blockedHosts.Contains(name);

  private static string HostName(string configured) => ParseHost(configured) ?? configured.Trim();

  private static string? ParseHost(string value)
  {
    try
    {
      return HostString.FromUriComponent(value.Trim().ToLowerInvariant()).Host.TrimEnd('.');
    }
    catch (ArgumentException)
    {
      return null;
    }
  }

  private static bool IsInternal(PathString path)
  {
    var raw = path.Value ?? string.Empty;
    return StartsWithInternal(Segments(raw)) || StartsWithInternal(ResolveDots(Segments(Uri.UnescapeDataString(raw))));
  }

  private static string[] Segments(string path) =>
      path.Split(PathSeparators, StringSplitOptions.RemoveEmptyEntries);

  private static bool StartsWithInternal(IReadOnlyList<string> segments) =>
      segments.Count > 0 && string.Equals(segments[0], InternalSegment, StringComparison.OrdinalIgnoreCase);

  private static List<string> ResolveDots(IReadOnlyList<string> segments)
  {
    var resolved = new List<string>();
    foreach (var segment in segments)
    {
      if (segment is "." || (segment is ".." && resolved.Count == 0))
        continue;

      if (segment is "..")
        resolved.RemoveAt(resolved.Count - 1);
      else
        resolved.Add(segment);
    }

    return resolved;
  }
}
