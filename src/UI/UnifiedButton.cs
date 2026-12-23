using System;
using ColossalFramework.Plugins;
using UnifiedUI.Helpers;
using UnityEngine;

namespace RoadMishaps
{
    public static class UnifiedButton
    {
        private const string Name = "RoadMishaps";
        private const float RetrySeconds = 2f;
        private const string ModAssembly = "UnifiedUIMod";

        private static UUICustomButton button;
        private static float nextTry;
        private static bool reported;

        public static bool Active
        {
            get { return button != null; }
        }

        public static void Create(Action<bool> onToggle)
        {
            if (button != null || Time.realtimeSinceStartup < nextTry)
            {
                return;
            }
            nextTry = Time.realtimeSinceStartup + RetrySeconds;
            bool enabled = IsUnifiedUIEnabled();
            if (!reported)
            {
                reported = true;
                Settings.Log(enabled ? "UnifiedUI found, registering the button." : "UnifiedUI is not enabled, using the floating button.");
            }
            if (!enabled)
            {
                return;
            }

            button = UUIHelpers.RegisterCustomButton(Name, null, Lang.Get(Txt.ButtonTooltip), Icons.Button, onToggle, null,
                new UUIHotKeys());
            Settings.Log(button != null ? "UnifiedUI button registered." : "UnifiedUI did not accept the button.");
        }

        private static bool IsUnifiedUIEnabled()
        {
            foreach (PluginManager.PluginInfo plugin in PluginManager.instance.GetPluginsInfo())
            {
                if (plugin.isEnabled && plugin.userModInstance != null &&
                    plugin.userModInstance.GetType().Assembly.GetName().Name == ModAssembly)
                {
                    return true;
                }
            }
            return false;
        }

        public static void SetPressed(bool pressed)
        {
            if (button != null && button.IsPressed != pressed)
            {
                button.IsPressed = pressed;
            }
        }

        public static void Destroy()
        {
            if (button != null)
            {
                button.Release();
                button = null;
            }
            nextTry = 0f;
            reported = false;
        }
    }
}
