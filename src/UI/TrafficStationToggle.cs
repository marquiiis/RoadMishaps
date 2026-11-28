using System.Collections.Generic;
using ColossalFramework;
using ColossalFramework.UI;
using UnityEngine;

namespace RoadMishaps
{
    public static class TrafficStationToggle
    {
        private const float Height = 30f;
        private const float Gap = 8f;
        private const float BoxSize = 16f;
        private const float Padding = 10f;
        private const float RefreshSeconds = 0.5f;
        private const float AttachRange = 200f;
        private const float AttachSlack = 4f;

        private static readonly List<Rect> Blocks = new List<Rect>();
        private static CityServiceWorldInfoPanel info;
        private static UIPanel strip;
        private static UICheckBox box;
        private static UILabel label;
        private static ushort shown;
        private static bool syncing;
        private static float nextRefresh;
        private static float offsetY;

        public static void Update(UIView view)
        {
            if (info == null)
            {
                info = UIView.library.Get<CityServiceWorldInfoPanel>(typeof(CityServiceWorldInfoPanel).Name);
                if (info == null)
                {
                    return;
                }
            }

            UIComponent panel = info.component;
            ushort building = panel != null && panel.isVisible ? WorldInfoPanel.GetCurrentInstanceID().Building : (ushort)0;
            if (!Settings.ModEnabled.value || !TrafficStations.CanUse(building))
            {
                if (strip != null)
                {
                    strip.isVisible = false;
                }
                shown = 0;
                return;
            }

            if (strip == null)
            {
                Create(view);
            }

            bool changed = building != shown;
            if (changed)
            {
                shown = building;
                syncing = true;
                label.text = Lang.Get(Txt.TrafficStation);
                box.tooltip = Lang.Get(Txt.TrafficStationTip);
                box.isChecked = TrafficStations.Contains(building);
                syncing = false;
            }

            strip.width = Mathf.Max(panel.width, label.width + BoxSize + Padding * 3f);
            box.width = strip.width - Padding * 2f;
            if (changed || !strip.isVisible || Time.realtimeSinceStartup >= nextRefresh)
            {
                nextRefresh = Time.realtimeSinceStartup + RefreshSeconds;
                offsetY = FreeOffset(view, panel);
            }
            strip.absolutePosition = panel.absolutePosition + new Vector3(0f, offsetY);
            strip.isVisible = true;
        }

        private static float FreeOffset(UIView view, UIComponent panel)
        {
            Vector3 origin = panel.absolutePosition;
            float left = origin.x;
            float right = origin.x + strip.width;
            float bottom = origin.y + panel.height;

            Blocks.Clear();
            foreach (UIComponent child in panel.components)
            {
                AddBlock(child, panel, left, right, bottom, false);
            }
            Transform root = view.transform;
            for (int i = 0; i < root.childCount; i++)
            {
                AddBlock(root.GetChild(i).GetComponent<UIComponent>(), panel, left, right, bottom, true);
            }

            float y = bottom + Gap;
            bool moved = true;
            for (int guard = 0; moved && guard < 10; guard++)
            {
                moved = false;
                foreach (Rect r in Blocks)
                {
                    if (r.yMin < y + Height && r.yMax > y)
                    {
                        y = r.yMax + Gap;
                        moved = true;
                    }
                }
            }
            return y - origin.y;
        }

        private static void AddBlock(UIComponent c, UIComponent panel, float left, float right, float bottom, bool attachedOnly)
        {
            if (c == null || c == strip || c == panel || !c.isVisible ||
                (attachedOnly && (c is UITextureSprite || c is UILabel)))
            {
                return;
            }

            Vector3 p = c.absolutePosition;
            float top = p.y;
            float end = p.y + c.height;
            if (end <= bottom + 0.5f || top > bottom + AttachRange || (attachedOnly && top < bottom - AttachSlack) ||
                p.x + c.width <= left || p.x >= right)
            {
                return;
            }
            Blocks.Add(new Rect(p.x, top, c.width, c.height));
        }

        public static void Destroy()
        {
            if (strip != null)
            {
                Object.Destroy(strip.gameObject);
            }
            strip = null;
            box = null;
            label = null;
            info = null;
            shown = 0;
        }

        private static void Create(UIView view)
        {
            strip = view.AddUIComponent(typeof(UIPanel)) as UIPanel;
            strip.name = "RoadMishapsTrafficStation";
            strip.backgroundSprite = "GenericPanel";
            strip.height = Height;

            box = strip.AddUIComponent<UICheckBox>();
            box.relativePosition = new Vector3(Padding, (Height - BoxSize) * 0.5f);
            box.height = BoxSize;

            UISprite off = box.AddUIComponent<UISprite>();
            off.spriteName = "check-unchecked";
            off.size = new Vector2(BoxSize, BoxSize);
            off.relativePosition = Vector3.zero;

            UISprite on = off.AddUIComponent<UISprite>();
            on.spriteName = "check-checked";
            on.size = new Vector2(BoxSize, BoxSize);
            on.relativePosition = Vector3.zero;
            box.checkedBoxObject = on;

            label = box.AddUIComponent<UILabel>();
            label.textScale = 0.8f;
            label.relativePosition = new Vector3(BoxSize + 6f, 2f);
            box.label = label;

            box.eventCheckChanged += delegate (UIComponent c, bool value)
            {
                if (syncing || shown == 0)
                {
                    return;
                }
                ushort target = shown;
                Singleton<SimulationManager>.instance.AddAction(() => TrafficStations.Set(target, value));
            };
        }
    }
}
