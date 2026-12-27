#region Purpose
// Share the call runner and console redirect with the two hosts. Allow standalone and combined test runfiles to exercise internal APIs.
#endregion

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("TimeWarp.Nuru.Tests")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("TimeWarp.Nuru.Daemon")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("TimeWarp.Nuru.McpHost")]
