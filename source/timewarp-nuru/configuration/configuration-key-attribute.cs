#region Purpose
// Attribute that overrides the configuration section key an options class binds to.
#endregion

#region Design
// Read at compile time by the handler extractor when a handler takes IOptions<T>: it matches the
// attribute on T by simple name. The key is the generator-emitted configuration section
// lookup, so there is no runtime reflection for the binding. Without the attribute the section
// is derived from the type name by stripping a trailing "Options". The key belongs
// to the options type that carries it.
// - The key may be simple ("Database") or hierarchical with colons ("MyApp:Settings:Database").
// - Default convention: a trailing "Options" is stripped (DatabaseOptions binds "Database");
//   otherwise the class name is the section key. The attribute is class-only and not repeatable.
#endregion

namespace TimeWarp.Nuru;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class ConfigurationKeyAttribute : Attribute
{
  public ConfigurationKeyAttribute(string key)
  {
    Key = key;
  }

  public string Key { get; }
}
