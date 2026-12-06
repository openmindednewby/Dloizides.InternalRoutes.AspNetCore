# Dloizides.InternalRoutes.AspNetCore

ASP.NET Core middleware that answers **404** to every `/internal` path reached through a public host you list,
while in-cluster callers (service names, cluster DNS, node IPs) keep the route.

A request is blocked when its `Host` header, or any entry of `X-Forwarded-Host`, names a listed host. Path
spellings that still route to `/internal` are caught: any case, `//internal`, `%69nternal`, `/x/../internal`,
`%2F`-encoded segments, backslashes. Host matching ignores case, port and a trailing dot, and compares IDN
hosts in punycode. A host header that cannot be parsed counts as blocked.

## Install

```
dotnet add package Dloizides.InternalRoutes.AspNetCore
```

## Use

```csharp
using InternalRoutes.AspNetCore.Extensions;

app.UseInternalRoutesBlock(app.Configuration);
```

Register it early: after a correlation-id middleware, before request logging and before routing/auth.

```json
{
  "InternalRoutes": {
    "BlockedHosts": [ "api.example.com", "www.api.example.com" ]
  }
}
```

Environment variables: `InternalRoutes__BlockedHosts__0=api.example.com`. An empty list blocks nothing. The
configured hosts are logged once at startup.

## API

| Member | Purpose |
|---|---|
| `UseInternalRoutesBlock(IApplicationBuilder, IConfiguration)` | Reads `InternalRoutes`, logs the hosts, adds the middleware |
| `InternalRoutesOptions` | `SectionName = "InternalRoutes"`, `BlockedHosts` |
| `InternalRoutesBlockMiddleware` | The middleware, for `UseMiddleware<>()` with `IOptions<InternalRoutesOptions>` from DI |

## License

MIT
