using System.Collections.Generic;
using ColossalFramework;
using ColossalFramework.UI;
using UnityEngine;

namespace RoadMishaps
{
    public static class OccurrenceList
    {
        private const float RowHeight = 44f;
        private const float RowGap = 6f;
        private const float IconSize = 30f;
        private const float TimeWidth = 50f;
        private const float TextLeft = 48f;
        private const int MaxTitle = 44;

        private static readonly List<AccidentMark> Marks = new List<AccidentMark>();
        private static readonly List<UIPanel> Rows = new List<UIPanel>();
        private static readonly List<ushort> Follows = new List<ushort>();
        private static readonly Dictionary<int, float> Seconds = new Dictionary<int, float>();
        private static readonly List<int> Gone = new List<int>();

        private static UIPanel list;
        private static UILabel empty;
        private static float width;

        public static void Build(UIPanel page, float pageWidth)
        {
            width = pageWidth;
            Rows.Clear();
            Follows.Clear();

            UILabel heading = OptionStyle.Label(page, Lang.Get(Txt.HappeningNow), 0.9f, OptionStyle.Accent);
            heading.isInteractive = false;

            list = page.AddUIComponent<UIPanel>();
            list.width = width;
            list.height = RowHeight;

            empty = OptionStyle.Label(list, Lang.Get(Txt.NothingNow), OptionStyle.TextScale, OptionStyle.Muted);
            empty.relativePosition = new Vector3(4f, 12f);
            empty.isInteractive = false;
        }

        public static void Update(float dt)
        {
            if (list == null)
            {
                return;
            }

            Marks.Clear();
            lock (Accidents.IconLock)
            {
                Marks.AddRange(Accidents.IconMarks);
            }
            Count(dt);

            while (Rows.Count < Marks.Count)
            {
                NewRow();
            }

            for (int i = 0; i < Rows.Count; i++)
            {
                bool shown = i < Marks.Count;
                Rows[i].isVisible = shown;
                if (shown)
                {
                    Fill(i, Marks[i]);
                }
            }

            empty.isVisible = Marks.Count == 0;
            list.height = Marks.Count == 0 ? RowHeight : Marks.Count * (RowHeight + RowGap) - RowGap;
        }

        private static void Count(float dt)
        {
            bool paused = Singleton<SimulationManager>.instance.SimulationPaused;
            Gone.Clear();
            foreach (int id in Seconds.Keys)
            {
                if (!Marks.Exists(m => m.Id == id))
                {
                    Gone.Add(id);
                }
            }
            foreach (int id in Gone)
            {
                Seconds.Remove(id);
            }

            foreach (AccidentMark mark in Marks)
            {
                float seconds;
                Seconds.TryGetValue(mark.Id, out seconds);
                Seconds[mark.Id] = paused ? seconds : seconds + dt;
            }
        }

        private static void NewRow()
        {
            int index = Rows.Count;
            UIPanel row = OptionStyle.Box(list, OptionStyle.Card);
            row.size = new Vector2(width, RowHeight);
            row.relativePosition = new Vector3(0f, index * (RowHeight + RowGap));
            row.eventClick += (c, p) =>
            {
                ushort follow = Follows[index];
                if (follow != 0 && Vehicles.IsAlive(follow))
                {
                    Notifier.FocusCamera(Vehicles.Buffer[follow].GetLastFramePosition(), follow);
                }
                p.Use();
            };

            UITextureSprite icon = row.AddUIComponent<UITextureSprite>();
            icon.name = "Icon";
            icon.size = new Vector2(IconSize, IconSize);
            icon.relativePosition = new Vector3(9f, (RowHeight - IconSize) * 0.5f);
            icon.isInteractive = false;

            UILabel title = OptionStyle.Label(row, "", OptionStyle.TextScale, OptionStyle.Text);
            title.name = "Title";
            title.relativePosition = new Vector3(TextLeft, 6f);
            title.isInteractive = false;

            UILabel line = OptionStyle.Label(row, "", 0.72f, OptionStyle.Muted);
            line.name = "Line";
            line.relativePosition = new Vector3(TextLeft, 25f);
            line.isInteractive = false;

            UILabel time = OptionStyle.Label(row, "", 0.75f, OptionStyle.Muted);
            time.name = "Time";
            time.autoSize = false;
            time.size = new Vector2(TimeWidth, 16f);
            time.textAlignment = UIHorizontalAlignment.Right;
            time.relativePosition = new Vector3(width - TimeWidth - 10f, (RowHeight - 16f) * 0.5f);
            time.isInteractive = false;

            Rows.Add(row);
            Follows.Add(0);
        }

        private static void Fill(int index, AccidentMark mark)
        {
            UIPanel row = Rows[index];
            Follows[index] = mark.Follow;

            UITextureSprite icon = row.Find<UITextureSprite>("Icon");
            Texture2D texture = Icons.For(mark);
            if (icon.texture != texture)
            {
                icon.texture = texture;
            }

            string road = RoadName(mark);
            string title = road.Length > 0 ? Kind(mark) + " · " + road : Kind(mark);
            row.Find<UILabel>("Title").text = title.Length > MaxTitle ? title.Substring(0, MaxTitle - 3) + "..." : title;
            row.Find<UILabel>("Line").text = Line(mark);

            float seconds;
            Seconds.TryGetValue(mark.Id, out seconds);
            int total = Mathf.FloorToInt(seconds);
            row.Find<UILabel>("Time").text = (total / 60) + ":" + (total % 60).ToString("00");
            row.tooltip = Lang.Get(mark.IsWarning ? Txt.WatchWarning : mark.IsTrafficStop ? Txt.WatchStop : Txt.LineWatch);
        }

        private static string Kind(AccidentMark mark)
        {
            if (mark.IsWarning)
            {
                return Lang.Get(Txt.KindWarning);
            }
            if (mark.IsTrafficStop)
            {
                return Lang.Get(mark.StopFleeing ? Txt.KindChase : Txt.KindStop);
            }
            switch (mark.Level)
            {
                case AccidentLevel.Breakdown: return Lang.Get(Txt.KindBreakdown);
                case AccidentLevel.Crash: return Lang.Get(Txt.KindCrash);
                default: return Lang.Get(Txt.KindSerious);
            }
        }

        private static string Line(AccidentMark mark)
        {
            if (mark.IsWarning)
            {
                return Lang.Get(Txt.LineWatch);
            }
            if (mark.IsTrafficStop)
            {
                return Lang.Get(mark.StopFleeing ? Txt.LineFleeing : mark.StopPulled ? Txt.LinePulled : Txt.LineFollowing);
            }
            if (mark.Heading > 0)
            {
                return Lang.Get(Txt.LineOnTheWay, mark.Heading);
            }
            return Lang.Get(mark.OnScene > 0 ? Txt.LineAtScene : Txt.LineWaiting);
        }

        private static string RoadName(AccidentMark mark)
        {
            ushort segment = mark.Segment;
            PathUnit.Position pos;
            if (segment == 0 && mark.Follow != 0 && Vehicles.IsAlive(mark.Follow) &&
                Vehicles.TryGetPathPosition(mark.Follow, out pos))
            {
                segment = pos.m_segment;
            }
            if (segment == 0)
            {
                return "";
            }
            string name = Singleton<NetManager>.instance.GetSegmentName(segment);
            return name ?? "";
        }
    }
}
