using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// Adds the menu item: Tools > Rocket > Setup Mobile Settings
// Sets landscape orientation, app name/ID and Android options needed for a phone build.
public static class MobileSetup
{
    [MenuItem("Tools/Rocket/Setup Mobile Settings")]
    static void Setup()
    {
        // Landscape only (the game is wide, like the PC version)
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        // App name and unique ID (change "rocketgame" if you publish to the store)
        PlayerSettings.productName = "Rocket Game";
        PlayerSettings.companyName = "MyStudio";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.mystudio.rocketgame");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.mystudio.rocketgame");

        // Android: 64-bit (required by Google Play)
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        // Full screen (hide the phone status bar)
        PlayerSettings.Android.startInFullscreen = true;

        AssetDatabase.SaveAssets();
        Debug.Log("Mobile settings applied: landscape, app ID com.mystudio.rocketgame, IL2CPP + ARM64.");
        EditorUtility.DisplayDialog("Mobile Setup",
            "Done!\n\nLandscape orientation, app name \"Rocket Game\", app ID com.mystudio.rocketgame, IL2CPP + ARM64.",
            "OK");
    }
}
