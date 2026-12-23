using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class SceneLayout
    {
        private const float SlotClearance = 4f;
        private const float PathClearance = 2.4f;
        private const float PathStep = 3f;
        private const float MaxHeightGap = 6f;
        private const float DefaultLength = 6f;
        private const float CreepMax = 90f;
        private const float CreepMin = 5f;
        private const float CreepGap = 2.5f;
        private const float CreepBehind = 6f;
        private const int MaxShifts = 8;
        private const float ShiftStep = 1.5f;
        private const float FootprintMargin = 0.3f;
        private const float NearRadius = 12f;
        private const float ParkedSpeed = 2f;
        // private const float StepsPerSecond = 3.75f;
        private const float EdgeInset = 1f;
        // private const float DefaultWidth = 2f;
        private const float JunctionMargin = 5f;
        private const float Unlimited = 1000f;
        private const float JunctionOvershoot = 12f;

        private static readonly List<ushort> Near = new List<ushort>();

        public static bool IsPathClear(ushort id, Vector3 target)
        {
            Vehicle[] buf = Vehicles.Buffer;
            Vector3 start = Vehicles.PinPos[id];
            int steps = Mathf.CeilToInt(Vector3.Distance(start, target) / PathStep);
            for (int s = 1; s <= steps; s++)
            {
                Vector3 point = Vector3.Lerp(start, target, s / (float)steps);
                Vehicles.Nearby(point, PathClearance, Near);
                foreach (ushort i in Near)
                {
                    if (i != id && Vehicles.IsSpawned(buf, i) && Mathf.Abs(buf[i].GetLastFramePosition().y - point.y) <= MaxHeightGap)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        // TODO: em curva ou ladeira as viaturas ainda ficam meio tortas
        public static Glide TemplateGlide(Accident acc, ushort id, ServiceKind kind)
        {
            int count = SceneTemplates.Count(acc.Shape, kind);
            float length = Length(id);
            float width = Vehicles.Width(id);
            int pastJunction = 0;
            int occupied = 0;
            int behind = 0;
            for (int pass = 0; pass < 2 && (pass == 0 || pastJunction > 0); pass++)
            for (int i = 0; i < count; i++)
            {
                if (acc.SlotUsed[(int)kind, i])
                {
                    continue;
                }

                SceneSlot slot = SceneTemplates.Get(acc.Shape, kind, i);
                float forward = slot.Forward - acc.SceneShift;
                float away = forward < 0f ? -1f : 1f;
                for (int s = 0; s <= MaxShifts * 2; s++)
                {
                    float shift = (s + 1) / 2 * ShiftStep * (s % 2 == 1 ? away : -away);
                    Vector3 pos;
                    Quaternion rot;
                    if (!SlotPose(acc, slot, forward + shift, pass * JunctionOvershoot, out pos, out rot))
                    {
                        pastJunction++;
                        continue;
                    }

                    Footprint print = new Footprint(pos, rot, length, width, FootprintMargin);
                    if (!IsSpotClear(acc, id, print, pos))
                    {
                        occupied++;
                        continue;
                    }

                    Glide glide = Glide.Create(id, pos, rot);
                    if (glide == null)
                    {
                        behind++;
                        continue;
                    }
                    acc.SlotUsed[(int)kind, i] = true;
                    acc.Footprints.Add(print);
                    Settings.Log(kind + " " + id + " parks in scene slot " + (i + 1) + " (" + acc.Shape + ").");
                    return glide;
                }
            }
            Settings.Log(kind + " " + id + ": no scene slot (past junction " + pastJunction + ", occupied " + occupied +
                         ", behind or too close " + behind + ").");
            return null;
        }

        public static float SceneShift(Accident acc, float front, float rear)
        {
            float ahead;
            float behind;
            RoomOnSegment(acc, out ahead, out behind);
            float least = front + JunctionMargin - ahead;
            float most = behind - JunctionMargin - rear;
            return least > most ? (least + most) * 0.5f : Mathf.Clamp(0f, least, most);
        }

        private static void RoomOnSegment(Accident acc, out float ahead, out float behind)
        {
            ahead = Unlimited;
            behind = Unlimited;
            uint laneId = WreckLane(acc);
            if (laneId == 0)
            {
                return;
            }

            NetLane lane = Singleton<NetManager>.instance.m_lanes.m_buffer[laneId];
            Vector3 p0, d0;
            lane.CalculatePositionAndDirection(acc.LaneOffset, out p0, out d0);
            bool along = Vector3.Dot(d0, acc.Forward) >= 0f;
            float toEnd = (1f - acc.LaneOffset) * lane.m_length;
            float toStart = acc.LaneOffset * lane.m_length;
            if (Routing.IsJunctionAt(acc.Segment, lane.m_bezier.Position(along ? 1f : 0f)))
            {
                ahead = along ? toEnd : toStart;
            }
            if (Routing.IsJunctionAt(acc.Segment, lane.m_bezier.Position(along ? 0f : 1f)))
            {
                behind = along ? toStart : toEnd;
            }
        }

        private static uint WreckLane(Accident acc)
        {
            NetManager nm = Singleton<NetManager>.instance;
            NetLane[] lanes = nm.m_lanes.m_buffer;
            if (acc.Segment == 0 || acc.BlockedLanes.Count == 0 ||
                (nm.m_segments.m_buffer[acc.Segment].m_flags & NetSegment.Flags.Created) == 0)
            {
                return 0;
            }

            uint laneId = nm.m_segments.m_buffer[acc.Segment].m_lanes;
            for (int i = 0; i < acc.BlockedLanes[0] && laneId != 0; i++)
            {
                laneId = lanes[laneId].m_nextLane;
            }
            return laneId != 0 && lanes[laneId].m_length >= 1f ? laneId : 0;
        }

        private static bool SlotPose(Accident acc, SceneSlot slot, float forward, float overshoot, out Vector3 pos, out Quaternion rot)
        {
            Vector3 travel;
            rot = Quaternion.identity;
            if (!LanePoint(acc, forward, overshoot, out pos, out travel))
            {
                return false;
            }

            Vector3 flat = Flat.Direction(travel, 0.0001f);
            if (flat == Vector3.zero)
            {
                flat = acc.Forward;
            }
            float curb = CurbSign();
            Vector3 right = Vector3.Cross(Vector3.up, flat) * curb;
            pos = SnapToRoad(acc, pos + right * slot.Side);
            rot = Quaternion.AngleAxis(slot.Angle * curb, Vector3.up) * Quaternion.LookRotation(Tilt(flat, travel));
            return true;
        }

        private static Vector3 SnapToRoad(Accident acc, Vector3 p)
        {
            NetManager nm = Singleton<NetManager>.instance;
            NetSegment seg = nm.m_segments.m_buffer[acc.Segment];
            if (acc.Segment == 0 || (seg.m_flags & NetSegment.Flags.Created) == 0 || seg.Info == null || seg.Info.m_lanes == null)
            {
                return p;
            }

            Vector3 q;
            float half;
            float dist;
            bool atEnd;
            if (!NearestLane(acc.Segment, p, out q, out half, out dist, out atEnd))
            {
                return p;
            }

            if (atEnd)
            {
                NetNode[] nodes = nm.m_nodes.m_buffer;
                ushort node = (nodes[seg.m_startNode].m_position - p).sqrMagnitude <= (nodes[seg.m_endNode].m_position - p).sqrMagnitude
                    ? seg.m_startNode
                    : seg.m_endNode;
                if ((nodes[node].m_flags & NetNode.Flags.Junction) != 0 || !NearestAtNode(node, acc.Segment, p, out q, out half, out dist))
                {
                    return p;
                }
            }

            if (dist <= half)
            {
                return p;
            }
            Vector3 toward = p - q;
            toward.y = 0f;
            return q + toward.normalized * Mathf.Max(half - EdgeInset, 0f);
        }

        private static bool NearestAtNode(ushort node, ushort except, Vector3 p, out Vector3 q, out float half, out float dist)
        {
            q = p;
            half = 0f;
            dist = float.MaxValue;
            NetNode n = Singleton<NetManager>.instance.m_nodes.m_buffer[node];
            for (int k = 0; k < 8; k++)
            {
                ushort other = n.GetSegment(k);
                Vector3 oq;
                float ohalf;
                float odist;
                bool atEnd;
                if (other != 0 && other != except && NearestLane(other, p, out oq, out ohalf, out odist, out atEnd) && odist < dist)
                {
                    q = oq;
                    half = ohalf;
                    dist = odist;
                }
            }
            return dist < float.MaxValue;
        }

        private static bool NearestLane(ushort segment, Vector3 p, out Vector3 q, out float half, out float dist, out bool atEnd)
        {
            q = p;
            half = 0f;
            dist = float.MaxValue;
            atEnd = false;

            NetManager nm = Singleton<NetManager>.instance;
            NetSegment seg = nm.m_segments.m_buffer[segment];
            NetInfo info = seg.Info;
            if ((seg.m_flags & NetSegment.Flags.Created) == 0 || info == null || info.m_lanes == null)
            {
                return false;
            }

            NetLane[] lanes = nm.m_lanes.m_buffer;
            uint laneId = seg.m_lanes;
            for (int i = 0; i < info.m_lanes.Length && laneId != 0; i++, laneId = lanes[laneId].m_nextLane)
            {
                NetInfo.Lane lane = info.m_lanes[i];
                if ((lane.m_vehicleType & VehicleInfo.VehicleType.Car) == 0)
                {
                    continue;
                }

                Vector3 point;
                float offset;
                lanes[laneId].GetClosestPosition(p, out point, out offset);
                if (offset <= 0.001f || offset >= 0.999f)
                {
                    atEnd = true;
                }
                Vector3 d = p - point;
                d.y = 0f;
                if (d.magnitude < dist)
                {
                    dist = d.magnitude;
                    half = lane.m_width * 0.5f;
                    q = point;
                }
            }
            return dist < float.MaxValue;
        }

        public static bool IsSpotFree(Accident acc, ushort id, Vector3 pos, Quaternion rot)
        {
            return IsSpotClear(acc, id, new Footprint(pos, rot, Length(id), Vehicles.Width(id), FootprintMargin), pos);
        }

        public static void Reserve(Accident acc, ushort id, Vector3 pos, Quaternion rot)
        {
            acc.Footprints.Add(new Footprint(pos, rot, Length(id), Vehicles.Width(id), FootprintMargin));
        }

        private static bool IsSpotClear(Accident acc, ushort id, Footprint print, Vector3 pos)
        {
            foreach (Footprint other in acc.Footprints)
            {
                if (print.Overlaps(other))
                {
                    return false;
                }
            }

            Vehicle[] buf = Vehicles.Buffer;
            Vehicles.Nearby(pos, NearRadius, Near);
            foreach (ushort i in Near)
            {
                if (i == id || !Vehicles.IsSpawned(buf, i) || IsGliding(acc, i))
                {
                    continue;
                }

                bool pinned = Vehicles.Pinned[i];
                Vector3 at = pinned ? Vehicles.PinPos[i] : buf[i].GetLastFramePosition();
                Quaternion facing = pinned ? Vehicles.PinRot[i] : buf[i].GetLastFrameData().m_rotation;
                if (Mathf.Abs(at.y - pos.y) > MaxHeightGap)
                {
                    continue;
                }
                if (print.Overlaps(new Footprint(at, facing, Length(i), Vehicles.Width(i), pinned ? FootprintMargin : 0f)))
                {
                    return false;
                }
            }
            return true;
        }

        public static bool IsTargetTaken(ushort id, Vector3 target, Quaternion rot)
        {
            Footprint print = new Footprint(target, rot, Length(id), Vehicles.Width(id), 0f);
            Vehicle[] buf = Vehicles.Buffer;
            Vehicles.Nearby(target, NearRadius, Near);
            foreach (ushort i in Near)
            {
                if (i == id || Vehicles.Pinned[i] || !Vehicles.IsSpawned(buf, i) ||
                    Vehicles.Speed(i) >= ParkedSpeed)
                {
                    continue;
                }

                Vector3 at = buf[i].GetLastFramePosition();
                if (Mathf.Abs(at.y - target.y) <= MaxHeightGap &&
                    print.Overlaps(new Footprint(at, buf[i].GetLastFrameData().m_rotation, Length(i), Vehicles.Width(i), 0f)))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsGliding(Accident acc, ushort id)
        {
            foreach (Glide glide in acc.Glides)
            {
                if (glide.Id == id)
                {
                    return true;
                }
            }
            return false;
        }

        // private static float Width(ushort id)
        // {
        //     VehicleInfo info = Vehicles.Buffer[id].Info;
        //     return info != null && info.m_generatedInfo != null && info.m_generatedInfo.m_size.x > 0.5f
        //         ? info.m_generatedInfo.m_size.x
        //         : DefaultWidth;
        // }

        public static bool CreepSlot(Accident acc, ushort id, out Vector3 pos, out Quaternion rot)
        {
            pos = Vehicles.PinPos[id];
            rot = Vehicles.PinRot[id];

            PathUnit.Position path;
            if (!Vehicles.TryGetPathPosition(id, out path))
            {
                return false;
            }
            uint laneId = PathManager.GetLaneID(path);
            NetLane[] lanes = Singleton<NetManager>.instance.m_lanes.m_buffer;
            if (laneId == 0 || lanes[laneId].m_length < 1f)
            {
                return false;
            }

            Vector3 start = pos;
            Vector3 onLane;
            float offset;
            lanes[laneId].GetClosestPosition(start, out onLane, out offset);
            Vector3 p0, d0;
            lanes[laneId].CalculatePositionAndDirection(offset, out p0, out d0);
            float sign = Vector3.Dot(d0, rot * Vector3.forward) >= 0f ? 1f : -1f;
            float len = lanes[laneId].m_length;
            float half = Length(id) * 0.5f;

            float best = 0f;
            for (float meters = PathStep; meters <= CreepMax; meters += PathStep)
            {
                float o = offset + sign * meters / len;
                if (o < 0f || o > 1f)
                {
                    break;
                }

                Vector3 p, d;
                lanes[laneId].CalculatePositionAndDirection(o, out p, out d);
                if (d.sqrMagnitude < 0.0001f)
                {
                    break;
                }
                d = d.normalized * sign;
                Vector3 toAccident = acc.Pos - p;
                toAccident.y = 0f;
                if (Vector3.Dot(toAccident, Flat.Direction(d, 0.0001f)) < half + CreepBehind)
                {
                    break;
                }

                Vector3 front = p + d * (half + CreepGap);
                if (!IsLaneClear(front, acc, id))
                {
                    break;
                }
                best = meters;
                pos = p;
                rot = Quaternion.LookRotation(d);
            }
            return best >= CreepMin;
        }

        private static bool IsLaneClear(Vector3 point, Accident acc, ushort self)
        {
            float r2 = PathClearance * PathClearance;
            foreach (Vector3 slot in acc.ReservedSlots)
            {
                Vector3 s = slot - point;
                s.y = 0f;
                if (s.sqrMagnitude < r2)
                {
                    return false;
                }
            }

            Vehicle[] buf = Vehicles.Buffer;
            Vehicles.Nearby(point, PathClearance, Near);
            foreach (ushort i in Near)
            {
                if (i != self && Vehicles.IsSpawned(buf, i) && Mathf.Abs(buf[i].GetLastFramePosition().y - point.y) <= MaxHeightGap)
                {
                    return false;
                }
            }
            return true;
        }

        // private static Vector3 Flat(Vector3 v)
        // {
        //     v.y = 0f;
        //     return v.sqrMagnitude < 0.0001f ? Vector3.zero : v.normalized;
        // }

        public static bool LaneSlot(Accident acc, ushort id, float meters, float curbShift, out Vector3 pos, out Quaternion rot)
        {
            Vector3 travel;
            bool onLane = LanePoint(acc, meters, 0f, out pos, out travel);

            Vector3 facing = new Vector3(travel.x, 0f, travel.z);
            facing = facing.sqrMagnitude < 0.0001f ? acc.Forward : facing.normalized;
            pos += Vector3.Cross(Vector3.up, facing) * CurbSign() * curbShift;
            rot = Quaternion.LookRotation(Tilt(facing, travel));
            return onLane && IsFree(pos, acc, id);
        }

        private static bool IsFree(Vector3 pos, Accident acc, ushort self)
        {
            Vehicle[] buf = Vehicles.Buffer;
            float r2 = SlotClearance * SlotClearance;
            foreach (Vector3 slot in acc.ReservedSlots)
            {
                if ((slot - pos).sqrMagnitude < r2)
                {
                    return false;
                }
            }

            Vehicles.Nearby(pos, SlotClearance, Near);
            foreach (ushort i in Near)
            {
                if (i == self || !Vehicles.IsSpawned(buf, i))
                {
                    continue;
                }
                Vector3 d = buf[i].GetLastFramePosition() - pos;
                if (Mathf.Abs(d.y) > MaxHeightGap)
                {
                    continue;
                }
                d.y = 0f;
                if (d.sqrMagnitude < r2)
                {
                    return false;
                }
            }
            return true;
        }

        private static float Length(ushort id)
        {
            VehicleInfo info = Vehicles.Buffer[id].Info;
            return info != null && info.m_generatedInfo != null && info.m_generatedInfo.m_size.z > 1f
                ? info.m_generatedInfo.m_size.z
                : DefaultLength;
        }

        public static float CurbSign()
        {
            return Singleton<SimulationManager>.instance.m_metaData.m_invertTraffic == SimulationMetaData.MetaBool.True
                ? -1f
                : 1f;
        }

        private static bool LanePoint(Accident acc, float meters, float overshoot, out Vector3 pos, out Vector3 travel)
        {
            pos = acc.Pos + acc.Forward * meters;
            travel = acc.Forward;

            uint laneId = WreckLane(acc);
            if (laneId == 0)
            {
                return true;
            }

            NetLane[] lanes = Singleton<NetManager>.instance.m_lanes.m_buffer;

            float len = lanes[laneId].m_length;
            Vector3 p0, d0;
            lanes[laneId].CalculatePositionAndDirection(acc.LaneOffset, out p0, out d0);
            float sign = Vector3.Dot(d0, acc.Forward) >= 0f ? 1f : -1f;

            float raw = acc.LaneOffset + sign * meters / len;
            float offset = Mathf.Clamp01(raw);
            Vector3 p, d;
            lanes[laneId].CalculatePositionAndDirection(offset, out p, out d);
            if (d.sqrMagnitude < 0.0001f)
            {
                return true;
            }
            d.Normalize();

            bool pastJunction = Mathf.Abs(raw - offset) * len > overshoot && Routing.IsJunctionAt(acc.Segment, p);
            if (pastJunction)
            {
                raw = offset;
            }

            pos = p + d * ((raw - offset) * len);
            travel = d * sign;
            return !pastJunction;
        }

        private static Vector3 Tilt(Vector3 horizontal, Vector3 travel)
        {
            Vector3 flat = new Vector3(travel.x, 0f, travel.z);
            if (flat.sqrMagnitude < 0.0001f)
            {
                return horizontal;
            }
            Vector3 v = horizontal;
            v.y = Vector3.Dot(horizontal, flat.normalized) * travel.y / flat.magnitude;
            return v.normalized;
        }
    }
}
