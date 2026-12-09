#region Purpose
// MSBuild task that generates a JsonSerializerContext for user-defined return types before CoreCompile.
// Uses the same IR infrastructure as the source generator (DslInterpreter, EndpointExtractor) to extract
// return types from BOTH delegate routes AND endpoints.
#endregion

#region Design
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

  [Output]
  public ITaskItem[] GeneratedFiles { get; set; } = [];

  public override bool Execute()
  {
    try
    {
      return ExecuteCore();
    }
    catch (Exception ex)
    {
      Log.LogError($"TimeWarp.Nuru.Build: Failed to generate JSON context: {ex.GetType().Name}: {ex.Message}");
      Log.LogMessage(MessageImportance.High, $"TimeWarp.Nuru.Build: Stack trace: {ex.StackTrace}");
      GeneratedFiles = [];
      return false;
    }
  }

  private bool ExecuteCore()
  {
    if (SourceFiles.Length == 0)
    {
      Log.LogMessage(MessageImportance.Low, "TimeWarp.Nuru.Build: No source files to analyze");
      GeneratedFiles = [];
      return true;
    }

    List<SyntaxTree> syntaxTrees = [];
    foreach (ITaskItem sourceFile in SourceFiles)
    {
      string filePath = sourceFile.ItemSpec;
      if (!File.Exists(filePath))
        continue;

      try
      {
        string sourceText = File.ReadAllText(filePath);
        SyntaxTree tree = CSharpSyntaxTree.ParseText(sourceText, path: filePath);
        syntaxTrees.Add(tree);
      }
      catch (Exception ex)
      {
        Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Failed to parse {filePath}: {ex.Message}");
      }
    }

    if (syntaxTrees.Count == 0)
    {
      Log.LogMessage(MessageImportance.Low, "TimeWarp.Nuru.Build: No syntax trees parsed");
      GeneratedFiles = [];
      return true;
    }

    List<MetadataReference> references = [];
    foreach (ITaskItem reference in References)
    {
      string refPath = reference.ItemSpec;
      if (File.Exists(refPath))
      {
        try
        {
          references.Add(MetadataReference.CreateFromFile(refPath));
        }
        catch (Exception ex)
        {
          Log.LogMessage(MessageImportance.Low, $"TimeWarp.Nuru.Build: Failed to load reference {refPath}: {ex.Message}");
        }
      }
    }

    CSharpCompilation compilation = CSharpCompilation.Create(
      "NuruJsonContextAnalysis",
      syntaxTrees,
      references,
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    HashSet<string> jsonTypes = [];
    HashSet<string> jsonMemberTypes = [];
    CancellationToken cancellationToken = CancellationToken.None;

    foreach (SyntaxTree tree in syntaxTrees)
    {
      SemanticModel semanticModel = compilation.GetSemanticModel(tree);
      CompilationUnitSyntax root = tree.GetCompilationUnitRoot(cancellationToken);

      ExtractFromDelegateRoutes(root, semanticModel, jsonTypes, jsonMemberTypes, cancellationToken);

      ExtractFromEndpoints(root, semanticModel, jsonTypes, jsonMemberTypes, cancellationToken);
    }

    ExtractFromReferencedEndpoints(compilation, syntaxTrees, jsonTypes, jsonMemberTypes, cancellationToken);

    if (jsonTypes.Count == 0 && jsonMemberTypes.Count == 0)
    {
      Log.LogMessage(MessageImportance.Normal, "TimeWarp.Nuru.Build: No user-defined types need JSON serialization");
      GeneratedFiles = [];
      return true;
    }

    string outputFile = Path.Combine(IntermediateOutputPath, "NuruUserTypesJsonContext.g.cs");
    string content = GenerateContextFile(
      JsonContextTypeNames.Assign(compilation, jsonTypes),
      JsonContextTypeNames.Assign(compilation, jsonMemberTypes));

    string? directory = Path.GetDirectoryName(outputFile);
    if (!string.IsNullOrEmpty(directory))
    {
      Directory.CreateDirectory(directory);
    }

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
    StringBuilder sb = new();

    sb.AppendLine("// <auto-generated/>");
    sb.AppendLine("// Generated by TimeWarp.Nuru.Build for AOT-compatible JSON serialization");
    sb.AppendLine("#pragma warning disable");
    sb.AppendLine("#nullable enable");
    sb.AppendLine();
    sb.AppendLine("namespace TimeWarp.Nuru.Generated;");
    sb.AppendLine();

    if (types.Count > 0)
    {
      AppendRegistrations(sb, types);

      sb.AppendLine("[global::System.Text.Json.Serialization.JsonSourceGenerationOptions(");
      sb.AppendLine("  PropertyNamingPolicy = global::System.Text.Json.Serialization.JsonKnownNamingPolicy.CamelCase)]");
      sb.AppendLine("internal partial class NuruUserTypesJsonContext");
      sb.AppendLine("  : global::System.Text.Json.Serialization.JsonSerializerContext;");
      sb.AppendLine();
    }

    if (jsonMemberTypes.Count > 0)
    {
      AppendRegistrations(sb, jsonMemberTypes);

      sb.AppendLine("[global::System.Text.Json.Serialization.JsonSourceGenerationOptions(");
      sb.AppendLine("  PropertyNameCaseInsensitive = true)]");
      sb.AppendLine("internal partial class NuruJsonMemberContext");
      sb.AppendLine("  : global::System.Text.Json.Serialization.JsonSerializerContext;");
    }

    return sb.ToString();
  }

  private static void AppendRegistrations(StringBuilder sb, IReadOnlyList<JsonContextRegistration> registrations)
  {
    foreach (JsonContextRegistration registration in registrations)
    {
      string fullTypeName = EnsureGlobalPrefix(registration.TypeName);
      string propertyName = registration.TypeInfoPropertyName is string name
        ? $", TypeInfoPropertyName = \"{name}\""
        : "";
      sb.AppendLine($"[global::System.Text.Json.Serialization.JsonSerializable(typeof({fullTypeName}){propertyName})]");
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
