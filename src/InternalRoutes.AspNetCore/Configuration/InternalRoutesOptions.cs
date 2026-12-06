namespace InternalRoutes.AspNetCore.Configuration;

/// <summary>Public hosts on which every <c>/internal</c> path answers 404; empty blocks nothing.</summary>
public sealed class InternalRoutesOptions
{
  public const string SectionName = "InternalRoutes";

  public IList<string> BlockedHosts { get; } = new List<string>();
}
