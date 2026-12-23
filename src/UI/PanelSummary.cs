using ColossalFramework.UI;
using UnityEngine;

namespace RoadMishaps
{
    public static class PanelSummary
    {
        public const float HeaderHeight = 46f;

        private const float Pad = 15f;
        private const float Gap = 8f;
        private const float IconSize = 28f;
        private const float CloseSize = 32f;
        private const float DotSize = 8f;
        private const float CardHeight = 56f;
        private const float RefreshSeconds = 0.5f;

        private static UILabel accidents;
        private static UILabel responders;
        private static UILabel stops;
        private static UILabel status;
        private static UIPanel dot;
        private static float next;
        private static float last;
        private static float statusRight;

        public static float Build(UIPanel panel)
        {
            accidents = null;
            UIPanel header = OptionStyle.Box(panel, OptionStyle.Header);
            header.size = new Vector2(panel.width, HeaderHeight);
            header.relativePosition = Vector3.zero;

            UIDragHandle drag = header.AddUIComponent<UIDragHandle>();
            drag.size = header.size;
            drag.relativePosition = Vector3.zero;
            drag.target = panel;

            UITextureSprite icon = header.AddUIComponent<UITextureSprite>();
            icon.texture = Icons.Button;
            icon.size = new Vector2(IconSize, IconSize);
            icon.relativePosition = new Vector3(Pad, (HeaderHeight - IconSize) * 0.5f);
            icon.isInteractive = false;

            UILabel title = OptionStyle.Label(header, "Road Mishaps", 1.1f, OptionStyle.White);
            title.isInteractive = false;

            UIPanel pill = OptionStyle.Box(header, OptionStyle.Pill);
            pill.isInteractive = false;
            UILabel version = OptionStyle.Label(pill, Mod.Version, 0.75f, OptionStyle.Muted);
            version.isInteractive = false;

            PropertyChangedEventHandler<Vector2> place = (c, s) =>
            {
                title.relativePosition = new Vector3(Pad + IconSize + 10f, (HeaderHeight - title.height) * 0.5f);
                pill.size = new Vector2(version.width + 16f, version.height + 6f);
                version.relativePosition = new Vector3(8f, 3f);
                pill.relativePosition = new Vector3(title.relativePosition.x + title.width + 10f, (HeaderHeight - pill.height) * 0.5f);
            };
            title.eventSizeChanged += place;
            version.eventSizeChanged += place;
            place(null, Vector2.zero);

            UIButton close = header.AddUIComponent<UIButton>();
            close.size = new Vector2(CloseSize, CloseSize);
            close.relativePosition = new Vector3(panel.width - CloseSize - 8f, (HeaderHeight - CloseSize) * 0.5f);
            close.normalBgSprite = "buttonclose";
            close.hoveredBgSprite = "buttonclosehover";
            close.pressedBgSprite = "buttonclosepressed";
            close.eventClick += (c, p) =>
            {
                panel.isVisible = false;
                UnifiedButton.SetPressed(false);
                p.Use();
            };

            status = OptionStyle.Label(header, "", 0.8f, OptionStyle.Muted);
            status.isInteractive = false;
            dot = OptionStyle.Box(header, OptionStyle.On);
            dot.size = new Vector2(DotSize, DotSize);
            dot.isInteractive = false;
            statusRight = close.relativePosition.x - 12f;
            ShowStatus();
            return HeaderHeight;
        }

        public static void AddStats(UIPanel page, float width)
        {
            UIPanel row = page.AddUIComponent<UIPanel>();
            row.size = new Vector2(width, CardHeight);

            float card = (width - Gap * 2f) / 3f;
            accidents = Card(row, Txt.StatAccidents, 0f, card, OptionStyle.Accent);
            responders = Card(row, Txt.StatResponders, card + Gap, card, OptionStyle.White);
            stops = Card(row, Txt.StatStops, (card + Gap) * 2f, card, OptionStyle.White);
            Refresh();
        }

        public static void Update(UIPanel panel)
        {
            float now = Time.realtimeSinceStartup;
            if (panel == null || !panel.isVisible || now < next)
            {
                return;
            }
            float dt = last > 0f ? Mathf.Min(now - last, 1f) : 0f;
            last = now;
            next = now + RefreshSeconds;
            ShowStatus();
            if (accidents != null)
            {
                Refresh();
            }
            OccurrenceList.Update(dt);
        }

        private static void ShowStatus()
        {
            bool on = Settings.ModEnabled.value;
            status.text = Lang.Get(on ? Txt.ModEnabled : Txt.ModDisabled);
            dot.color = on ? OptionStyle.On : OptionStyle.SwitchOff;
            status.relativePosition = new Vector3(statusRight - status.width, (HeaderHeight - status.height) * 0.5f);
            dot.relativePosition = new Vector3(status.relativePosition.x - DotSize - 6f, (HeaderHeight - DotSize) * 0.5f);
        }

        private static UILabel Card(UIPanel row, Txt name, float x, float width, Color32 color)
        {
            UIPanel card = OptionStyle.Box(row, OptionStyle.Card);
            card.size = new Vector2(width, CardHeight);
            card.relativePosition = new Vector3(x, 0f);

            UILabel caption = OptionStyle.Label(card, Lang.Get(name), 0.75f, OptionStyle.Muted);
            caption.relativePosition = new Vector3(10f, 8f);

            UILabel value = OptionStyle.Label(card, "0", 1.5f, color);
            value.relativePosition = new Vector3(10f, 24f);
            return value;
        }

        private static void Refresh()
        {
            int onTheWay = 0;
            for (int i = 1; i < Vehicles.MaxIds; i++)
            {
                if (Vehicles.Responding[i] && !Vehicles.IsAtScene((ushort)i))
                {
                    onTheWay++;
                }
            }

            accidents.text = Accidents.ActiveCount.ToString();
            responders.text = onTheWay.ToString();
            stops.text = TrafficStops.Count.ToString();
        }
    }
}
