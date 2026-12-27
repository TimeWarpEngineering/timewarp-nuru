#region Purpose
// MSBuild task that generates a JsonSerializerContext for user-defined return types before CoreCompile.
// Uses the same IR infrastructure as the source generator (DslInterpreter, EndpointExtractor) to extract
// return types from BOTH delegate routes AND endpoints.
#endregion

#region Design
// MSBuild supplies the SDK Roslyn directory. Load both assemblies into the task context before the JIT
// compiles ExecuteAnalysis. Direct callers can supply Roslyn through their own references.
// The task runs before CoreCompile, so it cannot see the generator's output; it builds its own
// compilation from the project's source files and references and reuses the generator's extractors,
// which keeps the registered types identical to what the generated routes serialize. Two contexts are
// emitted because the naming rules differ: return values use camelCase, while JSON members keep
// declared property names (--json-args keys) and bind case-insensitively. Both are internal partial
// JsonSerializerContext classes, so System.Text.Json source generation keeps serialization AOT-safe.
// A file or reference that cannot be read is skipped with a low-importance message, not an error;
// only an unexpected exception fails the build, so a project with no Nuru DSL still builds. Unexpected
// extraction or generation bugs must fail loudly rather than fall back silently to ToString() output;
// the expected "no DSL in this compilation unit" cases are fail-soft inside ExecuteCore and the
// extractors and never reach the failing catch. Execute then clears GeneratedFiles. When no type needs
// JSON the task generates nothing. The file is NuruUserTypesJsonContext.g.cs under the intermediate
// output path. Return-value types use camelCase; JSON member types keep declared property names
// (--json-args keys are those names) and match ignoring case, so an MCP client's camelCase key binds
// the declared member. EnsureGlobalPrefix leaves a simple name without a namespace as is, since it is
// likely a type local to the project. A registration whose STJ name collides gets its own
// TypeInfoPropertyName, to avoid a SYSLIB1031 collision.
#endregion

namespace TimeWarp.Nuru.Build;

public partial class GenerateNuruJsonContextTask : Microsoft.Build.Utilities.Task
{
  [Required]
  public ITaskItem[] SourceFiles { get; set; } = [];

  [Required]
  public string IntermediateOutputPath { get; set; } = "";

  public ITaskItem[] References { get; set; } = [];

  public string RoslynDirectory { get; set; } = "";
  public string DefineConstants { get; set; } = "";
  public string LangVersion { get; set; } = "";

  [Output]
  public ITaskItem[] GeneratedFiles { get; set; } = [];

  public override bool Execute()
  {
    try
    {
      if (RoslynDirectory.Length > 0)
      {
        System.Runtime.Loader.AssemblyLoadContext assemblyLoadContext = System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(typeof(GenerateNuruJsonContextTask).Assembly)!;
        assemblyLoadContext.LoadFromAssemblyPath(Path.Combine(RoslynDirectory, "Microsoft.CodeAnalysis.dll"));
        assemblyLoadContext.LoadFromAssemblyPath(Path.Combine(RoslynDirectory, "Microsoft.CodeAnalysis.CSharp.dll"));
      }

      return ExecuteCore();
    }
    catch (Exception exception)
    {
      Log.LogError($"TimeWarp.Nuru.Build: Failed to generate JSON context: {exception.GetType().Name}: {exception.Message}");
      Log.LogMessage(MessageImportance.High, $"TimeWarp.Nuru.Build: Stack trace: {exception.StackTrace}");
      GeneratedFiles = [];
      return false;
    }
  }

  private bool ExecuteCore()
  {
    string outputFile = Path.Combine(IntermediateOutputPath, "NuruUserTypesJsonContext.g.cs");
    if (!ExecuteAnalysis(outputFile))
      return false;

    if (GeneratedFiles.Length == 0)
      File.Delete(outputFile);

    return true;
  }

  private bool ExecuteAnalysis(string outputFile)
  {
    if (SourceFiles.Length == 0)
    {
      Log.LogMessage(MessageImportance.Low, "TimeWarp.Nuru.Build: No source files to analyze");
      GeneratedFiles = [];
      return true;
    }

    if (!LanguageVersionFacts.TryParse(LangVersion, out LanguageVersion languageVersion) && LangVersion.Length > 0)
    {
      Log.LogError($"TimeWarp.Nuru.Build: Invalid LangVersion '{LangVersion}'");
      return false;
    }

    CSharpParseOptions cSharpParseOptions = new(
      languageVersion: languageVersion,
      preprocessorSymbols: DefineConstants.Split([';', ',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    List<SyntaxTree> syntaxTrees = [];
    foreach (ITaskItem sourceFileTaskItem in SourceFiles)
    {
      string filePath = sourceFileTaskItem.ItemSpec;
      if (!File.Exists(filePath))
        continue;

      try
      {
        string sourceText = File.ReadAllText(filePath);
        SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(sourceText, cSharpParseOptions, path: filePath);
        syntaxTrees.Add(syntaxTree);
      }
      catch (IOException readIOException)
      {
        Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Failed to parse {filePath}: {readIOException.Message}");
      }
    }

    if (syntaxTrees.Count == 0)
    {
      Log.LogMessage(MessageImportance.Low, "TimeWarp.Nuru.Build: No syntax trees parsed");
      GeneratedFiles = [];
      return true;
    }

    List<MetadataReference> references = [];
    foreach (ITaskItem referenceTaskItem in References)
    {
      string refPath = referenceTaskItem.ItemSpec;
      if (File.Exists(refPath))
      {
        try
        {
          references.Add(MetadataReference.CreateFromFile(refPath));
        }
        catch (Exception exception) when (exception is IOException or BadImageFormatException)
        {
          Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Failed to load reference {refPath}: {exception.Message}");
        }
      }
    }

    CSharpCompilation cSharpCompilation = CSharpCompilation.Create(
      "NuruJsonContextAnalysis",
      syntaxTrees,
      references,
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    HashSet<string> jsonTypes = [];
    HashSet<string> jsonMemberTypes = [];
    CancellationToken cancellationToken = CancellationToken.None;

    foreach (SyntaxTree parsedSyntaxTree in syntaxTrees)
    {
      SemanticModel semanticModel = cSharpCompilation.GetSemanticModel(parsedSyntaxTree);
      CompilationUnitSyntax rootCompilationUnitSyntax = parsedSyntaxTree.GetCompilationUnitRoot(cancellationToken);

      ExtractFromDelegateRoutes(rootCompilationUnitSyntax, semanticModel, jsonTypes, jsonMemberTypes, cancellationToken);

      ExtractFromEndpoints(rootCompilationUnitSyntax, semanticModel, jsonTypes, jsonMemberTypes, cancellationToken);
    }

    ExtractFromReferencedEndpoints(cSharpCompilation, syntaxTrees, jsonTypes, jsonMemberTypes, cancellationToken);

    if (jsonTypes.Count == 0 && jsonMemberTypes.Count == 0)
    {
      Log.LogMessage(MessageImportance.Normal, "TimeWarp.Nuru.Build: No user-defined types need JSON serialization");
      GeneratedFiles = [];
      return true;
    }

    string content = GenerateContextFile(
      JsonContextTypeNames.Assign(cSharpCompilation, jsonTypes),
      JsonContextTypeNames.Assign(cSharpCompilation, jsonMemberTypes));

    string? directory = Path.GetDirectoryName(outputFile);
    if (!string.IsNullOrEmpty(directory))
    {
      Directory.CreateDirectory(directory);
    }

    if (!File.Exists(outputFile) || File.ReadAllText(outputFile) != content)
      File.WriteAllText(outputFile, content);

    GeneratedFiles = [new Microsoft.Build.Utilities.TaskItem(outputFile)];
    Log.LogMessage(MessageImportance.Normal,
      $"TimeWarp.Nuru.Build: Generated {outputFile} with {jsonTypes.Count} type(s): {string.Join(", ", jsonTypes)}");

    return true;
  }

  private static string GenerateContextFile(
    IReadOnlyList<JsonContextRegistration> types,
    IReadOnlyList<JsonContextRegistration> jsonMemberTypes)
  {
    StringBuilder stringBuilder = new();

    stringBuilder.AppendLine("// <auto-generated/>");
    stringBuilder.AppendLine("// Generated by TimeWarp.Nuru.Build for AOT-compatible JSON serialization");
    stringBuilder.AppendLine("#pragma warning disable");
    stringBuilder.AppendLine("#nullable enable");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("namespace TimeWarp.Nuru.Generated;");
    stringBuilder.AppendLine();

    if (types.Count > 0)
    {
      AppendRegistrations(stringBuilder, types);

      stringBuilder.AppendLine("[global::System.Text.Json.Serialization.JsonSourceGenerationOptions(");
      stringBuilder.AppendLine("  PropertyNamingPolicy = global::System.Text.Json.Serialization.JsonKnownNamingPolicy.CamelCase)]");
      stringBuilder.AppendLine("internal partial class NuruUserTypesJsonContext");
      stringBuilder.AppendLine("  : global::System.Text.Json.Serialization.JsonSerializerContext;");
      stringBuilder.AppendLine();
    }

    if (jsonMemberTypes.Count > 0)
    {
      AppendRegistrations(stringBuilder, jsonMemberTypes);

      stringBuilder.AppendLine("[global::System.Text.Json.Serialization.JsonSourceGenerationOptions(");
      stringBuilder.AppendLine("  PropertyNameCaseInsensitive = true)]");
      stringBuilder.AppendLine("internal partial class NuruJsonMemberContext");
      stringBuilder.AppendLine("  : global::System.Text.Json.Serialization.JsonSerializerContext;");
    }

    return stringBuilder.ToString();
  }

  private static void AppendRegistrations(StringBuilder stringBuilder, IReadOnlyList<JsonContextRegistration> registrations)
  {
    foreach (JsonContextRegistration jsonContextRegistration in registrations)
    {
      string fullTypeName = EnsureGlobalPrefix(jsonContextRegistration.TypeName);
      string propertyName = jsonContextRegistration.TypeInfoPropertyName is string name
        ? $", TypeInfoPropertyName = \"{name}\""
        : "";
      stringBuilder.AppendLine($"[global::System.Text.Json.Serialization.JsonSerializable(typeof({fullTypeName}){propertyName})]");
    }
  }

  private static string EnsureGlobalPrefix(string typeName)
  {
    if (typeName.StartsWith("global::", StringComparison.Ordinal))
      return typeName;

    if (typeName.Contains('.'))
      return $"global::{typeName}";

    return typeName;
  }
}
