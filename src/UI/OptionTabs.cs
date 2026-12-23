using System.Collections.Generic;
using ColossalFramework.UI;
using ICities;
using UnityEngine;

namespace RoadMishaps
{
    public class OptionTabs
    {
        private const float SideMargin = 20f;
        private const float MinWidth = 400f;
        private const float StripHeight = 40f;
        private const float PillGap = 8;
        private const float CardGap = 10f;
        private const float PageBottom = 10f;
        private const float SideButtonHeight = 32f;
        private const int SideTextPad = 12;

        private static readonly int[] Selected = new int[2];

        private readonly int mode;
        private readonly bool side;
        private readonly UIPanel strip;
        private readonly UIPanel pages;
        private readonly float cardWidth;
        private readonly List<UIButton> pills = new List<UIButton>();
        private readonly List<UIPanel> panels = new List<UIPanel>();

        private OptionTabs(UIComponent root)
        {
            float width = Mathf.Max(root.width - SideMargin, MinWidth);
            cardWidth = width;

            strip = root.AddUIComponent<UIPanel>();
            strip.size = new Vector2(width, StripHeight);
            strip.autoLayout = true;
            strip.autoLayoutDirection = LayoutDirection.Horizontal;
            strip.autoLayoutPadding = new RectOffset(0, (int)PillGap, 0, 0);

            pages = root.AddUIComponent<UIPanel>();
            pages.width = width;
        }

        private OptionTabs(UIPanel sideStrip, UIComponent root, float width)
        {
            mode = 1;
            side = true;
            cardWidth = width;
            strip = sideStrip;
            strip.autoLayout = true;
            strip.autoLayoutDirection = LayoutDirection.Vertical;
            strip.autoLayoutPadding = new RectOffset(0, 0, 0, 4);

            pages = root.AddUIComponent<UIPanel>();
            pages.width = width;
        }

        public static OptionTabs Create(UIHelperBase helper)
        {
            return new OptionTabs((UIComponent)((UIHelper)helper).self);
        }

        public static OptionTabs CreateSide(UIPanel sideStrip, UIComponent root, float width)
        {
            return new OptionTabs(sideStrip, root, width);
        }

        public float CardWidth
        {
            get { return cardWidth; }
        }

        public UIPanel AddTab(string title)
        {
            int index = pills.Count;

            UIButton pill;
            if (side)
            {
                pill = OptionStyle.Button(strip, title, new Vector2(strip.width, SideButtonHeight));
                pill.textHorizontalAlignment = UIHorizontalAlignment.Left;
                pill.textPadding = new RectOffset(SideTextPad, 4, 8, 6);
            }
            else
            {
                pill = OptionStyle.Button(strip, title, Vector2.zero);
                pill.textPadding = new RectOffset(18, 18, 8, 6);
                pill.autoSize = true;
            }
            pill.textScale = 0.95f;
            pill.eventClick += (c, p) => Select(index);
            pills.Add(pill);

            UIPanel page = pages.AddUIComponent<UIPanel>();
            page.width = pages.width;
            page.relativePosition = Vector3.zero;
            page.autoLayout = true;
            page.autoLayoutDirection = LayoutDirection.Vertical;
            page.autoLayoutPadding = new RectOffset(0, 0, 0, (int)CardGap);
            page.autoFitChildrenVertically = true;
            page.eventSizeChanged += (c, s) => Fit();
            panels.Add(page);
            return page;
        }

        public OptionCard AddCard(string title)
        {
            return new OptionCard(panels[panels.Count - 1], cardWidth, title);
        }

        public bool IsShown(UIPanel page)
        {
            return Selected[mode] < panels.Count && panels[Selected[mode]] == page;
        }

        public void Finish()
        {
            Select(Selected[mode] < panels.Count ? Selected[mode] : 0);
        }

        private void Select(int index)
        {
            Selected[mode] = index;
            for (int i = 0; i < panels.Count; i++)
            {
                bool on = i == index;
                panels[i].isVisible = on;
                OptionStyle.Paint(pills[i], on ? OptionStyle.Accent : side ? OptionStyle.Side : OptionStyle.Pill,
                    on ? OptionStyle.AccentHover : OptionStyle.PillHover, on ? OptionStyle.White : OptionStyle.Muted);
            }
            Fit();
        }

        private void Fit()
        {
            if (Selected[mode] < panels.Count)
            {
                pages.height = panels[Selected[mode]].height + PageBottom;
            }
        }
    }
}
