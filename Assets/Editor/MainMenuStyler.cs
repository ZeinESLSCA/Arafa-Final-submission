using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Adds the menu item: Tools > Rocket > Style Main Menu
// Open the MainMenu scene, click it, then press Ctrl+S. Ctrl+Z undoes it.
public static class MainMenuStyler
{
    const string BackgroundPath = "Assets/Sprites/MenuBackground.png";

    static readonly Color Accent     = new Color(0.435f, 0.827f, 1f);     // #6FD3FF
    static readonly Color AccentDark = new Color(0.227f, 0.561f, 0.8f);   // #3A8FCC
    static readonly Color DarkText   = new Color(0.043f, 0.055f, 0.11f);  // #0B0E1C

    [MenuItem("Tools/Rocket/Style Main Menu")]
    static void Style()
    {
        var canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Style Main Menu", "No Canvas found. Open the MainMenu scene first.", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Style Main Menu");
        int undoGroup = Undo.GetCurrentGroup();
        Transform root = canvas.transform;

        // 1. Background: full screen, space picture
        var bg = root.Find("Background");
        if (bg != null)
        {
            var img = bg.GetComponent<Image>();
            Undo.RecordObject(img, "bg");
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
            if (sprite != null) img.sprite = sprite;
            else Debug.LogWarning("MenuBackground.png is not imported as a Sprite yet. Select it, set Texture Type = Sprite (2D and UI), Apply, then run this again.");
            img.color = Color.white;
            img.preserveAspect = false;
            var rt = bg.GetComponent<RectTransform>();
            Undo.RecordObject(rt, "bg rt");
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            bg.SetAsFirstSibling();
        }

        // 2. Centered panel with a vertical layout
        var panel = root.Find("MenuPanel");
        if (panel == null)
        {
            var go = new GameObject("MenuPanel", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "panel");
            go.transform.SetParent(root, false);
            panel = go.transform;
        }
        var prt = panel.GetComponent<RectTransform>();
        Undo.RecordObject(prt, "panel rt");
        prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0.5f);
        prt.anchoredPosition = Vector2.zero;
        prt.sizeDelta = new Vector2(1000, 600);

        var layout = panel.GetComponent<VerticalLayoutGroup>();
        if (layout == null) layout = Undo.AddComponent<VerticalLayoutGroup>(panel.gameObject);
        Undo.RecordObject(layout, "layout");
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 40;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        // 3. Title
        var title = root.Find("Title") ?? panel.Find("Title");
        if (title != null)
        {
            Undo.SetTransformParent(title, panel, "title");
            title.SetSiblingIndex(0);
            Undo.RecordObject(title.GetComponent<RectTransform>(), "title rt");
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(1000, 160);
            var tmp = title.GetComponent<TextMeshProUGUI>();
            if (tmp != null)
            {
                Undo.RecordObject(tmp, "title text");
                tmp.text = tmp.text.ToUpper();
                tmp.fontSize = 110;
                tmp.fontStyle = FontStyles.Bold;
                tmp.characterSpacing = 8;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.white;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        // 4. Buttons
        StyleButton(root, panel, "StartButton", 1, primary: true);
        StyleButton(root, panel, "Quit Game", 2, primary: false);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Debug.Log("Main menu styled. Press Ctrl+S to save the scene.");
    }

    static void StyleButton(Transform root, Transform panel, string name, int index, bool primary)
    {
        var t = root.Find(name) ?? panel.Find(name);
        if (t == null) { Debug.LogWarning("Button not found: " + name); return; }

        Undo.SetTransformParent(t, panel, name);
        t.SetSiblingIndex(index);
        var rt = t.GetComponent<RectTransform>();
        Undo.RecordObject(rt, name);
        rt.sizeDelta = new Vector2(380, 90);

        var img = t.GetComponent<Image>();
        Undo.RecordObject(img, name);
        img.color = primary ? Accent : new Color(1f, 1f, 1f, 0.12f);

        var button = t.GetComponent<Button>();
        Undo.RecordObject(button, name);
        var c = button.colors;
        c.normalColor = Color.white;
        c.highlightedColor = primary ? new Color(0.85f, 0.95f, 1f) : Accent;
        c.selectedColor = c.highlightedColor;
        c.pressedColor = AccentDark;
        c.fadeDuration = 0.15f;
        button.colors = c;

        var tmp = t.GetComponentInChildren<TextMeshProUGUI>();
        if (tmp != null)
        {
            Undo.RecordObject(tmp, name);
            tmp.text = tmp.text.ToUpper();
            tmp.fontSize = 44;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 4;
            tmp.color = primary ? DarkText : Color.white;
        }

        if (t.GetComponent<ButtonHoverEffect>() == null)
            Undo.AddComponent<ButtonHoverEffect>(t.gameObject);
    }
}
