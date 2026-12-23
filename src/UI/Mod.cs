using System;
using System.Collections.Generic;
using CitiesHarmony.API;
using ColossalFramework;
using ColossalFramework.UI;
using ICities;
using UnityEngine;

namespace RoadMishaps
{
    public class Mod : IUserMod
    {
        public const string Version = "1.2.1";


        private const string GroupPrefix = "Road Mishaps - ";
        private const float LanguageWidth = 220f;
        private const float ModeWidth = 150f;

        private static readonly List<Func<bool>> Refreshers = new List<Func<bool>>();
        private static bool syncing;

        public string Name
        {
            get { return "Road Mishaps " + Version; }
        }

        public string Description
        {
            get { return Lang.Get(Txt.Description); }
        }

        public void OnEnabled()
        {
            Settings.EnsureFile();
            Settings.Log("Version " + Version + " enabled.");
            HarmonyHelper.DoOnHarmonyReady(Patcher.Apply);
        }

        public void OnDisabled()
        {
            if (HarmonyHelper.IsHarmonyInstalled)
            {
                Patcher.Remove();
            }
        }

        public void OnSettingsUI(UIHelperBase helper)
        {
            BuildSettings(helper);
        }

        public static void BuildSettings(UIHelperBase helper)
        {
            Fill(OptionTabs.Create(helper));
        }

        public static void Fill(OptionTabs tabs)
        {
            tabs.AddTab(Lang.Get(Txt.TabEmergency));
            OptionCard freq = tabs.AddCard(Title(Txt.GroupFrequency));
            Number(freq, Txt.Interval, "s", Settings.IntervalSeconds, Settings.MinIntervalSeconds, Settings.MaxIntervalSeconds);
            Number(freq, Txt.MaxAccidents, "1-5", Settings.MaxAccidents, 1, 5);
            Number(freq, Txt.BreakdownChance, "%", Settings.BreakdownChance, 0, 100);
            Number(freq, Txt.CrashChance, "%", Settings.CrashChance, 0, 100);
            Number(freq, Txt.SeriousChance, "%", Settings.SeriousChance, 0, 100);
            Number(freq, Txt.WarnSeconds, "s", Settings.WarnSeconds, 0, 30);

            OptionCard rescue = tabs.AddCard(Title(Txt.GroupRescue));
            Number(rescue, Txt.PoliceCars, "1-4", Settings.PoliceCars, 1, 4);
            Number(rescue, Txt.Ambulances, "1-4", Settings.Ambulances, 1, 4);
            Number(rescue, Txt.FireTrucks, "1-4", Settings.FireTrucks, 1, 4);
            Number(rescue, Txt.FlipChance, "%", Settings.FlipChance, 0, 100);
            Number(rescue, Txt.Deadline, "s", Settings.RescueDeadlineSeconds, 60, 600);
            Number(rescue, Txt.ClearTime, "s", Settings.ClearSeconds, 20, 300);
            Number(rescue, Txt.StopDistance, "m", Settings.StopDistance, 15, 60);
            rescue.AddToggle(Lang.Get(Txt.PaidExtraVehicle), Settings.PaidExtraVehicle);
            rescue.AddToggle(Lang.Get(Txt.PatrolResponse), Settings.PatrolResponse);
            rescue.AddToggle(Lang.Get(Txt.GhostMode), Settings.GhostMode);

            OptionCard pullOver = tabs.AddCard(Title(Txt.GroupPullOver));
            pullOver.AddToggle(Lang.Get(Txt.GiveWay), Settings.GiveWay);
            OptionCard.DependsOn(pullOver.AddToggle(Lang.Get(Txt.PullOverOneByOne), Settings.PullOverOneByOne),
                () => Settings.GiveWay.value);
            OptionCard.DependsOn(pullOver.AddToggle(Lang.Get(Txt.AccidentPriority), Settings.AccidentPriority),
                () => Settings.GiveWay.value);

            tabs.AddTab(Lang.Get(Txt.TabPolice));
            OptionCard stops = tabs.AddCard(Title(Txt.GroupBeta));
            stops.AddToggle(Lang.Get(Txt.PoliceStops), Settings.PoliceStops);
            Func<bool> stopsOn = () => Settings.PoliceStops.value;
            OptionCard.DependsOn(Number(stops, Txt.PoliceStopChance, "%", Settings.PoliceStopChance, 0, 100), stopsOn);
            OptionCard.DependsOn(Number(stops, Txt.PoliceStopFollow, "s", Settings.PoliceStopFollowSeconds, 1, 20), stopsOn);
            OptionCard.DependsOn(Number(stops, Txt.PoliceStopWait, "s", Settings.PoliceStopWaitSeconds, 1, 20), stopsOn);
            OptionCard.DependsOn(Number(stops, Txt.PoliceChaseChance, "%", Settings.PoliceChaseChance, 0, 100), stopsOn);

            tabs.AddTab(Title(Txt.GroupMoney));
            OptionCard money = tabs.AddCard(Title(Txt.GroupMoney));
            money.AddChoice(Lang.Get(Txt.GameMode), new[] { Lang.Get(Txt.ModeSandbox), Lang.Get(Txt.ModeSimulated) },
                Settings.GameMode, ModeWidth, null);
            Func<bool> simulated = () => Settings.GameMode.value == 1;
            OptionCard.DependsOn(Number(money, Txt.Reward, "", Settings.RewardAmount, 0, 100000), simulated);
            OptionCard.DependsOn(Number(money, Txt.Penalty, "", Settings.PenaltyAmount, 0, 200000), simulated);

            tabs.AddTab(Lang.Get(Txt.TabSettings));
            OptionCard language = tabs.AddCard(Title(Txt.GroupLanguage));
            language.AddChoice(Lang.Get(Txt.Language), Lang.DropdownNames(), Settings.Language, LanguageWidth,
                ModUI.ResetPanel);
            language.AddButton(Lang.Get(Txt.Guide), GuideWindow.Open);

            OptionCard mode = tabs.AddCard(Title(Txt.GroupMode));
            mode.AddToggle(Lang.Get(Txt.ModEnabled), Settings.ModEnabled);

            OptionCard view = tabs.AddCard(Title(Txt.GroupDisplay));
            view.AddToggle(Lang.Get(Txt.ChirperAlerts), Settings.ChirperAlerts);
            view.AddToggle(Lang.Get(Txt.VisualEffects), Settings.VisualEffects);
            view.AddToggle(Lang.Get(Txt.ShowButton), Settings.ShowButton);

            OptionCard debug = tabs.AddCard(Title(Txt.GroupDebug));
            debug.AddToggle(Lang.Get(Txt.DebugLog), Settings.DebugLog);
            debug.AddButton(Lang.Get(Txt.ForceAccident), () => AccidentThreading.ForceNow = true);

            tabs.Finish();
        }

        public static string Title(Txt group)
        {
            string text = Lang.Get(group);
            return text.StartsWith(GroupPrefix) ? text.Substring(GroupPrefix.Length) : text;
        }

        private static UIComponent Number(OptionCard card, Txt label, string unit, SavedInt setting, int min, int max)
        {
            string text = Lang.Get(label);
            return card.AddNumber(unit.Length > 0 ? WithoutUnit(text) : text, unit, Lang.Get(Txt.Range, min, max), setting, min, max);
        }

        private static string WithoutUnit(string text)
        {
            int open = Math.Max(text.LastIndexOf('('), text.LastIndexOf('（'));
            bool closed = text.EndsWith(")") || text.EndsWith("）");
            return open > 0 && closed ? text.Substring(0, open).TrimEnd() : text;
        }

        public static void OnSync(Func<bool> refresh)
        {
            Refreshers.Add(refresh);
        }

        public static void SyncControls()
        {
            if (syncing)
            {
                return;
            }
            syncing = true;
            Refreshers.RemoveAll(refresh => !refresh());
            syncing = false;
        }
    }
}
