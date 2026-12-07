using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Points the Android app icon at the pictures in Assets/Branding. Run it from the menu
/// (Kraine Arcade / Apply App Icon) after changing them; the result is saved in ProjectSettings.
/// The pictures come from docs/branding/make_icon.py.
/// </summary>
public static class AppIconSetup
{
    private const string Folder = "Assets/Branding/";

    [MenuItem("Kraine Arcade/Apply App Icon")]
    public static void Apply()
    {
        var background = Load("icon-background.png");
        var foreground = Load("icon-foreground.png");
        var legacy = Load("icon-legacy.png");

        // The default icon, used wherever there is no more specific one.
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { legacy }, IconKind.Any);

        // Android icons are two layers, the background and the picture in front of it. Unity makes the
        // older square and round versions from them.
        foreach (var kind in PlayerSettings.GetSupportedIconKindsForPlatform(BuildTargetGroup.Android))
        {
            Debug.Log("Android icon kind: " + kind + " (" + kind.GetType().Name + ")");
            if (kind.ToString().Contains("Adaptive")) Fill(kind, background, foreground);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("App icon applied.");
    }

    private static Texture2D Load(string name)
    {
        var path = Folder + name;
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture == null) throw new System.Exception("Missing " + path);
        return texture;
    }

    // Every size gets the same picture; Unity scales it down.
    private static void Fill(PlatformIconKind kind, Texture2D first, Texture2D second)
    {
        var icons = PlayerSettings.GetPlatformIcons(BuildTargetGroup.Android, kind);
        foreach (var icon in icons)
        {
            icon.SetTexture(first, 0);
            if (second != null && icon.maxLayerCount > 1) icon.SetTexture(second, 1);
        }
        PlayerSettings.SetPlatformIcons(BuildTargetGroup.Android, kind, icons);
    }
}
