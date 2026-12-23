using System;
using System.Collections.Generic;
using ColossalFramework;
using ColossalFramework.UI;
using UnityEngine;

namespace RoadMishaps
{
    public class OptionCard
    {
        private const float Pad = 12f;
        private const float TitleHeight = 30f;
        private const float RowGap = 8f;
        private const float LabelGap = 10f;
        private const float FieldWidth = 72f;
        private const float FieldHeight = 26f;
        private const float UnitWidth = 30f;
        private const float UnitGap = 6f;
        private const float SwitchWidth = 38f;
        private const float SwitchHeight = 20f;
        private const float Knob = 16f;
        private const float ArrowWidth = 24f;
        private const float ButtonHeight = 28f;
        private const float DisabledOpacity = 0.35f;
        private const float ChoiceScale = 0.8f;
        private const float MinScale = 0.65f;
        private const float ChoicePad = 8f;

        private readonly UIPanel panel;
        private readonly List<UIPanel> rows = new List<UIPanel>();
        private readonly float inner;

        public OptionCard(UIComponent column, float width, string title)
        {
            panel = OptionStyle.Box(column, OptionStyle.Card);
            panel.width = width;
            inner = width - Pad * 2f;

            UILabel heading = OptionStyle.Label(panel, title, 1f, OptionStyle.Accent);
            heading.relativePosition = new Vector3(Pad, Pad);
            Relayout();
        }

        public static void DependsOn(UIComponent row, Func<bool> enabled)
        {
            Apply(row, enabled());
            Mod.OnSync(() =>
            {
                if (row == null) return false;
                Apply(row, enabled());
                return true;
            });
        }

        private static void Apply(UIComponent row, bool on)
        {
            row.isEnabled = on;
            row.opacity = on ? 1f : DisabledOpacity;
        }

        public UIComponent AddNumber(string text, string unit, string tooltip, SavedInt setting, int min, int max)
        {
            UIPanel row = Row(text, FieldWidth + UnitWidth);

            UITextField field = row.AddUIComponent<UITextField>();
            field.size = new Vector2(FieldWidth, FieldHeight);
            field.relativePosition = new Vector3(inner - UnitWidth - FieldWidth, 0f);
            field.normalBgSprite = OptionStyle.Flat;
            field.hoveredBgSprite = OptionStyle.Flat;
            field.focusedBgSprite = OptionStyle.Flat;
            field.selectionSprite = "EmptySprite";
            field.selectionBackgroundColor = OptionStyle.Accent;
            field.color = OptionStyle.Field;
            field.textColor = OptionStyle.White;
            field.textScale = 0.9f;
            field.horizontalAlignment = UIHorizontalAlignment.Right;
            field.padding = new RectOffset(6, 8, 6, 4);
            field.builtinKeyNavigation = true;
            field.isInteractive = true;
            field.readOnly = false;
            field.numericalOnly = true;
            field.allowFloats = false;
            field.cursorWidth = 1;
            field.cursorBlinkTime = 0.45f;
            field.tooltip = tooltip;
            field.text = setting.value.ToString();
            field.eventTextSubmitted += (c, value) => ApplyNumber(field, setting, min, max, value);
            field.eventLostFocus += (c, p) => ApplyNumber(field, setting, min, max, field.text);

            UILabel suffix = OptionStyle.Label(row, unit, OptionStyle.TextScale, OptionStyle.Muted);
            suffix.relativePosition = new Vector3(inner - UnitWidth + UnitGap, 0f);

            Mod.OnSync(() =>
            {
                if (field == null) return false;
                if (!field.hasFocus) field.text = setting.value.ToString();
                return true;
            });
            Relayout();
            return row;
        }

        private static void ApplyNumber(UITextField field, SavedInt setting, int min, int max, string text)
        {
            int v;
            if (int.TryParse(text, out v))
            {
                setting.value = Mathf.Clamp(v, min, max);
            }
            field.text = setting.value.ToString();
            Mod.SyncControls();
        }

        public UIComponent AddToggle(string text, SavedBool setting)
        {
            UIPanel row = Row(text, SwitchWidth);

            UIPanel track = OptionStyle.Box(row, OptionStyle.SwitchOff);
            track.size = new Vector2(SwitchWidth, SwitchHeight);
            track.relativePosition = new Vector3(inner - SwitchWidth, 0f);

            UIPanel knob = OptionStyle.Box(track, OptionStyle.White);
            knob.size = new Vector2(Knob, Knob);
            knob.isInteractive = false;

            Action paint = () =>
            {
                track.color = setting.value ? OptionStyle.Accent : OptionStyle.SwitchOff;
                float margin = (SwitchHeight - Knob) * 0.5f;
                knob.relativePosition = new Vector3(setting.value ? SwitchWidth - Knob - margin : margin, margin);
            };
            paint();

            MouseEventHandler flip = (c, p) =>
            {
                setting.value = !setting.value;
                paint();
                Mod.SyncControls();
            };
            track.eventClick += flip;
            row.Find<UILabel>("Text").eventClick += flip;

            Mod.OnSync(() =>
            {
                if (track == null) return false;
                paint();
                return true;
            });
            Relayout();
            return row;
        }

        public UIComponent AddChoice(string text, string[] options, SavedInt setting, float width, Action changed)
        {
            UIPanel row = Row(text, width);
            float x = inner - width;

            UIButton prev = OptionStyle.Button(row, "<", new Vector2(ArrowWidth, FieldHeight));
            prev.relativePosition = new Vector3(x, 0f);

            UIPanel box = OptionStyle.Box(row, OptionStyle.Field);
            box.size = new Vector2(width - ArrowWidth * 2f - 4f, FieldHeight);
            box.relativePosition = new Vector3(x + ArrowWidth + 2f, 0f);
            box.clipChildren = true;

            UILabel value = OptionStyle.Label(box, "", ChoiceScale, OptionStyle.White);
            value.eventSizeChanged += (c, s) => Center(value, box);

            UIButton next = OptionStyle.Button(row, ">", new Vector2(ArrowWidth, FieldHeight));
            next.relativePosition = new Vector3(inner - ArrowWidth, 0f);

            Action show = () =>
            {
                value.textScale = ChoiceScale;
                value.text = options[Mathf.Clamp(setting.value, 0, options.Length - 1)];
                Center(value, box);
            };
            show();

            Action<int> step = delta =>
            {
                setting.value = (Mathf.Clamp(setting.value, 0, options.Length - 1) + delta + options.Length) % options.Length;
                show();
                Mod.SyncControls();
                if (changed != null)
                {
                    changed();
                }
            };
            prev.eventClick += (c, p) => step(-1);
            next.eventClick += (c, p) => step(1);

            Mod.OnSync(() =>
            {
                if (value == null) return false;
                show();
                return true;
            });
            Relayout();
            return row;
        }

        public UIComponent AddButton(string text, Action click)
        {
            UIPanel row = Row(null, inner);
            UIButton button = OptionStyle.Button(row, text, new Vector2(inner, ButtonHeight));
            button.relativePosition = Vector3.zero;
            button.eventClick += (c, p) => click();
            Relayout();
            return row;
        }

        private UIPanel Row(string text, float controlWidth)
        {
            UIPanel row = panel.AddUIComponent<UIPanel>();
            row.width = inner;
            rows.Add(row);

            if (text != null)
            {
                UILabel label = OptionStyle.Label(row, text, OptionStyle.TextScale, OptionStyle.Text);
                label.name = "Text";
                label.relativePosition = Vector3.zero;
                float room = inner - controlWidth - LabelGap;
                label.eventSizeChanged += (c, s) =>
                {
                    Shrink(label, room);
                    Relayout();
                };
                Shrink(label, room);
            }
            return row;
        }

        private static void Shrink(UILabel label, float room)
        {
            if (label.width > room && label.textScale > MinScale)
            {
                label.textScale = Mathf.Max(MinScale, label.textScale * room / label.width);
            }
        }

        private static void Center(UILabel label, UIComponent box)
        {
            if (label.width > box.width - ChoicePad && label.textScale > MinScale)
            {
                label.textScale = Mathf.Max(MinScale, label.textScale * (box.width - ChoicePad) / label.width);
            }
            label.relativePosition = new Vector3((box.width - label.width) * 0.5f, (box.height - label.height) * 0.5f);
        }

        private void Relayout()
        {
            float y = Pad + TitleHeight;
            foreach (UIPanel row in rows)
            {
                float h = 0f;
                foreach (UIComponent child in row.components)
                {
                    h = Mathf.Max(h, child.height);
                }
                row.height = h;
                foreach (UIComponent child in row.components)
                {
                    child.relativePosition = new Vector3(child.relativePosition.x, (h - child.height) * 0.5f);
                }
                row.relativePosition = new Vector3(Pad, y);
                y += h + RowGap;
            }
            panel.height = (rows.Count > 0 ? y - RowGap : y) + Pad;
        }
    }
}
