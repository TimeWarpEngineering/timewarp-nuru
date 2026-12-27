#region Purpose
// Global usings shared by every file in timewarp-nuru-search.
#endregion

global using Microsoft.Data.Sqlite;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging;
global using System;
global using System.Collections.Generic;
global using System.Data.Common;
global using System.Globalization;
global using System.IO;
global using System.Linq;
global using System.Text;
global using System.Text.Json;
global using System.Threading;
global using System.Threading.Tasks;
global using TimeWarp.Amuru;
global using TimeWarp.Mediator;
global using TimeWarp.Nuru;
global using TimeWarp.Nuru.Search.Endpoints;
global using TimeWarp.Nuru.Search.Services;
global using TimeWarp.Terminal;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("timewarp-nuru-search-tests")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("search-01-fts-sanitizer")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("search-02-version-formatter")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("search-03-search-index")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("search-04-database-path")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("search-05-search-query-output")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("search-06-index-rebuild-path")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("search-07-cli-key")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("run-ci-tests")]
