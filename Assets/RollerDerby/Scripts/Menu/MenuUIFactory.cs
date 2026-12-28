using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace RollerDerby
{
    public static class MenuUIFactory
    {
        private static Font cachedFont;

        public static Canvas CreateCanvas(string name)
        {
            EnsureEventSystem();
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() != null) return;
            GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        public static RectTransform CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPosition, Vector2 size, Vector2? pivot = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            return rect;
        }

        public static Image CreateImage(Transform parent, string name, Vector2 anchor, Vector2 size, Color color,
            Sprite sprite = null)
        {
            RectTransform rect = CreateRect(parent, name, anchor, anchor, Vector2.zero, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = sprite != null;
            return image;
        }

        public static Text CreateText(Transform parent, string name, string value, Vector2 anchor, Vector2 size,
            int fontSize, TextAnchor alignment = TextAnchor.MiddleCenter, Color? color = null, FontStyle style = FontStyle.Normal)
        {
            RectTransform rect = CreateRect(parent, name, anchor, anchor, Vector2.zero, size);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = GetFont();
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color ?? new Color(0.91f, 0.94f, 0.98f, 1f);
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(10, fontSize - 9);
            text.resizeTextMaxSize = fontSize;
            text.raycastTarget = false;
            return text;
        }

        public static Button CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 size,
            Action callback, Color? color = null, int fontSize = 25)
        {
            RectTransform rect = CreateRect(parent, name, anchor, anchor, Vector2.zero, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color ?? new Color(0.08f, 0.52f, 0.58f, 1f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.72f, 0.82f, 0.88f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            Text text = CreateText(rect, "Label", label, new Vector2(0.5f, 0.5f), new Vector2(size.x - 20f, size.y - 8f),
                fontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            text.raycastTarget = false;
            if (callback != null) button.onClick.AddListener(() => callback());
            return button;
        }

        public static Toggle CreateToggle(Transform parent, string name, string label, Vector2 anchor, Vector2 size,
            bool initialValue, Action<bool> changed)
        {
            RectTransform rect = CreateRect(parent, name, anchor, anchor, Vector2.zero, size);
            Image background = rect.gameObject.AddComponent<Image>();
            background.color = new Color(0.12f, 0.17f, 0.24f, 1f);
            Toggle toggle = rect.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = background;
            toggle.isOn = initialValue;
            toggle.transition = Selectable.Transition.ColorTint;

            Image check = CreateImage(rect, "Check", new Vector2(0.12f, 0.5f), new Vector2(30f, 30f),
                initialValue ? new Color(0.25f, 0.88f, 0.69f, 1f) : new Color(0.25f, 0.30f, 0.38f, 1f));
            toggle.graphic = check;
            CreateText(rect, "Label", label, new Vector2(0.57f, 0.5f), new Vector2(size.x * 0.68f, size.y - 5f),
                23, TextAnchor.MiddleLeft, Color.white);
            toggle.onValueChanged.AddListener(value =>
            {
                check.color = value ? new Color(0.25f, 0.88f, 0.69f, 1f) : new Color(0.25f, 0.30f, 0.38f, 1f);
                changed?.Invoke(value);
            });
            return toggle;
        }

        public static ScrollRect CreateHorizontalScroll(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            float contentWidth, float height, out RectTransform content)
        {
            RectTransform root = CreateRect(parent, name, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            Image background = root.gameObject.AddComponent<Image>();
            background.color = new Color(0.025f, 0.045f, 0.075f, 0.34f);
            ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;

            GameObject viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            RectTransform viewport = viewportObject.GetComponent<RectTransform>();
            viewport.SetParent(root, false);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
            scroll.viewport = viewport;

            content = CreateRect(viewport, "Content", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(Mathf.Max(contentWidth, 10f), height), new Vector2(0f, 0.5f));
            scroll.content = content;
            return scroll;
        }

        public static void AddOverlayBackdrop(Transform parent, Color? tint = null)
        {
            Image shade = CreateImage(parent, "Backdrop", new Vector2(0.5f, 0.5f), Vector2.zero,
                tint ?? new Color(0.01f, 0.02f, 0.04f, 0.84f));
            RectTransform rect = shade.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            shade.raycastTarget = true;
        }

        public static Image CreateStretchPanel(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            RectTransform rect = CreateRect(parent, name, min, max, Vector2.zero, Vector2.zero);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static Font GetFont()
        {
            if (cachedFont == null) cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return cachedFont;
        }
    }
}
