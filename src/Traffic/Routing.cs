using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class Routing
    {
        private const int MaxPathUnits = 8;
        private const float UndergroundDepth = 4f;
        private const float ElevatedHeight = 6f;
        private const int ApproachPositions = 3;
        private const float PastAccidentMeters = 20f;
        private const float NextLaneMeters = 1f;
        private const float InsideJunction = 8f;
        private const float OpeningAhead = 8f;
        private const float OpeningBehind = 5f;

        private static readonly List<ushort> Around = new List<ushort>();

        public static int LaneOnRoute(ushort id, ushort segment)
        {
            Vehicle[] vs = Vehicles.Buffer;
            uint unit = vs[id].m_path;
            PathUnit[] paths = Singleton<PathManager>.instance.m_pathUnits.m_buffer;
            if (unit == 0 || (paths[unit].m_pathFindFlags & PathUnit.FLAG_READY) == 0)
            {
                return -1;
            }

            for (int depth = 0; depth < MaxPathUnits && unit != 0; depth++)
            {
                for (int p = depth == 0 ? vs[id].m_pathPositionIndex >> 1 : 0; p < paths[unit].m_positionCount; p++)
                {
                    PathUnit.Position pp;
                    if (paths[unit].GetPosition(p, out pp) && pp.m_segment == segment)
                    {
                        return pp.m_lane;
                    }
                }
                unit = paths[unit].m_nextPathUnit;
            }
            return -1;
        }

        public static bool IsOnSegment(ushort id, ushort segment)
        {
            PathUnit.Position pos;
            return segment == 0 || (Vehicles.TryGetPathPosition(id, out pos) && pos.m_segment == segment);
        }

        public static bool ReachesSoon(ushort id, ushort segment)
        {
            Vehicle[] vs = Vehicles.Buffer;
            uint unit = vs[id].m_path;
            PathUnit[] paths = Singleton<PathManager>.instance.m_pathUnits.m_buffer;
            if (segment == 0 || unit == 0 || (paths[unit].m_pathFindFlags & PathUnit.FLAG_READY) == 0)
            {
                return true;
            }

            int seen = 0;
            for (int depth = 0; depth < MaxPathUnits && unit != 0; depth++)
            {
                for (int p = depth == 0 ? vs[id].m_pathPositionIndex >> 1 : 0; p < paths[unit].m_positionCount; p++)
                {
                    PathUnit.Position pp;
                    if (paths[unit].GetPosition(p, out pp) && pp.m_segment == segment)
                    {
                        return true;
                    }
                    if (++seen >= ApproachPositions)
                    {
                        return false;
                    }
                }
                unit = paths[unit].m_nextPathUnit;
            }
            return false;
        }

        public static bool IsPublicRoad(ushort segment)
        {
            NetSegment seg = Singleton<NetManager>.instance.m_segments.m_buffer[segment];
            NetInfo net = seg.Info;
            return segment != 0 && net != null && (seg.m_flags & NetSegment.Flags.Untouchable) == 0 &&
                   net.m_class.m_service == ItemClass.Service.Road && net.m_netAI is RoadBaseAI &&
                   net.name.IndexOf("parking", System.StringComparison.OrdinalIgnoreCase) < 0;
        }

        public static bool IsUnderground(Vector3 pos)
        {
            return Singleton<TerrainManager>.instance.SampleRawHeightSmooth(pos) > pos.y + UndergroundDepth;
        }

        public static bool IsElevated(Vector3 pos)
        {
            return pos.y > Singleton<TerrainManager>.instance.SampleRawHeightSmooth(pos) + ElevatedHeight;
        }

        public static bool IsSingleLane(ushort segment, byte lane)
        {
            NetSegment[] segs = Singleton<NetManager>.instance.m_segments.m_buffer;
            NetInfo net = segs[segment].Info;
            if (segment == 0 || net == null || net.m_lanes == null || lane >= net.m_lanes.Length)
            {
                return false;
            }

            NetInfo.Lane cur = net.m_lanes[lane];
            int sameDirection = 0;
            foreach (NetInfo.Lane l in net.m_lanes)
            {
                if (l.m_laneType == cur.m_laneType && l.m_direction == cur.m_direction &&
                    (l.m_vehicleType & VehicleInfo.VehicleType.Car) != 0)
                {
                    sameDirection++;
                }
            }
            return sameDirection <= 1;
        }

        public static RoadKind RoadKindOf(ushort segment, byte lane)
        {
            NetInfo net = Singleton<NetManager>.instance.m_segments.m_buffer[segment].Info;
            if (segment == 0 || net == null || net.m_lanes == null || lane >= net.m_lanes.Length)
            {
                return RoadKind.Street;
            }

            NetInfo.Lane cur = net.m_lanes[lane];
            int sameDirection = 0;
            foreach (NetInfo.Lane l in net.m_lanes)
            {
                if (l.m_laneType == cur.m_laneType && l.m_direction == cur.m_direction &&
                    (l.m_vehicleType & VehicleInfo.VehicleType.Car) != 0)
                {
                    sameDirection++;
                }
            }

            if (sameDirection < 2)
            {
                return RoadKind.Street;
            }
            return net.m_hasPedestrianLanes ? RoadKind.Avenue : RoadKind.Highway;
        }

        public static SceneShape SceneShapeOf(ushort segment, byte lane)
        {
            NetInfo net = Singleton<NetManager>.instance.m_segments.m_buffer[segment].Info;
            if (segment == 0 || net == null || net.m_lanes == null || lane >= net.m_lanes.Length)
            {
                return SceneShape.TwoWay;
            }

            NetInfo.Lane cur = net.m_lanes[lane];
            int sameDirection = 0;
            int otherDirection = 0;
            foreach (NetInfo.Lane l in net.m_lanes)
            {
                if ((l.m_vehicleType & VehicleInfo.VehicleType.Car) == 0 || l.m_laneType != cur.m_laneType)
                {
                    continue;
                }
                if (l.m_direction == cur.m_direction)
                {
                    sameDirection++;
                }
                else
                {
                    otherDirection++;
                }
            }

            if (!net.m_hasPedestrianLanes && sameDirection >= 2)
            {
                return SceneShape.Highway;
            }
            if (otherDirection == 0)
            {
                return SceneShape.OneWay;
            }
            return sameDirection >= 2 ? SceneShape.Avenue : SceneShape.TwoWay;
        }

        public static bool IsJunctionAt(ushort segment, Vector3 pos)
        {
            NetManager nm = Singleton<NetManager>.instance;
            NetNode[] nodes = nm.m_nodes.m_buffer;
            ushort startNode = nm.m_segments.m_buffer[segment].m_startNode;
            ushort endNode = nm.m_segments.m_buffer[segment].m_endNode;
            ushort node = (nodes[startNode].m_position - pos).sqrMagnitude <= (nodes[endNode].m_position - pos).sqrMagnitude
                ? startNode
                : endNode;
            return (nodes[node].m_flags & NetNode.Flags.Junction) != 0;
        }

        public static bool NearJunctionAhead(ushort id, float meters)
        {
            PathUnit.Position pos;
            if (!Vehicles.TryGetPathPosition(id, out pos))
            {
                return false;
            }

            NetManager nm = Singleton<NetManager>.instance;
            NetNode[] nodes = nm.m_nodes.m_buffer;
            Vehicle.Frame data = Vehicles.Buffer[id].GetLastFrameData();
            Vector3 forward = data.m_rotation * Vector3.forward;
            ushort[] ends = { nm.m_segments.m_buffer[pos.m_segment].m_startNode, nm.m_segments.m_buffer[pos.m_segment].m_endNode };
            foreach (ushort node in ends)
            {
                Vector3 delta = nodes[node].m_position - data.m_position;
                delta.y = 0f;
                bool ahead = delta.sqrMagnitude < meters * meters && Vector3.Dot(delta, forward) > 0f;
                bool inside = delta.sqrMagnitude < InsideJunction * InsideJunction;
                if ((nodes[node].m_flags & (NetNode.Flags.Junction | NetNode.Flags.TrafficLights)) != 0 && (ahead || inside))
                {
                    return true;
                }
            }
            return false;
        }

        public static byte CurbLaneOf(ushort segment, byte lane, Vector3 pos, Vector3 curbDir)
        {
            NetManager nm = Singleton<NetManager>.instance;
            NetInfo net = nm.m_segments.m_buffer[segment].Info;
            if (segment == 0 || net == null || net.m_lanes == null || lane >= net.m_lanes.Length)
            {
                return lane;
            }

            NetInfo.Lane cur = net.m_lanes[lane];
            byte best = lane;
            float bestSide = 0f;
            uint laneId = nm.m_segments.m_buffer[segment].m_lanes;
            for (int i = 0; i < net.m_lanes.Length && laneId != 0; i++)
            {
                NetInfo.Lane l = net.m_lanes[i];
                if (i != lane && l.m_laneType == cur.m_laneType && l.m_direction == cur.m_direction &&
                    (l.m_vehicleType & VehicleInfo.VehicleType.Car) != 0)
                {
                    Vector3 closest;
                    float offset;
                    nm.m_lanes.m_buffer[laneId].GetClosestPosition(pos, out closest, out offset);
                    float side = Vector3.Dot(closest - pos, curbDir);
                    if (side > bestSide + NextLaneMeters)
                    {
                        best = (byte)i;
                        bestSide = side;
                    }
                }
                laneId = nm.m_lanes.m_buffer[laneId].m_nextLane;
            }
            return best;
        }

        public static float CurbRoomFrom(ushort segment, byte lane, Vector3 pos, Vector3 curbDir)
        {
            NetInfo net = Singleton<NetManager>.instance.m_segments.m_buffer[segment].Info;
            byte curb = CurbLaneOf(segment, lane, pos, curbDir);
            return CurbRoom(segment, curb) + Mathf.Abs(net.m_lanes[curb].m_position - net.m_lanes[lane].m_position);
        }

        public static float CurbRoom(ushort segment, byte lane)
        {
            NetInfo net = Singleton<NetManager>.instance.m_segments.m_buffer[segment].Info;
            float edge = net.m_hasPedestrianLanes ? net.m_halfWidth - net.m_pavementWidth : net.m_halfWidth;
            return Mathf.Max(edge - Mathf.Abs(net.m_lanes[lane].m_position), 0f);
        }

        public static float LaneOffsetAt(ushort segment, byte lane, Vector3 pos, float fallback)
        {
            NetManager nm = Singleton<NetManager>.instance;
            uint laneId = nm.m_segments.m_buffer[segment].m_lanes;
            for (int i = 0; i < lane && laneId != 0; i++)
            {
                laneId = nm.m_lanes.m_buffer[laneId].m_nextLane;
            }
            if (laneId == 0)
            {
                return fallback;
            }

            Vector3 closest;
            float offset;
            nm.m_lanes.m_buffer[laneId].GetClosestPosition(pos, out closest, out offset);
            return offset;
        }

        public static int PickCorridor(Accident acc)
        {
            NetInfo net = AccidentNet(acc);
            if (net == null)
            {
                return -1;
            }
            NetInfo.Lane wreck = net.m_lanes[acc.BlockedLanes[0]];
            return ClosestLane(net, wreck, -1, wreck.m_direction, VehicleInfo.VehicleType.Car, acc);
        }

        public static bool HasCivilianLane(Accident acc)
        {
            NetInfo net = AccidentNet(acc);
            if (net == null)
            {
                return false;
            }
            NetInfo.Lane wreck = net.m_lanes[acc.BlockedLanes[0]];
            for (int i = 0; i < net.m_lanes.Length; i++)
            {
                NetInfo.Lane l = net.m_lanes[i];
                if (i != acc.CorridorLane && !acc.BlockedLanes.Contains((byte)i) && l.m_laneType == wreck.m_laneType &&
                    l.m_direction == wreck.m_direction && (l.m_vehicleType & VehicleInfo.VehicleType.Car) != 0)
                {
                    return true;
                }
            }
            return false;
        }

        public static int UseLane(ushort id, ushort segment, int lane)
        {
            Vehicle[] vs = Vehicles.Buffer;
            uint unit = vs[id].m_path;
            PathUnit[] paths = Singleton<PathManager>.instance.m_pathUnits.m_buffer;
            NetInfo net = Singleton<NetManager>.instance.m_segments.m_buffer[segment].Info;
            if (unit == 0 || net == null || lane >= net.m_lanes.Length ||
                (paths[unit].m_pathFindFlags & PathUnit.FLAG_READY) == 0)
            {
                return 0;
            }

            NetInfo.Direction direction = net.m_lanes[lane].m_direction;
            int changed = 0;
            for (int depth = 0; depth < MaxPathUnits && unit != 0; depth++)
            {
                for (int p = depth == 0 ? vs[id].m_pathPositionIndex >> 1 : 0; p < paths[unit].m_positionCount; p++)
                {
                    PathUnit.Position pp;
                    if (!paths[unit].GetPosition(p, out pp) || pp.m_segment != segment ||
                        pp.m_lane >= net.m_lanes.Length || net.m_lanes[pp.m_lane].m_direction != direction ||
                        pp.m_lane == lane)
                    {
                        continue;
                    }
                    pp.m_lane = (byte)lane;
                    paths[unit].SetPosition(p, pp);
                    changed++;
                }
                unit = paths[unit].m_nextPathUnit;
            }
            return changed;
        }

        private static NetInfo AccidentNet(Accident acc)
        {
            if (acc.Segment == 0 || acc.BlockedLanes.Count == 0)
            {
                return null;
            }
            NetSegment seg = Singleton<NetManager>.instance.m_segments.m_buffer[acc.Segment];
            NetInfo net = seg.Info;
            if ((seg.m_flags & NetSegment.Flags.Created) == 0 || net == null || net.m_lanes == null ||
                acc.BlockedLanes[0] >= net.m_lanes.Length)
            {
                return null;
            }
            return net;
        }

        public static void AvoidBlockedLanes(Accident acc)
        {
            if (acc.Segment == 0 || acc.BlockedLanes.Count == 0)
            {
                return;
            }

            NetSegment[] segs = Singleton<NetManager>.instance.m_segments.m_buffer;
            if ((segs[acc.Segment].m_flags & NetSegment.Flags.Created) == 0 || segs[acc.Segment].Info == null)
            {
                return;
            }

            NetInfo net = segs[acc.Segment].Info;
            Vehicle[] buf = Vehicles.Buffer;
            int moved = 0;

            for (int i = 1; i < buf.Length; i++)
            {
                ushort id = (ushort)i;
                if (!Vehicles.IsSpawned(buf, i) || Vehicles.IsBusy(id) || buf[i].m_path == 0)
                {
                    continue;
                }

                VehicleInfo info = buf[i].Info;
                if (info == null || !(info.m_vehicleAI is CarAI) || Vehicles.IsEmergency(info))
                {
                    continue;
                }

                moved += RerouteAroundAccident(buf, id, acc, net, info.m_vehicleType);
            }

            if (moved > 0)
            {
                Settings.Log("Lane change: " + moved + " path position(s) moved away from the accident.");
            }
        }

        private static int RerouteAroundAccident(Vehicle[] buf, ushort id, Accident acc, NetInfo net,
            VehicleInfo.VehicleType type)
        {
            PathUnit[] paths = Singleton<PathManager>.instance.m_pathUnits.m_buffer;
            uint unit = buf[id].m_path;
            if ((paths[unit].m_pathFindFlags & PathUnit.FLAG_READY) == 0)
            {
                return 0;
            }

            int start = buf[id].m_pathPositionIndex >> 1;
            int changed = 0;

            for (int depth = 0; depth < 2 && unit != 0; depth++)
            {
                for (int p = depth == 0 ? start : 0; p < paths[unit].m_positionCount; p++)
                {
                    PathUnit.Position pp;
                    if (!paths[unit].GetPosition(p, out pp))
                    {
                        break;
                    }
                    if (pp.m_segment != acc.Segment || !acc.AvoidsLane(pp.m_lane) || pp.m_lane >= net.m_lanes.Length)
                    {
                        continue;
                    }

                    bool current = depth == 0 && p == start;
                    bool alreadyPast = current &&
                        Vector3.Dot(buf[id].GetLastFramePosition() - acc.Pos, acc.Forward) > PastAccidentMeters;
                    int free = alreadyPast ? -1 : FreeLane(net, acc, pp.m_lane, type);
                    if (free >= 0 && (!current || HasOpening(buf, id, acc.Segment, free)))
                    {
                        pp.m_lane = (byte)free;
                        paths[unit].SetPosition(p, pp);
                        changed++;
                    }
                }
                unit = paths[unit].m_nextPathUnit;
            }
            return changed;
        }

        private static bool HasOpening(Vehicle[] buf, ushort id, ushort segment, int lane)
        {
            Vector3 pos = buf[id].GetLastFramePosition();
            Vector3 forward = buf[id].GetLastFrameData().m_rotation * Vector3.forward;
            forward.y = 0f;
            Vehicles.Nearby(pos, OpeningAhead, Around);
            foreach (ushort other in Around)
            {
                PathUnit.Position op;
                if (other == id || !Vehicles.TryGetPathPosition(other, out op) || op.m_segment != segment ||
                    op.m_lane != lane)
                {
                    continue;
                }

                float along = Vector3.Dot(buf[other].GetLastFramePosition() - pos, forward.normalized);
                if (along > -OpeningBehind && along < OpeningAhead)
                {
                    return false;
                }
            }
            return true;
        }

        public static int OpposingLane(NetInfo net, int lane, VehicleInfo.VehicleType type)
        {
            NetInfo.Lane cur = net.m_lanes[lane];
            if (cur.m_direction != NetInfo.Direction.Forward && cur.m_direction != NetInfo.Direction.Backward)
            {
                return -1;
            }

            NetInfo.Direction wanted = cur.m_direction == NetInfo.Direction.Forward
                ? NetInfo.Direction.Backward
                : NetInfo.Direction.Forward;
            return ClosestLane(net, cur, -1, wanted, type, null);
        }

        private static int FreeLane(NetInfo net, Accident acc, int blocked, VehicleInfo.VehicleType type)
        {
            NetInfo.Lane cur = net.m_lanes[blocked];
            return ClosestLane(net, cur, blocked, cur.m_direction, type, acc);
        }

        private static int ClosestLane(NetInfo net, NetInfo.Lane cur, int skip, NetInfo.Direction direction,
            VehicleInfo.VehicleType type, Accident acc)
        {
            int best = -1;
            float bestDist = float.MaxValue;
            for (int i = 0; i < net.m_lanes.Length; i++)
            {
                NetInfo.Lane l = net.m_lanes[i];
                if (i == skip || (acc != null && acc.AvoidsLane(i)) ||
                    l.m_laneType != cur.m_laneType || l.m_direction != direction || (l.m_vehicleType & type) == 0)
                {
                    continue;
                }

                float dist = Mathf.Abs(l.m_position - cur.m_position);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = i;
                }
            }
            return best;
        }
    }
}
