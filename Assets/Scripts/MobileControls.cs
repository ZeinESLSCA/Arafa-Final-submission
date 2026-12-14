using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// On-screen touch controls for phones and tablets:
//   bottom-left  : rotate left / rotate right
//   bottom-right : THRUST
//   top-right    : pause
// Created automatically in every level (not the main menu) when running on a mobile device.
// Set ForceShowInEditor to true to test them on PC.
public class MobileControls : MonoBehaviour
{
    // Read by Movement.cs
    public static bool ThrustHeld { get; private set; }
    public static float Rotation { get; private set; }   // +1 = left, -1 = right (same as the arrow keys)

    // Set to true to see the touch buttons when testing in the Unity Editor on PC.
    static bool ForceShowInEditor = false;

    const int MainMenuSceneIndex = 0;

    bool leftHeld;
    bool rightHeld;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += (scene, mode) => CreateIfNeeded(scene);
        CreateIfNeeded(SceneManager.GetActiveScene());
    }

    static void CreateIfNeeded(Scene scene)
    {
        ThrustHeld = false;
        Rotation = 0f;

        bool show = Application.isMobilePlatform || (Application.isEditor && ForceShowInEditor);
        if (!show) return;
        if (scene.buildIndex == MainMenuSceneIndex) return;
        if (FindAnyObjectByType<MobileControls>() != null) return;

        new GameObject("MobileControls").AddComponent<MobileControls>();
    }

    void Awake()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;   // phone screen stays on while playing

        // PauseMenu creates the EventSystem; make sure it exists first.
        if (EventSystem.current == null && FindAnyObjectByType<PauseMenu>() == null)
        {
            new GameObject("PauseMenu").AddComponent<PauseMenu>();
        }
        BuildUI();
    }

    void Update()
    {
        Rotation = (leftHeld ? 1f : 0f) + (rightHeld ? -1f : 0f);
    }

    void OnDisable()
    {
        ThrustHeld = false;
        Rotation = 0f;
    }

    // ---------- UI ----------

    void BuildUI()
    {
        var canvasGO = new GameObject("TouchCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;   // below the pause menu (100)
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;   // phones vary in width; keep button size based on height

        // Keep buttons inside the phone's safe area (away from notches / rounded corners).
        var safe = new GameObject("SafeArea", typeof(RectTransform));
        safe.transform.SetParent(canvasGO.transform, false);
        safe.AddComponent<SafeArea>();

        var root = safe.transform;
        CreateHoldButton(root, "<", new Vector2(0, 0), new Vector2(110, 110), new Vector2(230, 230), v => leftHeld = v);
        CreateHoldButton(root, ">", new Vector2(0, 0), new Vector2(380, 110), new Vector2(230, 230), v => rightHeld = v);
        CreateHoldButton(root, "THRUST", new Vector2(1, 0), new Vector2(-110, 110), new Vector2(300, 300), v => ThrustHeld = v);

        var pause = CreateHoldButton(root, "II", new Vector2(1, 1), new Vector2(-60, -60), new Vector2(120, 120), null);
        pause.onDown = () =>
        {
            var menu = FindAnyObjectByType<PauseMenu>();
            if (menu != null && !PauseMenu.IsPaused) menu.Pause();
        };
    }

    TouchButton CreateHoldButton(Transform parent, string label, Vector2 anchor, Vector2 offset, Vector2 size,
                                 System.Action<bool> onHeldChanged)
    {
        var go = new GameObject(label + " Button", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = offset;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.18f);

        var text = new GameObject("Text", typeof(RectTransform)).AddComponent<TMPro.TextMeshProUGUI>();
        text.transform.SetParent(go.transform, false);
        var trt = text.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
        text.text = label;
        text.fontSize = label.Length > 2 ? 48 : 80;
        text.fontStyle = TMPro.FontStyles.Bold;
        text.alignment = TMPro.TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;

        var button = go.AddComponent<TouchButton>();
        button.onHeldChanged = onHeldChanged;
        return button;
    }
}

// A button that reports "held down" while a finger is on it (normal UI Buttons only report clicks).
public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public System.Action<bool> onHeldChanged;
    public System.Action onDown;

    static readonly Color Idle    = new Color(1f, 1f, 1f, 0.18f);
    static readonly Color Pressed = new Color(0.435f, 0.827f, 1f, 0.55f);   // cyan, like the menus

    Image image;

    void Awake() => image = GetComponent<Image>();

    public void OnPointerDown(PointerEventData e)
    {
        image.color = Pressed;
        onHeldChanged?.Invoke(true);
        onDown?.Invoke();
    }

    public void OnPointerUp(PointerEventData e) => Release();
    public void OnPointerExit(PointerEventData e) => Release();   // finger slid off the button

    void OnDisable() => Release();

    void Release()
    {
        if (image != null) image.color = Idle;
        onHeldChanged?.Invoke(false);
    }
}

// Shrinks its RectTransform to Screen.safeArea so buttons avoid notches and rounded corners.
public class SafeArea : MonoBehaviour
{
    Rect applied;

    void Awake() => Apply();
    void Update() { if (Screen.safeArea != applied) Apply(); }

    void Apply()
    {
        applied = Screen.safeArea;
        var rt = GetComponent<RectTransform>();
        Vector2 min = applied.position;
        Vector2 max = applied.position + applied.size;
        min.x /= Screen.width;  min.y /= Screen.height;
        max.x /= Screen.width;  max.y /= Screen.height;
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
