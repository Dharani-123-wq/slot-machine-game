using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Small helpers that create uGUI objects with the project's conventions
    /// (centre-anchored, explicit size, no accidental raycast targets). Used by the scene builder only.
    /// </summary>
    internal static class UiBuilder
    {
        public static readonly Color Gold = new Color(1f, 0.82f, 0.35f, 1f);

        public static Font DefaultFont
        {
            get
            {
#if UNITY_2022_2_OR_NEWER
                // Arial.ttf was removed from Unity 2022.2 onwards; LegacyRuntime.ttf is its replacement.
                return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
                return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            }
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Centre-anchored placement: position and size relative to the parent's centre.</summary>
        public static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static Image CreateImage(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size,
            bool raycastTarget = false, Image.Type type = Image.Type.Simple, float pixelsPerUnitMultiplier = 1f)
        {
            RectTransform rect = CreateRect(name, parent);
            Place(rect, position, size);

            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = type;
            image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
            image.raycastTarget = raycastTarget;
            return image;
        }

        public static Text CreateText(Transform parent, string name, string content, int fontSize, Color color,
            Vector2 position, Vector2 size, TextAnchor alignment = TextAnchor.MiddleCenter, bool bold = true)
        {
            RectTransform rect = CreateRect(name, parent);
            Place(rect, position, size);

            var text = rect.gameObject.AddComponent<Text>();
            text.font = DefaultFont;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            // Dark outline keeps the text readable on the bright reel/gold artwork.
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        /// <summary>A button whose four visual states come from four separate sprites (Sprite Swap).</summary>
        public static Button CreateSpriteButton(Transform parent, string name, Sprite normal, Sprite highlight,
            Sprite pressed, Sprite disabled, Vector2 position, Vector2 size)
        {
            Image image = CreateImage(parent, name, normal, position, size, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = highlight,
                selectedSprite = normal, // keep the idle look after a click (no sticky "selected" tint)
                pressedSprite = pressed,
                disabledSprite = disabled ?? normal
            };
            return button;
        }

        /// <summary>A button that uses one sprite and tints it for hover / pressed / disabled.</summary>
        public static Button CreateTintButton(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size,
            Image.Type type, float pixelsPerUnitMultiplier)
        {
            Image image = CreateImage(parent, name, sprite, position, size, true, type, pixelsPerUnitMultiplier);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.8f);
            button.colors = colors;
            return button;
        }

        // ---- SerializedObject helpers: assign [SerializeField] private fields from editor code ----

        public static void SetReference(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(field);
            if (property == null) throw new System.InvalidOperationException(target.GetType().Name + " has no serialized field '" + field + "'");
            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetReferences(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(field);
            if (property == null) throw new System.InvalidOperationException(target.GetType().Name + " has no serialized field '" + field + "'");
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetFloat(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(field);
            if (property == null) throw new System.InvalidOperationException(target.GetType().Name + " has no serialized field '" + field + "'");
            property.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
