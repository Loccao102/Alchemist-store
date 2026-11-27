using System;
using TinyAlchemist.Services;
using UnityEngine;
using UnityEngine.UI;

namespace TinyAlchemist.UI.Layouts
{
    /// <summary>
    /// Centralized factory for procedural 9-slice UI panels, cel-shaded labels,
    /// and spring-juiced tactile interactive buttons matching Reference Images 1 & 2.
    /// </summary>
    public static class TinyUIFactory
    {
        private static Font _cachedFont;

        public static Font DefaultFont
        {
            get
            {
                if (_cachedFont == null)
                {
                    // Prefer bundled Vietnamese-complete Roboto-Bold for identical crisp EN/VI rendering on WebGL & Mobile
                    _cachedFont = Resources.Load<Font>("Fonts/Roboto-Bold");
                    if (_cachedFont == null)
                    {
                        _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    }
                    if (_cachedFont == null)
                    {
                        _cachedFont = Font.CreateDynamicFontFromOSFont("Arial", 18);
                    }
                }
                return _cachedFont;
            }
        }

        public static RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta, Color fill, Color border, int borderThickness, int cornerRadius = 12)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            Image img = go.GetComponent<Image>();
            if (fill.a <= 0.001f && border.a <= 0.001f)
            {
                img.color = Color.clear;
                img.raycastTarget = false;
            }
            else if (borderThickness > 0 || cornerRadius > 0)
            {
                img.sprite = ProceduralArtService.GetNineSlicePanelSprite(name, Mathf.Clamp(cornerRadius, 6, 28), fill, border, borderThickness);
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.raycastTarget = true;
            }
            else
            {
                img.color = fill;
                img.raycastTarget = true;
            }

            return rect;
        }

        /// <summary>
        /// Creates a 9-slice rounded panel with a neutral white fill so Image.color tinting
        /// produces pure, un-muddied Art Bible palette colors (avoiding color-multiply muddiness).
        /// </summary>
        public static RectTransform CreateTintablePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta, Color initialTint, int borderThickness = 3, int cornerRadius = 14)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            Image img = go.GetComponent<Image>();
            string cacheKey = $"tintable_r{Mathf.Clamp(cornerRadius, 6, 28)}_b{borderThickness}";
            img.sprite = ProceduralArtService.GetNineSlicePanelSprite(
                cacheKey,
                Mathf.Clamp(cornerRadius, 6, 28),
                Color.white,
                new Color(0.24f, 0.12f, 0.30f, 1f),
                borderThickness);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = initialTint;
            img.raycastTarget = true;
            return rect;
        }

        public static Text CreateLabel(Transform parent, string name, string text, int fontSize, Color color,
            TextAnchor alignment, Vector2 anchorMin = default, Vector2 anchorMax = default,
            Vector2 anchoredPos = default, Vector2 sizeDelta = default)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();

            if (anchorMin == default && anchorMax == default && sizeDelta == default)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(4, 2);
                rect.offsetMax = new Vector2(-4, -2);
            }
            else
            {
                rect.anchorMin = anchorMin;
                rect.anchorMax = anchorMax;
                rect.anchoredPosition = anchoredPos;
                rect.sizeDelta = sizeDelta;
            }

            Text txt = go.GetComponent<Text>();
            txt.font = DefaultFont;
            txt.text = text;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        public static Text CreateLabelAt(Transform parent, string name, string text, int fontSize, Color color,
            TextAnchor alignment, Vector2 anchor, Vector2 size)
        {
            return CreateLabel(parent, name, text, fontSize, color, alignment, anchor, anchor, Vector2.zero, size);
        }

        public static Image CreateImage(Transform parent, string name, Vector2 anchor, Vector2 size, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        public static Button AddButtonWithJuice(GameObject go, Action onClick)
        {
            Button btn = go.GetComponent<Button>();
            if (btn == null) btn = go.AddComponent<Button>();

            Image img = go.GetComponent<Image>();
            if (img != null) img.raycastTarget = true;

            if (go.GetComponent<TinyButtonJuice>() == null)
            {
                go.AddComponent<TinyButtonJuice>();
            }

            btn.onClick.RemoveAllListeners();
            if (onClick != null)
            {
                btn.onClick.AddListener(() => onClick());
            }
            return btn;
        }

        public static RectTransform CreateSpritePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta, Sprite sprite, bool sliced = false, bool raycastTarget = true)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = Color.white;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.preserveAspect = false;
            img.raycastTarget = raycastTarget;
            return rect;
        }

        public static Button CreateIconNavButton(Transform parent, string name, string iconKey, string label,
            Vector2 anchor, Vector2 size, Color color, Action onClick)
        {
            RectTransform btnRect = CreatePanel(parent, name, anchor, anchor, Vector2.zero, size,
                color, ProceduralArtService.OutlinePlum, 3, 14);
            Button btn = AddButtonWithJuice(btnRect.gameObject, () =>
            {
                ProceduralAudioService.Instance?.Play("click");
                onClick?.Invoke();
            });

            Sprite icon = ProceduralArtService.GetUiIconSprite(iconKey);
            if (icon != null)
            {
                float iconSize = Mathf.Min(size.y - 10f, 26f);
                CreateImage(btnRect, "Icon", new Vector2(0.18f, 0.5f), new Vector2(iconSize, iconSize), icon);
                CreateLabel(btnRect, "Label", label, 12, Color.white, TextAnchor.MiddleLeft,
                    new Vector2(0.32f, 0f), new Vector2(0.96f, 1f), Vector2.zero, Vector2.zero);
            }
            else
            {
                CreateLabel(btnRect, "Label", label, 13, Color.white, TextAnchor.MiddleCenter);
            }
            return btn;
        }

        public static Button CreateNavButton(Transform parent, string name, string label, Vector2 anchor, Vector2 size, Color color, Action onClick)
        {
            RectTransform btnRect = CreatePanel(parent, name, anchor, anchor, Vector2.zero, size,
                color, ProceduralArtService.OutlinePlum, 3, 14);
            Button btn = AddButtonWithJuice(btnRect.gameObject, () =>
            {
                ProceduralAudioService.Instance?.Play("click");
                onClick?.Invoke();
            });
            CreateLabel(btnRect, "Label", label, 13, Color.white, TextAnchor.MiddleCenter);
            return btn;
        }

        public static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (Application.isPlaying) UnityEngine.Object.Destroy(child.gameObject);
                else UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }
    }
}
