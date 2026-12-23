using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public class Bypass
    {
        private const float MaxSpeed = 7f;
        private const float Accel = 2.5f;
        private const float Brake = 3.5f;
        private const float MinSpeed = 0.8f;
        private const float LaneChange = 12f;
        private const float StopShort = 4f;
        private const float SlotGap = 9f;
        private const float Spacing = 2f;
        private const float Clearance = 3f;
        private const float MaxStartGap = 25f;
        private const float MinRun = 8f;
        private const float LookAhead = 8f;
        private const int ObstacleEvery = 10;
        private const double GiveUpSeconds = 6.0;
        private const float WheelBase = 3f;
        private const float MaxSteer = 0.6f;
        private const float Smoothing = 0.2f;
        private static readonly List<ushort> Near = new List<ushort>();

        public ushort Id;
        public bool Done;

        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<float> marks = new List<float>();
        private ushort ignoreA;
        private ushort ignoreB;
        private float length;
        private float travelled;
        private float speed;
        private float steer;
        private Vector3 lastDir;
        private int frame;
        private bool blocked;
        private double blockedFor;

        public static Bypass TryCreate(ushort id, Accident acc, int slot)
        {
            if (acc.Segment == 0 || acc.BlockedLanes.Count == 0)
            {
                return null;
            }

            NetManager nm = Singleton<NetManager>.instance;
            NetSegment seg = nm.m_segments.m_buffer[acc.Segment];
            NetInfo net = seg.Info;
            if ((seg.m_flags & NetSegment.Flags.Created) == 0 || net == null || net.m_lanes == null ||
                acc.BlockedLanes[0] >= net.m_lanes.Length)
            {
                return null;
            }

            int opposite = Routing.OpposingLane(net, acc.BlockedLanes[0], VehicleInfo.VehicleType.Car);
            uint laneId = opposite < 0 ? 0u : LaneId(seg, opposite);
            if (laneId == 0 || nm.m_lanes.m_buffer[laneId].m_length < 10f)
            {
                return null;
            }

            float laneLength = nm.m_lanes.m_buffer[laneId].m_length;
            Vector3 start = Vehicles.Buffer[id].GetLastFramePosition();
            Vector3 startOnLane;
            float startOff = ClosestOffset(laneId, start, out startOnLane);
            if (Flat.Distance(start, startOnLane) > MaxStartGap)
            {
                return null;
            }

            Vector3 ignored;
            float accOff = ClosestOffset(laneId, acc.Pos, out ignored);
            float sign = accOff >= startOff ? 1f : -1f;
            float run = Mathf.Abs(accOff - startOff) * laneLength - StopShort - slot * SlotGap;
            if (run < MinRun)
            {
                return null;
            }

            float endOff = startOff + sign * run / laneLength;
            float step = Spacing / laneLength;

            Bypass b = new Bypass { Id = id, ignoreA = acc.A, ignoreB = acc.B };
            b.Add(start);
            for (float off = startOff + sign * Mathf.Min(LaneChange, run * 0.5f) / laneLength;
                 sign * (endOff - off) > 0f;
                 off += sign * step)
            {
                b.Add(LanePosition(laneId, off));
            }
            b.Add(LanePosition(laneId, endOff));

            // so vai na contramao se estiver tudo livre
            if (b.points.Count < 3 || !b.IsClear(0, b.points.Count))
            {
                return null;
            }

            Vector3 fwd = Vehicles.Buffer[id].GetLastFrameData().m_rotation * Vector3.forward;
            fwd.y = 0f;
            b.lastDir = fwd.sqrMagnitude > 0.01f ? fwd.normalized : (b.points[1] - start).normalized;
            b.speed = Mathf.Min(Vehicles.Buffer[id].GetLastFrameVelocity().magnitude, MaxSpeed);
            return b;
        }

        public void Step(float dt)
        {
            if (Done)
            {
                return;
            }

            if (++frame % ObstacleEvery == 0)
            {
                int from = IndexAt(travelled);
                int to = IndexAt(travelled + LookAhead) + 1;
                blocked = !IsClear(from + 1, Mathf.Min(to + 1, points.Count));
            }

            blockedFor = blocked && speed < 0.1f ? blockedFor + dt : 0.0;
            if (blockedFor >= GiveUpSeconds)
            {
                Finish();
                return;
            }

            float remaining = Mathf.Max(length - travelled, 0f);
            float want = blocked ? 0f : Mathf.Max(Mathf.Min(MaxSpeed, Mathf.Sqrt(2f * Brake * remaining)), MinSpeed);
            speed = want > speed ? Mathf.Min(want, speed + Accel * dt) : Mathf.Max(want, speed - Brake * dt);

            float move = speed * dt;
            travelled += move;
            Vehicles.PinTravel[Id] += move;

            if (travelled >= length - 0.05f)
            {
                Finish();
                return;
            }

            int i = IndexAt(travelled);
            float segLen = marks[i + 1] - marks[i];
            float t = segLen > 0.0001f ? (travelled - marks[i]) / segLen : 0f;
            Vector3 pos = Vector3.Lerp(points[i], points[i + 1], t);

            Vector3 dir = points[i + 1] - points[i];
            dir.y = 0f;
            dir = dir.sqrMagnitude < 0.0001f ? lastDir : dir.normalized;
            Vector3 smooth = Vector3.Lerp(lastDir, dir, 0.25f);
            smooth = smooth.sqrMagnitude < 0.0001f ? lastDir : smooth.normalized;

            float turn = Mathf.Atan2(Vector3.Cross(lastDir, smooth).y, Vector3.Dot(lastDir, smooth));
            float wantSteer = move > 0.0001f ? Mathf.Clamp(turn / move * WheelBase, -MaxSteer, MaxSteer) : steer;
            steer = Mathf.Lerp(steer, wantSteer, Smoothing);
            lastDir = smooth;

            Vehicles.PinPos[Id] = pos;
            Vehicles.PinRot[Id] = Quaternion.LookRotation(lastDir);
            Vehicles.PinSteer[Id] = steer;
        }

        private void Finish()
        {
            Vehicles.PinSteer[Id] = 0f;
            Done = true;
        }

        private void Add(Vector3 p)
        {
            if (points.Count > 0)
            {
                length += Vector3.Distance(points[points.Count - 1], p);
            }
            points.Add(p);
            marks.Add(length);
        }

        private int IndexAt(float distance)
        {
            int i = 0;
            while (i < marks.Count - 2 && marks[i + 1] < distance)
            {
                i++;
            }
            return i;
        }

        private bool IsClear(int from, int to)
        {
            if (from >= to)
            {
                return true;
            }

            Vector3 min = points[from];
            Vector3 max = points[from];
            for (int p = from; p < to; p++)
            {
                min = Vector3.Min(min, points[p]);
                max = Vector3.Max(max, points[p]);
            }

            Vehicle[] buf = Vehicles.Buffer;
            float r2 = Clearance * Clearance;
            Vector3 center = (min + max) * 0.5f;
            Vector3 extent = max - center;
            extent.y = 0f;
            Vehicles.Nearby(center, extent.magnitude + Clearance, Near);
            foreach (ushort v in Near)
            {
                if (v == Id || v == ignoreA || v == ignoreB || !Vehicles.IsSpawned(buf, v))
                {
                    continue;
                }

                Vector3 pos = buf[v].GetLastFramePosition();
                if (pos.x < min.x - Clearance || pos.x > max.x + Clearance ||
                    pos.z < min.z - Clearance || pos.z > max.z + Clearance ||
                    pos.y < min.y - 6f || pos.y > max.y + 6f)
                {
                    continue;
                }

                for (int p = from; p < to; p++)
                {
                    Vector3 d = pos - points[p];
                    d.y = 0f;
                    if (d.sqrMagnitude < r2)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private static uint LaneId(NetSegment seg, int index)
        {
            NetLane[] lanes = Singleton<NetManager>.instance.m_lanes.m_buffer;
            uint laneId = seg.m_lanes;
            for (int i = 0; i < index && laneId != 0; i++)
            {
                laneId = lanes[laneId].m_nextLane;
            }
            return laneId;
        }

        private static Vector3 LanePosition(uint laneId, float offset)
        {
            Vector3 pos;
            Vector3 dir;
            Singleton<NetManager>.instance.m_lanes.m_buffer[laneId]
                .CalculatePositionAndDirection(Mathf.Clamp01(offset), out pos, out dir);
            return pos;
        }

        private static float ClosestOffset(uint laneId, Vector3 target, out Vector3 closest)
        {
            float best = 0f;
            float bestSqr = float.MaxValue;
            closest = target;
            for (int i = 0; i <= 64; i++)
            {
                float off = i / 64f;
                Vector3 p = LanePosition(laneId, off);
                Vector3 d = p - target;
                d.y = 0f;
                if (d.sqrMagnitude < bestSqr)
                {
                    bestSqr = d.sqrMagnitude;
                    best = off;
                    closest = p;
                }
            }
            return best;
        }

        // private static float FlatDistance(Vector3 a, Vector3 b)
        // {
        //     Vector3 d = a - b;
        //     d.y = 0f;
        //     return d.magnitude;
        // }
    }
}
