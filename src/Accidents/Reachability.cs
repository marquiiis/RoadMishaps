using System;
using System.Collections.Generic;
using ColossalFramework;

namespace RoadMishaps
{
    public static class Reachability
    {
        private const int RefreshMs = 5000;

        private static readonly HashSet<ushort> StationSegments = new HashSet<ushort>();
        private static int refreshedAt;
        private static bool refreshed;
        private static int[] seen;
        private static int seenStamp;
        private static int[] queue;

        public static void Reset()
        {
            refreshed = false;
            StationSegments.Clear();
        }

        public static bool IsServiceable(ushort vehicle)
        {
            PathUnit.Position pos;
            if (!Vehicles.TryGetPathPosition(vehicle, out pos) || pos.m_segment == 0)
            {
                return false;
            }

            RefreshStations();
            return StationSegments.Count > 0 && Reaches(pos.m_segment);
        }

        private static void RefreshStations()
        {
            int now = Environment.TickCount;
            if (refreshed && now >= refreshedAt && now - refreshedAt < RefreshMs)
            {
                return;
            }

            refreshed = true;
            refreshedAt = now;
            StationSegments.Clear();

            AddStations(ItemClass.Service.HealthCare);
            AddStations(ItemClass.Service.FireDepartment);
        }

        private static void AddStations(ItemClass.Service service)
        {
            BuildingManager bm = Singleton<BuildingManager>.instance;
            Building[] bs = bm.m_buildings.m_buffer;
            FastList<ushort> list = bm.GetServiceBuildings(service);
            for (int n = 0; n < list.m_size; n++)
            {
                ushort i = list.m_buffer[n];
                if (i == 0 || !Dispatcher.IsUsableBuilding(bs[i]) || bs[i].m_accessSegment == 0)
                {
                    continue;
                }

                bool match = StationCapacity.Of(bs[i].Info, ServiceKind.Fire) > 0 ||
                             StationCapacity.Of(bs[i].Info, ServiceKind.Ambulance) > 0;
                if (match)
                {
                    StationSegments.Add(bs[i].m_accessSegment);
                }
            }
        }

        // procura de tras pra frente: sai do acidente e volta pelas ruas ate achar um hospital ou bombeiro
        private static bool Reaches(ushort start)
        {
            NetManager nm = Singleton<NetManager>.instance;
            NetSegment[] segs = nm.m_segments.m_buffer;
            NetNode[] nodes = nm.m_nodes.m_buffer;

            if (seen == null || seen.Length != segs.Length)
            {
                seen = new int[segs.Length];
                queue = new int[segs.Length];
                seenStamp = 0;
            }
            seenStamp++;

            int head = 0;
            int tail = 0;
            queue[tail++] = start;
            seen[start] = seenStamp;

            while (head < tail)
            {
                ushort s = (ushort)queue[head++];
                if (StationSegments.Contains(s))
                {
                    return true;
                }

                for (int end = 0; end < 2; end++)
                {
                    bool atStart = end == 0;
                    ushort node = atStart ? segs[s].m_startNode : segs[s].m_endNode;
                    if (node == 0 || (nodes[node].m_flags & NetNode.Flags.Created) == 0 || !HasLane(segs, s, atStart))
                    {
                        continue;
                    }

                    for (int i = 0; i < 8; i++)
                    {
                        ushort next = nodes[node].GetSegment(i);
                        if (next == 0 || next == s || seen[next] == seenStamp || !IsDrivable(segs, next) ||
                            !HasLane(segs, next, segs[next].m_startNode != node))
                        {
                            continue;
                        }
                        seen[next] = seenStamp;
                        queue[tail++] = next;
                    }
                }
            }
            return false;
        }

        private static bool HasLane(NetSegment[] segs, ushort s, bool towardEnd)
        {
            NetInfo info = segs[s].Info;
            if (info == null || info.m_lanes == null)
            {
                return false;
            }

            bool inverted = (segs[s].m_flags & NetSegment.Flags.Invert) != 0;
            NetInfo.Direction want = towardEnd ? NetInfo.Direction.Forward : NetInfo.Direction.Backward;
            foreach (NetInfo.Lane lane in info.m_lanes)
            {
                if ((lane.m_vehicleType & VehicleInfo.VehicleType.Car) == 0)
                {
                    continue;
                }
                NetInfo.Direction dir = inverted ? NetInfo.InvertDirection(lane.m_finalDirection) : lane.m_finalDirection;
                if ((dir & want) != 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsDrivable(NetSegment[] segs, ushort s)
        {
            if ((segs[s].m_flags & NetSegment.Flags.Created) == 0)
            {
                return false;
            }

            NetInfo info = segs[s].Info;
            if (info == null || info.m_lanes == null)
            {
                return false;
            }

            foreach (NetInfo.Lane lane in info.m_lanes)
            {
                if ((lane.m_vehicleType & VehicleInfo.VehicleType.Car) != 0)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
