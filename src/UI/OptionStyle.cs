using ColossalFramework.UI;
using UnityEngine;

namespace RoadMishaps
{
    public static class OptionStyle
    {
        public const string Flat = "GenericPanelWhite";
        public const float TextScale = 0.85f;

        public static readonly Color32 Accent = new Color32(235, 125, 35, 255);
        public static readonly Color32 AccentHover = new Color32(250, 148, 64, 255);
        public static readonly Color32 Card = new Color32(42, 48, 56, 255);
        public static readonly Color32 Field = new Color32(17, 21, 26, 255);
        public static readonly Color32 Pill = new Color32(47, 54, 64, 255);
        public static readonly Color32 PillHover = new Color32(70, 79, 92, 255);
        public static readonly Color32 Side = new Color32(23, 27, 32, 255);
        public static readonly Color32 Header = new Color32(28, 33, 39, 255);
        public static readonly Color32 On = new Color32(93, 202, 165, 255);
        public static readonly Color32 SwitchOff = new Color32(78, 87, 100, 255);
        public static readonly Color32 Text = new Color32(232, 236, 241, 255);
        public static readonly Color32 Muted = new Color32(178, 186, 196, 255);
        public static readonly Color32 White = new Color32(255, 255, 255, 255);

        public static UIPanel Box(UIComponent parent, Color32 color)
        {
            UIPanel box = parent.AddUIComponent<UIPanel>();
            box.backgroundSprite = Flat;
            box.color = color;
            return box;
        }

        public static UILabel Label(UIComponent parent, string text, float scale, Color32 color)
        {
            UILabel label = parent.AddUIComponent<UILabel>();
            label.textScale = scale;
            label.textColor = color;
            label.text = text;
            return label;
        }

        public static UIButton Button(UIComponent parent, string text, Vector2 size)
        {
            UIButton button = parent.AddUIComponent<UIButton>();
            button.size = size;
            button.text = text;
            button.textScale = TextScale;
            button.textHorizontalAlignment = UIHorizontalAlignment.Center;
            button.textVerticalAlignment = UIVerticalAlignment.Middle;
            button.normalBgSprite = Flat;
            button.hoveredBgSprite = Flat;
            button.pressedBgSprite = Flat;
            button.focusedBgSprite = Flat;
            Paint(button, Pill, PillHover, Muted);
            return button;
        }

        public static void Paint(UIButton button, Color32 back, Color32 hover, Color32 text)
        {
            button.color = back;
            button.focusedColor = back;
            button.hoveredColor = hover;
            button.pressedColor = hover;
            button.textColor = text;
            button.focusedTextColor = text;
            button.hoveredTextColor = White;
            button.pressedTextColor = White;
        }
    }
}
