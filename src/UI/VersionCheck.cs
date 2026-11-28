using System.Collections.Generic;
using ColossalFramework.Plugins;

namespace RoadMishaps
{
    public static class VersionCheck
    {
        private const string ModTypeName = "RoadMishaps.Mod";

        public static void Report()
        {
            List<string> copies = new List<string>();
            foreach (PluginManager.PluginInfo plugin in PluginManager.instance.GetPluginsInfo())
            {
                if (plugin.isEnabled && plugin.userModInstance != null &&
                    plugin.userModInstance.GetType().FullName == ModTypeName)
                {
                    copies.Add(plugin.modPath);
                }
            }

            foreach (string path in copies)
            {
                Settings.Log("Active copy: " + path);
            }

            if (copies.Count > 1)
            {
                Notifier.Say(Lang.Get(Txt.Duplicates, copies.Count), true);
                return;
            }

            bool workshop = copies.Count == 1 && copies[0].Contains("workshop");
            Notifier.Say(Lang.Get(Txt.VersionActive, Mod.Version, Lang.Get(workshop ? Txt.OriginWorkshop : Txt.OriginLocal)), true);
        }
    }
}
