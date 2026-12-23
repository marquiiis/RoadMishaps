using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class Patrols
    {
        private const Vehicle.Flags Required = Vehicle.Flags.Created | Vehicle.Flags.Spawned;
        private const Vehicle.Flags Unavailable = Vehicle.Flags.Deleted | Vehicle.Flags.GoingBack |
                                                  Vehicle.Flags.Stopped | Vehicle.Flags.Emergency2 |
                                                  Vehicle.Flags.WaitingPath;

        public static ushort Nearest(Vector3 pos, bool trafficOnly, out float bestSqr)
        {
            BuildingManager bm = Singleton<BuildingManager>.instance;
            Building[] bs = bm.m_buildings.m_buffer;
            Vehicle[] vs = Vehicles.Buffer;
            FastList<ushort> list = bm.GetServiceBuildings(ItemClass.Service.PoliceDepartment);
            ushort best = 0;
            bestSqr = float.MaxValue;

            for (int n = 0; n < list.m_size; n++)
            {
                ushort station = list.m_buffer[n];
                if (station == 0 || (trafficOnly && !TrafficStations.Contains(station)))
                {
                    continue;
                }

                int guard = 0;
                for (ushort v = bs[station].m_ownVehicles; v != 0 && guard++ < 1000; v = vs[v].m_nextOwnVehicle)
                {
                    if (!IsOnPatrol(v, ref vs[v]))
                    {
                        continue;
                    }
                    float sqr = (vs[v].GetLastFramePosition() - pos).sqrMagnitude;
                    if (sqr < bestSqr)
                    {
                        bestSqr = sqr;
                        best = v;
                    }
                }
            }
            return best;
        }

        public static int Count(bool trafficOnly)
        {
            BuildingManager bm = Singleton<BuildingManager>.instance;
            Building[] bs = bm.m_buildings.m_buffer;
            Vehicle[] vs = Vehicles.Buffer;
            FastList<ushort> list = bm.GetServiceBuildings(ItemClass.Service.PoliceDepartment);
            int count = 0;
            for (int n = 0; n < list.m_size; n++)
            {
                ushort station = list.m_buffer[n];
                if (station == 0 || (trafficOnly && !TrafficStations.Contains(station)))
                {
                    continue;
                }

                int guard = 0;
                for (ushort v = bs[station].m_ownVehicles; v != 0 && guard++ < 1000; v = vs[v].m_nextOwnVehicle)
                {
                    if (IsOnPatrol(v, ref vs[v]))
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        private static bool IsOnPatrol(ushort id, ref Vehicle v)
        {
            return (v.m_flags & Required) == Required && (v.m_flags & Unavailable) == 0 &&
                   v.m_sourceBuilding != 0 && v.m_transferSize == 0 && v.m_leadingVehicle == 0 &&
                   !Vehicles.IsBusy(id) && !Vehicles.Held[id] && Dispatcher.IsRightVehicle(v.Info, ServiceKind.Police);
        }
    }
}
