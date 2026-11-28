using System.Collections.Generic;
using ColossalFramework;

namespace RoadMishaps
{
    public static class TrafficStations
    {
        private static readonly HashSet<ushort> Ids = new HashSet<ushort>();

        public static int Count
        {
            get { return Ids.Count; }
        }

        public static bool Contains(ushort building)
        {
            return building != 0 && Ids.Contains(building);
        }

        public static void Set(ushort building, bool traffic)
        {
            if (traffic && CanUse(building))
            {
                Ids.Add(building);
            }
            else
            {
                Ids.Remove(building);
            }
            Settings.Log("Police station " + building + (traffic ? " now only answers traffic incidents." : " answers every call again."));
        }

        public static bool HasUsable()
        {
            foreach (ushort id in Ids)
            {
                if (CanUse(id))
                {
                    return true;
                }
            }
            return false;
        }

        public static void Forget(ushort building)
        {
            Ids.Remove(building);
        }

        public static bool CanUse(ushort building)
        {
            if (building == 0)
            {
                return false;
            }
            Building b = Singleton<BuildingManager>.instance.m_buildings.m_buffer[building];
            BuildingInfo info = b.Info;
            return Dispatcher.IsUsableBuilding(b) && info.m_class.m_service == ItemClass.Service.PoliceDepartment &&
                   info.m_class.m_level < ItemClass.Level.Level4 && !(info.m_buildingAI is HelicopterDepotAI);
        }

        public static ushort[] ToArray()
        {
            Ids.RemoveWhere(id => !CanUse(id));
            ushort[] result = new ushort[Ids.Count];
            Ids.CopyTo(result);
            return result;
        }

        public static void Load(ushort[] buildings)
        {
            Ids.Clear();
            foreach (ushort building in buildings)
            {
                if (building != 0)
                {
                    Ids.Add(building);
                }
            }
            if (Ids.Count > 0)
            {
                Settings.Log("Traffic police stations: " + Ids.Count + ".");
            }
        }

        public static void Clear()
        {
            Ids.Clear();
        }
    }
}
