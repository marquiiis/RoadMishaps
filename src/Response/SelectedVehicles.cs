using System.Reflection;
using ColossalFramework;
using ColossalFramework.Math;
using ColossalFramework.Plugins;

namespace RoadMishaps
{
    public static class SelectedVehicles
    {
        private const string SelectorType = "VehicleSelector.StartTransferPatches";
        private const string SelectorMethod = "ChooseVehicleType";

        private static MethodInfo choose;
        private static bool searched;

        public static VehicleInfo Pick(ushort building, ItemClass c, TransferManager.TransferReason reason)
        {
            MethodInfo method = Find();
            if (method == null)
            {
                return null;
            }

            SimulationManager sim = Singleton<SimulationManager>.instance;
            object[] args =
            {
                Singleton<VehicleManager>.instance, sim.m_randomizer, c.m_service, c.m_subService, c.m_level,
                VehicleInfo.VehicleType.Car, building, reason
            };
            VehicleInfo info = method.Invoke(null, args) as VehicleInfo;
            sim.m_randomizer = (Randomizer)args[1];
            return info;
        }

        private static MethodInfo Find()
        {
            if (searched)
            {
                return choose;
            }
            searched = true;

            foreach (PluginManager.PluginInfo plugin in PluginManager.instance.GetPluginsInfo())
            {
                if (!plugin.isEnabled)
                {
                    continue;
                }
                foreach (Assembly assembly in plugin.GetAssemblies())
                {
                    System.Type type = assembly.GetType(SelectorType);
                    MethodInfo method = type == null ? null : type.GetMethod(SelectorMethod, BindingFlags.Public | BindingFlags.Static);
                    if (method != null && method.GetParameters().Length == 8)
                    {
                        choose = method;
                        Settings.Log("Vehicle Selector found: station vehicle choices are used.");
                        return choose;
                    }
                }
            }
            return null;
        }
    }
}
