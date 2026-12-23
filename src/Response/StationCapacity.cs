using System.Collections.Generic;
using System.Reflection;

namespace RoadMishaps
{
    public static class StationCapacity
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly Dictionary<string, FieldInfo> Cache = new Dictionary<string, FieldInfo>();

        public static int Of(BuildingInfo info, ServiceKind kind)
        {
            if (info == null || info.m_buildingAI == null)
            {
                return 0;
            }

            switch (kind)
            {
                case ServiceKind.Ambulance:
                    HospitalAI hospital = info.m_buildingAI as HospitalAI;
                    return hospital != null ? hospital.m_ambulanceCount : Reflected(info.m_buildingAI, "m_ambulanceCount");
                case ServiceKind.Police:
                    if (info.m_class.m_level >= ItemClass.Level.Level4)
                    {
                        return 0;
                    }
                    PoliceStationAI police = info.m_buildingAI as PoliceStationAI;
                    return police != null ? police.m_policeCarCount : Reflected(info.m_buildingAI, "m_policeCarCount");
                default:
                    FireStationAI fire = info.m_buildingAI as FireStationAI;
                    return fire != null ? fire.m_fireTruckCount : Reflected(info.m_buildingAI, "m_fireTruckCount");
            }
        }

        // predio de mod pode ter AI propria, ai pega o campo pelo nome
        private static int Reflected(BuildingAI ai, string name)
        {
            System.Type type = ai.GetType();
            string key = type.FullName + "." + name;
            FieldInfo field;
            if (!Cache.TryGetValue(key, out field))
            {
                field = type.GetField(name, Fields);
                if (field != null && field.FieldType != typeof(int))
                {
                    field = null;
                }
                Cache[key] = field;
                if (field != null)
                {
                    Settings.Log("Station AI " + type.Name + " is not a game station AI: using its " + name + " field.");
                }
            }
            return field == null ? 0 : (int)field.GetValue(ai);
        }
    }
}
