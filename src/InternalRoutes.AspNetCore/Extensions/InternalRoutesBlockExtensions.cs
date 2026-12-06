using InternalRoutes.AspNetCore.Configuration;
using InternalRoutes.AspNetCore.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InternalRoutes.AspNetCore.Extensions;

public static class InternalRoutesBlockExtensions
{
  /// <summary>Blocks <c>/internal</c> on the hosts listed in the <c>InternalRoutes</c> section.</summary>
  public static IApplicationBuilder UseInternalRoutesBlock(this IApplicationBuilder app, IConfiguration configuration)
  {
    var options = configuration.GetSection(InternalRoutesOptions.SectionName).Get<InternalRoutesOptions>()
        ?? new InternalRoutesOptions();
    app.ApplicationServices.GetRequiredService<ILogger<InternalRoutesBlockMiddleware>>().LogInformation(
        "/internal answers 404 on these hosts: {BlockedHosts}",
        options.BlockedHosts.Count == 0 ? "(none)" : string.Join(", ", options.BlockedHosts));
    return app.UseMiddleware<InternalRoutesBlockMiddleware>(Options.Create(options));
  }
}
