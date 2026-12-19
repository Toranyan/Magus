using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace magus.editor
{
    /// <summary>
    /// Building blocks for the UI builder commands (as in MagusDuel). Sizes and positions are
    /// mockup pixels at 1920x1080, which are canvas units (UiTheme).
    /// </summary>
    public static class UiFactory
    {
        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            var rect = (RectTransform)go.transform;
            if (parent != null)
            {
                rect.SetParent(parent, false);
            }
            return rect;
        }

        /// <summary>A rect anchored at a point of its parent (0..1 each axis), with its pivot there too,
        /// offset by pixels (y up) and sized in pixels.</summary>
        public static RectTransform Anchored(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size, Vector2? pivot = null)
        {
            var rect = NewRect(name, parent);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot ?? anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            return rect;
        }

        /// <summary>Centered on its parent, offset by pixels.</summary>
        public static RectTransform Centered(string name, Transform parent, Vector2 size, Vector2 offset = default)
        {
            return Anchored(name, parent, new Vector2(0.5f, 0.5f), offset, size);
        }

        public static RectTransform Stretched(string name, Transform parent, float inset = 0f)
        {
            var rect = NewRect(name, parent);
            Stretch(rect, inset);
            return rect;
        }

        public static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        public static UnityEngine.UI.Image AddImage(RectTransform rect, Sprite sprite, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero)
            {
                image.type = UnityEngine.UI.Image.Type.Sliced;
            }
            return image;
        }

        public static UnityEngine.UI.Image AddRadial(RectTransform rect, Sprite sprite, Color color)
        {
            var image = AddImage(rect, sprite, color);
            image.type = UnityEngine.UI.Image.Type.Filled;
            image.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            image.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            image.fillClockwise = true;
            image.fillAmount = 1f;
            return image;
        }

        public static TMP_Text AddText(RectTransform rect, string preview, TMP_FontAsset font, Material material, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool bold = false)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            if (material != null)
            {
                text.fontSharedMaterial = material;
            }
            text.text = preview;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        /// <summary>Sets a serialized field (private ones too) by name.</summary>
        public static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                throw new System.ArgumentException($"{target.GetType().Name} has no serialized field '{field}'.");
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArray(Object target, string field, params Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null || !prop.isArray)
            {
                throw new System.ArgumentException($"{target.GetType().Name} has no serialized array '{field}'.");
            }
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
