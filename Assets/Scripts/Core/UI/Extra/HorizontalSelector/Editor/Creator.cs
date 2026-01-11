using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Ninja.Core.UI.Extra.HorizontalSelector;

public static class HorizontalSelectorCreator
{
    [MenuItem("GameObject/UI/Horizontal Selector", false, 2050)]
    public static void CreateHorizontalSelector(MenuCommand menuCommand)
    {
        var root = new GameObject("HorizontalSelector", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(root, "Create Horizontal Selector");
        GameObjectUtility.SetParentAndAlign(root, menuCommand.context as GameObject);

        var _selector = root.AddComponent<HorizontalSelector>();

        var rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(300, 40);

        // Layout
        var layout = root.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childForceExpandWidth = false;
        layout.spacing = 10;

        root.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        // Left Button
        var left = CreateButton("Left", "<");
        left.transform.SetParent(root.transform, false);
        _selector.SetLeftButton(left.GetComponent<Button>());

        // Text
        var textGO = new GameObject("Value", typeof(RectTransform));
        textGO.transform.SetParent(root.transform, false);

        var text = textGO.AddComponent<TextMeshProUGUI>();
        text.text = "Option";
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 20;

        textGO.GetComponent<RectTransform>().sizeDelta = new Vector2(120, 40);
        _selector.SetTextComponent(text);

        // Right Button
        var right = CreateButton("Right", ">");
        right.transform.SetParent(root.transform, false);
        _selector.SetRightButton(right.GetComponent<Button>());

        // Optional: auto-select in hierarchy
        Selection.activeGameObject = root;
    }

    private static GameObject CreateButton(string name, string label, HorizontalSelector selector = null)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var button = go.AddComponent<Button>();

        var textGO = new GameObject("Text", typeof(RectTransform));
        textGO.transform.SetParent(go.transform, false);

        var text = textGO.AddComponent<TextMeshProUGUI>();
        button.targetGraphic = text;
        text.text = label;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 20;

        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(30, 30);

        textGO.GetComponent<RectTransform>().anchorMin = Vector2.zero;
        textGO.GetComponent<RectTransform>().anchorMax = Vector2.one;
        textGO.GetComponent<RectTransform>().offsetMin = Vector2.zero;
        textGO.GetComponent<RectTransform>().offsetMax = Vector2.zero;


        if (selector != null && name == "Left")
            button.onClick.AddListener(() => selector.OnPrevious());
        else if (selector != null && name == "Right")
            button.onClick.AddListener(() => selector.OnNext());
        
        return go;
    }
}