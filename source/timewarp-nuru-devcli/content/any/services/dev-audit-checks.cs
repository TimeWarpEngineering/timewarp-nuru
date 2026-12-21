#region Purpose
// The registry `dev audit` reads its checks and its optional pass cache from,
// plus the named-subset selection an in-process caller uses.
#endregion
#region Design
// Partial methods, not DI or reflection. DevCli is a source-only package, so this
// class compiles into the consuming dev CLI's own assembly. A repo with checks adds,
// in its tools/dev-cli:
//
//   internal static partial class DevAuditChecks
//   {
//     static partial void AddRepoChecks(List<IDevAuditCheck> checks) => checks.Add(new MyCheck());
//     static partial void ConfigurePassCache(ref IDevAuditPassCache? devAuditPassCache) => devAuditPassCache = DevAuditTreeStamp.Create();
//   }
//
// A repo without checks writes nothing and the calls compile away. A repo that skips
// ConfigurePassCache gets no pass cache: every run runs every check. This is fixed at
// compile time, so it works under AOT and trimming. Nuru's source-generated DI does not
// resolve IEnumerable<T> parameters, which ruled out a DI multi-registration.
//
// Named(...) picks checks by Name for a run that does not go through the route (ganda's PR
// workflow runs only its deps check). It keeps registry order, and an unknown
// name throws: a typo there is the caller's bug, and silently running fewer checks would
// hide it.
#endregion

namespace DevCli;

internal static partial class DevAuditChecks
{
  public static IReadOnlyList<IDevAuditCheck> All()
  {
    List<IDevAuditCheck> checks = [];
    AddRepoChecks(checks);
    return checks;
  }

  public static IReadOnlyList<IDevAuditCheck> Named(params IEnumerable<string> names) => Select(All(), names);

  public static IReadOnlyList<IDevAuditCheck> Select(IReadOnlyList<IDevAuditCheck> checks, IEnumerable<string> names)
  {
    ArgumentNullException.ThrowIfNull(checks);
    ArgumentNullException.ThrowIfNull(names);

    HashSet<string> wanted = new(names, StringComparer.Ordinal);
    HashSet<string> known = new(checks.Select(devAuditCheck => devAuditCheck.Name), StringComparer.Ordinal);
    List<string> unknown = [.. wanted.Where(name => !known.Contains(name)).Order(StringComparer.Ordinal)];
    if (unknown.Count > 0)
    {
      string registered = known.Count == 0 ? "none" : string.Join(", ", known.Order(StringComparer.Ordinal));
      throw new ArgumentException(
        $"dev audit has no check named {string.Join(", ", unknown)}; registered: {registered}",
        nameof(names));
    }

    return [.. checks.Where(devAuditCheck => wanted.Contains(devAuditCheck.Name))];
  }

  public static IDevAuditPassCache? PassCache()
  {
    IDevAuditPassCache? devAuditPassCache = null;
    ConfigurePassCache(ref devAuditPassCache);
    return devAuditPassCache;
  }

  static partial void AddRepoChecks(List<IDevAuditCheck> checks);

  static partial void ConfigurePassCache(ref IDevAuditPassCache? devAuditPassCache);
}
