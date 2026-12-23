using ColossalFramework.UI;
using UnityEngine;

namespace RoadMishaps
{
    public static class GuideWindow
    {
        private const float Width = 560f;
        private const float MaxHeight = 640f;
        private const float ScreenMargin = 120f;
        private const float HeaderHeight = 46f;
        private const float Pad = 16f;
        private const float BarWidth = 12f;
        private const float CloseSize = 32f;
        private const float CardPad = 12f;
        private const float BodyTop = 36f;
        private const float BodyScale = 0.85f;

        private static readonly Color32 HeaderColor = new Color32(28, 33, 39, 255);

        private static UIPanel window;

        public static void Open()
        {
            UIView view = UIView.GetAView();
            if (view == null)
            {
                return;
            }

            Close();
            Build(view);
            UIView.PushModal(window);
            window.BringToFront();
        }

        public static void Close()
        {
            if (window == null)
            {
                return;
            }
            if (UIView.GetModalComponent() == window)
            {
                UIView.PopModal();
            }
            Object.Destroy(window.gameObject);
            window = null;
        }

        private static void Build(UIView view)
        {
            Vector2 screen = view.GetScreenResolution();
            float height = Mathf.Min(MaxHeight, screen.y - ScreenMargin);

            window = view.AddUIComponent(typeof(UIPanel)) as UIPanel;
            window.name = "RoadMishapsGuide";
            window.backgroundSprite = "MenuPanel2";
            window.size = new Vector2(Width, height);
            window.relativePosition = new Vector3((screen.x - Width) * 0.5f, (screen.y - height) * 0.5f);

            UIPanel header = OptionStyle.Box(window, HeaderColor);
            header.size = new Vector2(Width, HeaderHeight);
            header.relativePosition = Vector3.zero;

            UIDragHandle drag = header.AddUIComponent<UIDragHandle>();
            drag.size = header.size;
            drag.relativePosition = Vector3.zero;
            drag.target = window;

            UILabel title = OptionStyle.Label(header, Lang.Get(Txt.GuideTitle), 1.05f, OptionStyle.White);
            title.isInteractive = false;
            title.relativePosition = new Vector3(Pad, 14f);

            UIButton close = header.AddUIComponent<UIButton>();
            close.size = new Vector2(CloseSize, CloseSize);
            close.relativePosition = new Vector3(Width - CloseSize - 8f, (HeaderHeight - CloseSize) * 0.5f);
            close.normalBgSprite = "buttonclose";
            close.hoveredBgSprite = "buttonclosehover";
            close.pressedBgSprite = "buttonclosepressed";
            close.eventClick += (c, p) =>
            {
                p.Use();
                Close();
            };

            float top = HeaderHeight + 10f;
            UIScrollablePanel scroll = window.AddUIComponent<UIScrollablePanel>();
            scroll.relativePosition = new Vector3(Pad, top);
            scroll.size = new Vector2(Width - Pad * 2f - BarWidth - 6f, height - top - Pad);
            scroll.autoLayout = true;
            scroll.autoLayoutDirection = LayoutDirection.Vertical;
            scroll.autoLayoutPadding = new RectOffset(0, 0, 0, 8);
            scroll.clipChildren = true;
            scroll.scrollWheelDirection = UIOrientation.Vertical;
            scroll.builtinKeyNavigation = true;

            UIScrollbar bar = window.AddUIComponent<UIScrollbar>();
            bar.orientation = UIOrientation.Vertical;
            bar.size = new Vector2(BarWidth, scroll.height);
            bar.relativePosition = new Vector3(Width - Pad - BarWidth, top);
            bar.incrementAmount = 50f;
            bar.minValue = 0f;

            UISlicedSprite track = bar.AddUIComponent<UISlicedSprite>();
            track.spriteName = "ScrollbarTrack";
            track.relativePosition = Vector3.zero;
            track.size = bar.size;
            bar.trackObject = track;

            UISlicedSprite thumb = track.AddUIComponent<UISlicedSprite>();
            thumb.spriteName = "ScrollbarThumb";
            thumb.relativePosition = Vector3.zero;
            thumb.size = new Vector2(BarWidth, 40f);
            bar.thumbObject = thumb;
            scroll.verticalScrollbar = bar;

            Section(scroll, Lang.Get(Txt.GuideAboutHead), Txt.GuideAbout);
            Section(scroll, Lang.Get(Txt.GuideLevelsHead), Txt.GuideLevels);
            Section(scroll, Mod.Title(Txt.GroupFrequency), Txt.GuideFrequency);
            Section(scroll, Mod.Title(Txt.GroupRescue), Txt.GuideRescue);
            Section(scroll, Mod.Title(Txt.GroupMoney), Txt.GuideMoney);
            Section(scroll, Lang.Get(Txt.GuideStationsHead), Txt.GuideStations);
            Section(scroll, Mod.Title(Txt.GroupPullOver), Txt.GuidePullOver);
            Section(scroll, Mod.Title(Txt.GroupBeta), Txt.GuideStops);
        }

        private static void Section(UIScrollablePanel scroll, string head, Txt body)
        {
            UIPanel card = OptionStyle.Box(scroll, OptionStyle.Card);
            card.width = scroll.width;

            UILabel heading = OptionStyle.Label(card, head, 1f, OptionStyle.Accent);
            heading.relativePosition = new Vector3(CardPad, CardPad);

            UILabel text = card.AddUIComponent<UILabel>();
            text.autoSize = false;
            text.wordWrap = true;
            text.autoHeight = true;
            text.textAlignment = UIHorizontalAlignment.Left;
            text.verticalAlignment = UIVerticalAlignment.Top;
            text.width = card.width - CardPad * 2f;
            text.textScale = BodyScale;
            text.textColor = OptionStyle.Text;
            text.text = Lang.Get(body);
            text.relativePosition = new Vector3(CardPad, BodyTop);
            text.eventSizeChanged += (c, s) => card.height = BodyTop + text.height + CardPad;
            card.height = BodyTop + text.height + CardPad;
        }
    }
}
