#region Purpose
// Resolves a key binding profile instance from its name (Default, Emacs, Vi, VSCode).
#endregion

#region Design
// Profile names are case-sensitive. An unknown name throws ArgumentException listing the valid names.
#endregion

namespace TimeWarp.Nuru;

internal static class KeyBindingProfileFactory
{
  public static IKeyBindingProfile GetProfile(string profileName)
  {
    return profileName switch
    {
      "Default" => new DefaultKeyBindingProfile(),
      "Emacs" => new EmacsKeyBindingProfile(),
      "Vi" => new ViKeyBindingProfile(),
      "VSCode" => new VSCodeKeyBindingProfile(),
      _ => throw new ArgumentException($"Unknown key binding profile: '{profileName}'. Valid profiles are: Default, Emacs, Vi, VSCode.", nameof(profileName))
    };
  }
}
