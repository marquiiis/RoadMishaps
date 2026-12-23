using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace RoadMishaps
{
    public static class ModUI
    {
        private const float IconMaxSize = 52f;
        private const float IconMinSize = 28f;
        private const float IconScale = 12000f;
        private const float IconMaxDistance = 8000f;
        private const float FadeStart = 1000f;
        private const float FarOpacity = 0.55f;
        private const float LabelWidth = 90f;
        private const float LabelHeight = 18f;
        private const float ButtonSize = 40f;
        private const float DragThreshold = 4f;
        private const float ArrowSize = 26f;
        private const float ArrowHeight = 7f;
        private const float PanelWidth = 640f;
        private const float SideWidth = 150f;
        private const float SidePad = 8f;
        private const float SideButtonHeight = 28f;
        private const float PanelMaxHeight = 680f;

        private class IconItem
        {
            public UITextureSprite Sprite;
            public UILabel Label;
            public int MarkId = -1;
            public ushort Follow;
            public bool IsStop;
        }

        private static readonly List<IconItem> IconPool = new List<IconItem>();
        private static readonly List<AccidentMark> Marks = new List<AccidentMark>();
        private static readonly List<UITextureSprite> ArrowPool = new List<UITextureSprite>();
        private static int selectedId;
        private static UITextureSprite button;
        private static UIPanel panel;
        private static volatile bool panelOutdated;
        private static bool dragging;
        private static bool dragged;
        private static Vector2 grabOffset;

        public static void Update()
        {
            UIView view = UIView.GetAView();
            if (view == null)
            {
                return;
            }

            RebuildPanelIfOutdated(view);
            UpdateButton(view);
            UpdateIcons(view);
            PanelSummary.Update(panel);
            TrafficStationToggle.Update(view);
        }

        private static Vector3 Anchor(AccidentMark mark)
        {
            ushort id = mark.IsTrafficStop || mark.IsWarning ? mark.Follow : (ushort)0;
            if (id == 0 || !Vehicles.IsAlive(id))
            {
                return mark.Pos;
            }
            return Vehicles.Pinned[id] ? Vehicles.PinPos[id] : Vehicles.Buffer[id].GetSmoothPosition(id);
        }

        private static IconItem NewIcon(UIView view)
        {
            IconItem item = new IconItem();

            UITextureSprite s = view.AddUIComponent(typeof(UITextureSprite)) as UITextureSprite;
            s.texture = Icons.Accident;
            s.size = new Vector2(IconMaxSize, IconMaxSize);
            s.isInteractive = false;
            s.isVisible = false;
            s.zOrder = 0;
            s.eventClick += delegate (UIComponent c, UIMouseEventParameter p)
            {
                if (item.IsStop && item.Follow != 0 && Vehicles.IsAlive(item.Follow))
                {
                    Notifier.FocusCamera(Vehicles.Buffer[item.Follow].GetLastFramePosition(), item.Follow);
                }
                if (!item.IsStop)
                {
                    selectedId = selectedId == item.MarkId ? 0 : item.MarkId;
                }
                p.Use();
            };
            item.Sprite = s;

            UILabel l = view.AddUIComponent(typeof(UILabel)) as UILabel;
            l.autoSize = false;
            l.size = new Vector2(LabelWidth, LabelHeight);
            l.textAlignment = UIHorizontalAlignment.Center;
            l.verticalAlignment = UIVerticalAlignment.Middle;
            l.textScale = 0.85f;
            l.textColor = new Color32(255, 255, 255, 255);
            l.useOutline = true;
            l.outlineSize = 2;
            l.outlineColor = new Color32(0, 0, 0, 255);
            l.isInteractive = false;
            l.isVisible = false;
            l.zOrder = 0;
            item.Label = l;

            return item;
        }

        private static string FormatDistance(float meters)
        {
            if (meters < 1000f)
            {
                return (Mathf.Round(meters / 10f) * 10f).ToString("0") + " m";
            }
            return (meters / 1000f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + " km";
        }

        private static void UpdateIcons(UIView view)
        {
            Camera cam = Camera.main;

            Marks.Clear();
            if (cam != null)
            {
                lock (Accidents.IconLock)
                {
                    Marks.AddRange(Accidents.IconMarks);
                }
            }

            while (IconPool.Count < Marks.Count)
            {
                IconPool.Add(NewIcon(view));
            }

            for (int i = 0; i < IconPool.Count; i++)
            {
                IconItem item = IconPool[i];
                if (i >= Marks.Count)
                {
                    item.Sprite.isVisible = false;
                    item.Label.isVisible = false;
                    continue;
                }

                if (item.MarkId != Marks[i].Id)
                {
                    item.MarkId = Marks[i].Id;
                    item.Follow = Marks[i].Follow;
                    item.IsStop = Marks[i].IsTrafficStop || Marks[i].IsWarning;
                    item.Sprite.isInteractive = item.MarkId != 0;
                    item.Sprite.tooltip = item.MarkId == 0 ? ""
                        : Lang.Get(Marks[i].IsWarning ? Txt.WatchWarning : Marks[i].IsTrafficStop ? Txt.WatchStop : Txt.ShowResponders);
                }

                Texture2D icon = Icons.For(Marks[i]);
                if (item.Sprite.texture != icon)
                {
                    item.Sprite.texture = icon;
                }

                Vector3 world = Anchor(Marks[i]) + Vector3.up * 8f;
                float dist = Vector3.Distance(cam.transform.position, world);
                Vector3 screen = cam.WorldToScreenPoint(world);
                if (screen.z <= 0f || dist > IconMaxDistance)
                {
                    item.Sprite.isVisible = false;
                    item.Label.isVisible = false;
                    continue;
                }

                float size = Mathf.Clamp(IconScale / Mathf.Max(dist, 1f), IconMinSize, IconMaxSize);
                item.Sprite.size = new Vector2(size, size);

                float t = Mathf.Clamp01((dist - FadeStart) / (IconMaxDistance - FadeStart));
                float alpha = Mathf.Lerp(1f, FarOpacity, t);
                item.Sprite.opacity = alpha;
                item.Label.opacity = alpha;

                Vector2 gui = view.ScreenPointToGUI(new Vector2(screen.x, screen.y) / view.inputScale);
                item.Sprite.relativePosition = new Vector3(gui.x - size * 0.5f, gui.y - size);
                item.Sprite.isVisible = true;

                item.Label.text = FormatDistance(dist);
                item.Label.relativePosition = new Vector3(gui.x - LabelWidth * 0.5f, gui.y - size - LabelHeight);
                item.Label.isVisible = true;
            }

            UpdateArrows(view, cam);
        }

        private static void UpdateArrows(UIView view, Camera cam)
        {
            Responder[] incoming = null;
            foreach (AccidentMark mark in Marks)
            {
                if (selectedId != 0 && mark.Id == selectedId)
                {
                    incoming = mark.Incoming;
                }
            }
            if (incoming == null)
            {
                selectedId = 0;
            }

            int count = incoming == null ? 0 : incoming.Length;
            while (ArrowPool.Count < count)
            {
                UITextureSprite s = view.AddUIComponent(typeof(UITextureSprite)) as UITextureSprite;
                s.size = new Vector2(ArrowSize, ArrowSize);
                s.isInteractive = false;
                s.zOrder = 0;
                ArrowPool.Add(s);
            }

            for (int i = 0; i < ArrowPool.Count; i++)
            {
                UITextureSprite arrow = ArrowPool[i];
                arrow.isVisible = false;
                if (i >= count || !Vehicles.IsAlive(incoming[i].Id))
                {
                    continue;
                }

                ushort id = incoming[i].Id;
                Vector3 screen = cam.WorldToScreenPoint(Vehicles.Buffer[id].GetSmoothPosition(id) + Vector3.up * ArrowHeight);
                if (screen.z <= 0f)
                {
                    continue;
                }

                Texture2D texture = Icons.Arrow(incoming[i].Kind);
                if (arrow.texture != texture)
                {
                    arrow.texture = texture;
                }

                Vector2 gui = view.ScreenPointToGUI(new Vector2(screen.x, screen.y) / view.inputScale);
                arrow.relativePosition = new Vector3(gui.x - ArrowSize * 0.5f, gui.y - ArrowSize);
                arrow.isVisible = true;
            }
        }

        private static void UpdateButton(UIView view)
        {
            if (!Settings.ShowButton.value)
            {
                if (button != null)
                {
                    button.isVisible = false;
                }
                if (panel != null)
                {
                    panel.isVisible = false;
                }
                dragging = false;
                UnifiedButton.Destroy();
                return;
            }

            UnifiedButton.Create(pressed => ShowPanel(view, pressed));
            if (UnifiedButton.Active)
            {
                if (button != null)
                {
                    button.isVisible = false;
                }
                return;
            }

            if (button == null)
            {
                button = view.AddUIComponent(typeof(UITextureSprite)) as UITextureSprite;
                button.name = "RoadMishapsButton";
                button.texture = Icons.Button;
                button.size = new Vector2(ButtonSize, ButtonSize);
                button.relativePosition = ClampButton(view, new Vector2(Settings.ButtonX.value, Settings.ButtonY.value));
                button.tooltip = Lang.Get(Txt.ButtonTooltip);
                button.eventMouseDown += delegate (UIComponent c, UIMouseEventParameter p)
                {
                    dragging = true;
                    dragged = false;
                    Vector3 current = button.relativePosition;
                    grabOffset = MouseGui(view) - new Vector2(current.x, current.y);
                };
                button.eventClick += delegate (UIComponent c, UIMouseEventParameter p)
                {
                    if (!dragged)
                    {
                        TogglePanel(view);
                    }
                    p.Use();
                };
            }
            button.isVisible = true;
            UpdateDrag(view);
        }

        private static void UpdateDrag(UIView view)
        {
            if (!dragging)
            {
                return;
            }

            Vector2 target = MouseGui(view) - grabOffset;
            Vector3 current = button.relativePosition;
            if (dragged || (target - new Vector2(current.x, current.y)).magnitude >= DragThreshold)
            {
                dragged = true;
                button.relativePosition = ClampButton(view, target);
            }

            if (!Input.GetMouseButton(0))
            {
                dragging = false;
                if (dragged)
                {
                    Settings.ButtonX.value = Mathf.RoundToInt(button.relativePosition.x);
                    Settings.ButtonY.value = Mathf.RoundToInt(button.relativePosition.y);
                }
            }
        }

        private static Vector2 MouseGui(UIView view)
        {
            return view.ScreenPointToGUI(new Vector2(Input.mousePosition.x, Input.mousePosition.y) / view.inputScale);
        }

        private static Vector3 ClampButton(UIView view, Vector2 position)
        {
            Vector2 screen = view.GetScreenResolution();
            return new Vector3(Mathf.Clamp(position.x, 0f, screen.x - ButtonSize), Mathf.Clamp(position.y, 0f, screen.y - ButtonSize));
        }

        private static void TogglePanel(UIView view)
        {
            if (panel == null)
            {
                BuildPanel(view);
            }

            panel.isVisible = !panel.isVisible;
            if (panel.isVisible)
            {
                Mod.SyncControls();
                panel.BringToFront();
            }
        }

        private static void ShowPanel(UIView view, bool visible)
        {
            if (panel == null)
            {
                BuildPanel(view);
            }

            panel.isVisible = visible;
            if (visible)
            {
                Mod.SyncControls();
                panel.BringToFront();
            }
        }

        private static void BuildPanel(UIView view)
        {
            float screenH = view.fixedHeight > 0f ? view.fixedHeight : 1080f;
            float panelH = Mathf.Clamp(screenH - 200f, 300f, PanelMaxHeight);

            panel = view.AddUIComponent(typeof(UIPanel)) as UIPanel;
            panel.name = "RoadMishapsPanel";
            panel.backgroundSprite = "MenuPanel2";
            panel.size = new Vector2(PanelWidth, panelH);
            panel.relativePosition = new Vector3(60f, 110f);

            const float pad = 15f;
            const float barW = 14f;
            float top = PanelSummary.Build(panel);

            UIPanel side = OptionStyle.Box(panel, OptionStyle.Side);
            side.size = new Vector2(SideWidth, panel.height - top);
            side.relativePosition = new Vector3(0f, top);

            UIPanel strip = side.AddUIComponent<UIPanel>();
            strip.size = new Vector2(SideWidth - SidePad * 2f, side.height - SideButtonHeight - SidePad * 3f);
            strip.relativePosition = new Vector3(SidePad, SidePad);

            UIButton guide = OptionStyle.Button(side, Lang.Get(Txt.Guide), new Vector2(SideWidth - SidePad * 2f, SideButtonHeight));
            guide.relativePosition = new Vector3(SidePad, side.height - SideButtonHeight - SidePad);
            guide.eventClick += (c, p) => GuideWindow.Open();

            float left = SideWidth + pad;
            UIScrollablePanel scroll = panel.AddUIComponent<UIScrollablePanel>();
            scroll.name = "RoadMishapsScroll";
            scroll.relativePosition = new Vector3(left, top + pad);
            scroll.size = new Vector2(panel.width - left - pad - barW - 6f, panel.height - top - pad * 2f);
            scroll.autoLayout = true;
            scroll.autoLayoutDirection = LayoutDirection.Vertical;
            scroll.autoLayoutPadding = new RectOffset(0, 0, 0, 4);
            scroll.clipChildren = true;
            scroll.scrollWheelDirection = UIOrientation.Vertical;
            scroll.builtinKeyNavigation = true;

            UIScrollbar bar = panel.AddUIComponent<UIScrollbar>();
            bar.name = "RoadMishapsScrollbar";
            bar.orientation = UIOrientation.Vertical;
            bar.width = barW;
            bar.height = scroll.height;
            bar.relativePosition = new Vector3(panel.width - pad - barW, top + pad);
            bar.incrementAmount = 50f;
            bar.minValue = 0f;

            UISlicedSprite track = bar.AddUIComponent<UISlicedSprite>();
            track.spriteName = "ScrollbarTrack";
            track.relativePosition = Vector3.zero;
            track.size = new Vector2(barW, bar.height);
            bar.trackObject = track;

            UISlicedSprite thumb = track.AddUIComponent<UISlicedSprite>();
            thumb.spriteName = "ScrollbarThumb";
            thumb.relativePosition = Vector3.zero;
            thumb.size = new Vector2(barW, 40f);
            bar.thumbObject = thumb;

            scroll.verticalScrollbar = bar;

            OptionTabs tabs = OptionTabs.CreateSide(strip, scroll, scroll.width - 4f);
            UIPanel home = tabs.AddTab(Lang.Get(Txt.TabDashboard));
            PanelSummary.AddStats(home, tabs.CardWidth);
            OccurrenceList.Build(home, tabs.CardWidth);
            UIButton test = OptionStyle.Button(home, Lang.Get(Txt.ForceAccident), new Vector2(tabs.CardWidth, SideButtonHeight));
            test.eventClick += (c, p) => AccidentThreading.ForceNow = true;
            Mod.Fill(tabs);
        }

        public static void ResetPanel()
        {
            panelOutdated = true;
        }

        private static void RebuildPanelIfOutdated(UIView view)
        {
            if (!panelOutdated)
            {
                return;
            }
            panelOutdated = false;

            if (button != null)
            {
                button.tooltip = Lang.Get(Txt.ButtonTooltip);
            }
            if (panel == null)
            {
                return;
            }

            bool wasVisible = panel.isVisible;
            Object.Destroy(panel.gameObject);
            panel = null;
            if (wasVisible)
            {
                TogglePanel(view);
            }
        }

        public static void Destroy()
        {
            GuideWindow.Close();
            UnifiedButton.Destroy();
            TrafficStationToggle.Destroy();
            foreach (IconItem item in IconPool)
            {
                if (item.Sprite != null) { Object.Destroy(item.Sprite.gameObject); }
                if (item.Label != null) { Object.Destroy(item.Label.gameObject); }
            }
            IconPool.Clear();

            foreach (UITextureSprite arrow in ArrowPool)
            {
                if (arrow != null) { Object.Destroy(arrow.gameObject); }
            }
            ArrowPool.Clear();
            selectedId = 0;

            if (button != null) { Object.Destroy(button.gameObject); button = null; }
            if (panel != null) { Object.Destroy(panel.gameObject); panel = null; }
            dragging = false;

            Icons.Release();
        }
    }
}