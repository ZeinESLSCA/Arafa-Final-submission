using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Adds the menu item: Tools > Rocket > Build Game Scenes
// Creates MainMenu, Level 1 and Level 2 in Assets/Scenes and puts them in Build Settings.
// Running it again rebuilds (overwrites) those three scenes.
public static class RocketGameBuilder
{
    const string ScenesDir = "Assets/Scenes";
    const string GdtvDir = "Assets/GameDevTV Assets/";
    const string AudioDir = "Assets/Audio/";
    const string ParticlesMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";
    static readonly string[] ParticlePrefabs =
    {
        "Assets/Prefabs/Rocket Jet Particles.prefab",
        "Assets/Prefabs/Side Thruster Particles.prefab",
        "Assets/Prefabs/Success Particles.prefab",
        "Assets/Prefabs/Explosion Particles.prefab",
    };

    [MenuItem("Tools/Rocket/Build Game Scenes")]
    static void Build() => Run(interactive: true);

    // Same as the menu item but with no popups (popups block automation). Saves open scenes first.
    // Returns a status line.
    public static string BuildSilently() => Run(interactive: false);

    static string Run(bool interactive)
    {
        // The menus use TextMeshPro, which needs its essential resources imported once.
        if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
        {
            AssetDatabase.ImportPackage(FileUtil.GetPhysicalPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage"), false);
            const string again = "Imported the TextMeshPro essentials first. Run the builder once more.";
            if (interactive) EditorUtility.DisplayDialog("Build Game Scenes", again, "OK");
            return again;
        }
        if (interactive ? !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() : !EditorSceneManager.SaveOpenScenes())
            return "Cancelled: open scenes were not saved.";

        AddTag("Friendly");
        FixParticleMaterials();
        Directory.CreateDirectory(ScenesDir);

        string[] scenes = { BuildMainMenu(), BuildLevel(1), BuildLevel(2) };
        EditorBuildSettings.scenes = scenes.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();

        EditorSceneManager.OpenScene(scenes[1]);
        const string done = "Done! Created MainMenu, Level 1 and Level 2 and added them to Build Settings.";
        if (interactive)
            EditorUtility.DisplayDialog("Build Game Scenes",
                done + "\n\nOpen MainMenu and press Play.\nSpace = thrust, A/D or arrows = rotate, Esc = pause.", "OK");
        return done;
    }

    // ---------- main menu ----------

    static string BuildMainMenu()
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.04f, 0.11f);

        var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var menu = canvasGO.AddComponent<MainMenu>();

        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        var bg = UIObject("Background", canvasGO.transform);
        bg.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.18f);

        var title = UIObject("Title", canvasGO.transform).AddComponent<TextMeshProUGUI>();
        title.text = "Rocket Game";

        MenuButton(canvasGO.transform, "StartButton", "Start Game", menu.StartGame);
        MenuButton(canvasGO.transform, "Quit Game", "Quit Game", menu.QuitGame);

        // The styler only uses the background once it is imported as a Sprite.
        var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Sprites/MenuBackground.png");
        if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }

        // Lays it out: full-screen background, centered panel, styled buttons (adds ButtonHoverEffect).
        EditorApplication.ExecuteMenuItem("Tools/Rocket/Style Main Menu");

        // ButtonHoverEffect plays its sound through an AudioSource on a parent.
        canvasGO.AddComponent<AudioSource>().playOnAwake = false;
        foreach (var hover in canvasGO.GetComponentsInChildren<ButtonHoverEffect>())
        {
            var hs = new SerializedObject(hover);
            hs.FindProperty("hoverSFX").objectReferenceValue = Load<AudioClip>(AudioDir + "ButtonHover.wav");
            hs.ApplyModifiedPropertiesWithoutUndo();
        }
        return Save("MainMenu");
    }

    static void MenuButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction onClick)
    {
        var go = UIObject(name, parent);
        go.AddComponent<Image>();
        var button = go.AddComponent<Button>();
        UnityEventTools.AddPersistentListener(button.onClick, onClick);

        var text = UIObject("Text", go.transform).AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.alignment = TextAlignmentOptions.Center;
        var rt = text.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static GameObject UIObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    // ---------- levels ----------

    static string BuildLevel(int number)
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Side-on view that follows the rocket.
        var cam = Camera.main;
        cam.transform.SetPositionAndRotation(new Vector3(-22, 3.55f, -22), Quaternion.identity);
        cam.fieldOfView = 50;
        cam.gameObject.AddComponent<CameraFollow>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.35f, 0.5f, 0.68f);

        var grey = Load<Material>(GdtvDir + "Materials and Textures/Grey.mat");
        var green = Load<Material>(GdtvDir + "Materials and Textures/GameDev.tv Green.mat");
        var blue = Load<Material>(GdtvDir + "Materials and Textures/Rocket Blue.mat");

        Block("Ground", new Vector3(0, -1, 0), new Vector3(64, 2, 6), grey);
        Block("Ceiling", new Vector3(0, 22, 0), new Vector3(64, 2, 6), grey);
        Block("Launch Pad", new Vector3(-22, 0.25f, 0), new Vector3(5, 0.5f, 5), green).tag = "Friendly";
        Block("Landing Pad", new Vector3(22, 0.25f, 0), new Vector3(5, 0.5f, 5), blue).tag = "Finish";

        BuildRocket(new Vector3(-22, 0.55f, 0));

        var obstacles = new GameObject("Obstacles").transform;
        if (number == 1)
        {
            // Pillars to weave between, and one gate that slides up and down.
            Block("Rock Pillar", new Vector3(-12, 4, 0), new Vector3(2.5f, 8, 3), grey, obstacles);
            Block("Hanging Rock", new Vector3(-4, 15.5f, 0), new Vector3(2.5f, 11, 3), grey, obstacles);
            Moving(Block("Moving Gate", new Vector3(4, 3, 0), new Vector3(2.5f, 6, 3), grey, obstacles), new Vector3(0, 9, 0), 0.25f);
            Block("Tall Pillar", new Vector3(13, 5, 0), new Vector3(2.5f, 10, 3), grey, obstacles);
        }
        else
        {
            // A pillar, a field of falling rocks to dodge, then a sliding ceiling block.
            Block("Rock Pillar", new Vector3(-13, 3, 0), new Vector3(2.5f, 6, 3), grey, obstacles);

            var dodger = new GameObject("Falling Rocks (Dodger)").AddComponent<Dodger>();
            dodger.transform.SetParent(obstacles);
            dodger.transform.position = new Vector3(0, 20, 0);
            var so = new SerializedObject(dodger);
            so.FindProperty("rockModel").objectReferenceValue = Load<GameObject>(GdtvDir + "Models/Rock_Small_Env_05.fbx");
            so.FindProperty("minX").floatValue = -7;
            so.FindProperty("maxX").floatValue = 7;
            so.FindProperty("spawnInterval").floatValue = 1.2f;
            so.ApplyModifiedPropertiesWithoutUndo();

            Moving(Block("Sliding Block", new Vector3(13, 17, 0), new Vector3(3, 8, 3), grey, obstacles), new Vector3(0, -9, 0), 0.3f);
        }

        return Save("Level " + number);
    }

    static void BuildRocket(Vector3 spawn)
    {
        var root = new GameObject("PlayerRocket");

        // Model, scaled to ~2.5 units tall and sitting on the root's origin.
        var pod = Load<GameObject>(GdtvDir + "Prefabs/Rick's Weird Space Pod.prefab");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(pod, root.transform);
        Bounds b = WorldBounds(model);
        model.transform.localScale *= 2.5f / b.size.y;
        b = WorldBounds(model);
        model.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
        b = WorldBounds(model);

        var box = root.AddComponent<BoxCollider>();
        box.center = b.center;
        box.size = b.size;

        var rb = root.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        root.AddComponent<AudioSource>().playOnAwake = false;

        // Particles: jet points down, side thrusters point sideways.
        float halfW = b.extents.x;
        var jet = Particles(root, ParticlePrefabs[0], "Rocket Jet Particles", new Vector3(0, 0.1f, 0), new Vector3(90, 0, 0));
        var left = Particles(root, ParticlePrefabs[1], "Left Thruster Particles", new Vector3(-halfW, b.size.y * 0.75f, 0), new Vector3(0, -90, 0));
        var right = Particles(root, ParticlePrefabs[1], "Right Thruster Particles", new Vector3(halfW, b.size.y * 0.75f, 0), new Vector3(0, 90, 0));
        var success = Particles(root, ParticlePrefabs[2], "Success Particles", b.center, new Vector3(-90, 0, 0));
        var explosion = Particles(root, ParticlePrefabs[3], "Explosion Particles", b.center, Vector3.zero);

        // Movement: the InputActions are set by reflection (they are plain serialized fields).
        var movement = root.AddComponent<Movement>();
        var thrust = new InputAction("Thrust", InputActionType.Button, "<Keyboard>/space");
        thrust.AddBinding("<Gamepad>/buttonSouth");
        var rotation = new InputAction("Rotation", InputActionType.Value);
        // +1 = rotate left, -1 = rotate right (same convention as MobileControls).
        rotation.AddCompositeBinding("1DAxis").With("Positive", "<Keyboard>/leftArrow").With("Negative", "<Keyboard>/rightArrow");
        rotation.AddCompositeBinding("1DAxis").With("Positive", "<Keyboard>/a").With("Negative", "<Keyboard>/d");
        rotation.AddBinding("<Gamepad>/leftStick/x").WithProcessor("invert");
        SetField(movement, "thrust", thrust);
        SetField(movement, "rotation", rotation);

        var ms = new SerializedObject(movement);
        ms.FindProperty("thrustStrength").floatValue = 1000f;   // 100 is too weak to lift off against gravity
        ms.FindProperty("rotationStrength").floatValue = 100f;
        ms.FindProperty("mainEngineParticles").objectReferenceValue = jet;
        ms.FindProperty("leftThrustParticles").objectReferenceValue = left;
        ms.FindProperty("rightThrustParticles").objectReferenceValue = right;
        ms.FindProperty("mainEngineSFX").objectReferenceValue = Load<AudioClip>(AudioDir + "Engine.wav");
        ms.ApplyModifiedPropertiesWithoutUndo();

        var collision = root.AddComponent<CollisionHandler>();
        var cs = new SerializedObject(collision);
        cs.FindProperty("successSFX").objectReferenceValue = Load<AudioClip>(AudioDir + "Success.wav");
        cs.FindProperty("crashSFX").objectReferenceValue = Load<AudioClip>(AudioDir + "Crash.wav");
        cs.FindProperty("successParticles").objectReferenceValue = success;
        cs.FindProperty("crashParticles").objectReferenceValue = explosion;
        cs.ApplyModifiedPropertiesWithoutUndo();

        root.transform.position = spawn;
    }

    // ---------- helpers ----------

    static GameObject Block(string name, Vector3 position, Vector3 size, Material material, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.position = position;
        go.transform.localScale = size;
        if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    static void Moving(GameObject go, Vector3 movement, float speed)
    {
        var so = new SerializedObject(go.AddComponent<Oscillator>());
        so.FindProperty("movementVector").vector3Value = movement;
        so.FindProperty("speed").floatValue = speed;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static ParticleSystem Particles(GameObject root, string prefabPath, string name, Vector3 localPos, Vector3 localEuler)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(prefabPath), root.transform);
        go.name = name;
        go.transform.SetLocalPositionAndRotation(localPos, Quaternion.Euler(localEuler));
        return go.GetComponent<ParticleSystem>();
    }

    static Bounds WorldBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        Bounds b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    static void SetField(object target, string field, object value)
    {
        target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        EditorUtility.SetDirty((Object)target);
    }

    // The particle prefabs use the built-in particle material, which shows pink in URP.
    static void FixParticleMaterials()
    {
        var mat = Load<Material>(ParticlesMaterial);
        if (mat == null) return;
        foreach (var path in ParticlePrefabs)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            foreach (var r in root.GetComponentsInChildren<ParticleSystemRenderer>()) r.sharedMaterial = mat;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void AddTag(string tag)
    {
        var manager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = manager.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
        }
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        manager.ApplyModifiedPropertiesWithoutUndo();
    }

    static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) Debug.LogWarning("Rocket builder: missing asset " + path);
        return asset;
    }

    static string Save(string sceneName)
    {
        string path = ScenesDir + "/" + sceneName + ".unity";
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), path);
        return path;
    }
}
