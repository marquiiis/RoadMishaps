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
        public const string Version = "1.2.0";

        private const string GuideUrl = "https://drive.google.com/file/d/1yLTgfZKbuPrXhw2HXNPziqKv0CeMn51b/view?usp=sharing";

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
            UIHelperBase language = helper.AddGroup(Lang.Get(Txt.GroupLanguage));
            language.AddDropdown(Lang.Get(Txt.Language), Lang.DropdownNames(), Settings.Language.value, i =>
            {
                Settings.Language.value = i;
                ModUI.ResetPanel();
            });
            language.AddSpace(10);
            language.AddButton(Lang.Get(Txt.Guide), () => Application.OpenURL(GuideUrl));
            language.AddSpace(10);

            UIHelperBase mode = helper.AddGroup(Lang.Get(Txt.GroupMode));
            AddToggle(mode, Txt.ModEnabled, Settings.ModEnabled);

            UIHelperBase freq = helper.AddGroup(Lang.Get(Txt.GroupFrequency));
            AddNumber(freq, Txt.Interval, Settings.IntervalSeconds, Settings.MinIntervalSeconds, Settings.MaxIntervalSeconds);
            AddNumber(freq, Txt.MaxAccidents, Settings.MaxAccidents, 1, 5);
            AddNumber(freq, Txt.BreakdownChance, Settings.BreakdownChance, 0, 100);
            AddNumber(freq, Txt.CrashChance, Settings.CrashChance, 0, 100);
            AddNumber(freq, Txt.SeriousChance, Settings.SeriousChance, 0, 100);

            UIHelperBase rescue = helper.AddGroup(Lang.Get(Txt.GroupRescue));
            AddNumber(rescue, Txt.PoliceCars, Settings.PoliceCars, 1, 4);
            AddNumber(rescue, Txt.Ambulances, Settings.Ambulances, 1, 4);
            AddNumber(rescue, Txt.FireTrucks, Settings.FireTrucks, 1, 4);
            AddToggle(rescue, Txt.PaidExtraVehicle, Settings.PaidExtraVehicle);
            AddToggle(rescue, Txt.PatrolResponse, Settings.PatrolResponse);
            AddToggle(rescue, Txt.GhostMode, Settings.GhostMode);
            AddNumber(rescue, Txt.FlipChance, Settings.FlipChance, 0, 100);
            AddNumber(rescue, Txt.Deadline, Settings.RescueDeadlineSeconds, 60, 600);
            AddNumber(rescue, Txt.ClearTime, Settings.ClearSeconds, 20, 300);
            AddNumber(rescue, Txt.StopDistance, Settings.StopDistance, 15, 60);

            UIHelperBase money = helper.AddGroup(Lang.Get(Txt.GroupMoney));
            AddChoice(money, Lang.Get(Txt.GameMode), new[] { Lang.Get(Txt.ModeSandbox), Lang.Get(Txt.ModeSimulated) },
                Settings.GameMode);
            AddNumber(money, Txt.Reward, Settings.RewardAmount, 0, 100000);
            AddNumber(money, Txt.Penalty, Settings.PenaltyAmount, 0, 200000);

            UIHelperBase view = helper.AddGroup(Lang.Get(Txt.GroupDisplay));
            AddToggle(view, Txt.ChirperAlerts, Settings.ChirperAlerts);
            AddToggle(view, Txt.VisualEffects, Settings.VisualEffects);
            AddToggle(view, Txt.ShowButton, Settings.ShowButton);

            UIHelperBase pullOver = helper.AddGroup(Lang.Get(Txt.GroupPullOver));
            AddToggle(pullOver, Txt.GiveWay, Settings.GiveWay);
            AddToggle(pullOver, Txt.PullOverOneByOne, Settings.PullOverOneByOne);

            // parada policial (beta) - tirei do menu ate ficar bom
            //UIHelperBase beta = helper.AddGroup(Lang.Get(Txt.GroupBeta));
            //UIComponent stops = AddToggle(beta, Txt.PoliceStops, Settings.PoliceStops, Settings.PoliceStopsAvailable);
            //UIComponent chance = AddNumber(beta, Txt.PoliceStopChance, Settings.PoliceStopChance, 0, 100);
            //if (stops != null)
            //{
            //    stops.isEnabled = Settings.PoliceStopsAvailable;
            //}
            //if (chance != null)
            //{
            //    chance.isEnabled = Settings.PoliceStopsAvailable;
            //}

            UIHelperBase debug = helper.AddGroup(Lang.Get(Txt.GroupDebug));
            AddToggle(debug, Txt.DebugLog, Settings.DebugLog);
            debug.AddButton(Lang.Get(Txt.ForceAccident), () => AccidentThreading.ForceNow = true);
        }

        private static void AddToggle(UIHelperBase group, Txt label, SavedBool setting)
        {
            AddToggle(group, label, setting, true);
        }

        private static UIComponent AddToggle(UIHelperBase group, Txt label, SavedBool setting, bool available)
        {
            UICheckBox box = group.AddCheckbox(Lang.Get(label), available && setting.value, v =>
            {
                setting.value = v;
                SyncControls();
            }) as UICheckBox;
            if (box != null && available)
            {
                Refreshers.Add(() =>
                {
                    if (box == null) return false;
                    box.isChecked = setting.value;
                    return true;
                });
            }
            group.AddSpace(10);
            return box;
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

        private static UIComponent AddNumber(UIHelperBase group, Txt label, SavedInt setting, int min, int max)
        {
            UITextField field = null;
            field = group.AddTextfield(
                Lang.Get(label) + " " + Lang.Get(Txt.Range, min, max),
                setting.value.ToString(),
                text => ApplyNumber(text, null, setting, min, max),
                text => ApplyNumber(text, field, setting, min, max)) as UITextField;
            if (field != null)
            {
                field.numericalOnly = true;
                Refreshers.Add(() =>
                {
                    if (field == null) return false;
                    if (!field.hasFocus) field.text = setting.value.ToString();
                    return true;
                });
            }
            group.AddSpace(10);
            return field;
        }

        private static void ApplyNumber(string text, UITextField field, SavedInt setting, int min, int max)
        {
            int v;
            if (int.TryParse(text, out v))
            {
                setting.value = Mathf.Clamp(v, min, max);
            }
            if (field != null)
            {
                field.text = setting.value.ToString();
            }
            SyncControls();
        }

        private static void AddChoice(UIHelperBase group, string label, string[] options, SavedInt setting)
        {
            UIDropDown dropdown = group.AddDropdown(label, options, setting.value, i =>
            {
                setting.value = i;
                SyncControls();
            }) as UIDropDown;
            if (dropdown != null)
            {
                Refreshers.Add(() =>
                {
                    if (dropdown == null) return false;
                    dropdown.selectedIndex = setting.value;
                    return true;
                });
            }
            group.AddSpace(10);
        }
    }
}
