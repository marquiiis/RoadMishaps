using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class PullOver
    {
        private struct Shift
        {
            public float Lateral;
            public float Ahead;
            public float Yaw;
            public float LastLateral;
            public float LastAhead;
            public float LastYaw;
            public float Target;
            public float Creep;
            public float ReturnAfter;
            public float Pace;
            public uint Start;
            public uint Seen;
            public uint WaitFrom;
            public bool Returning;
            public bool Creeps;
            public bool Stops;
        }

        // private const float StepsToMetersPerSecond = 3.75f;
        // private const float FrameSeconds = 1f / 60f;
        // ate onde a viatura olha pra frente e pros lados
        private const float LeadSeconds = 2.5f;
        private const float MinReach = 45f;
        private const float MaxReach = 140f;
        private const float RearReach = 12f;
        private const float SideReach = 16f;
        private const float NeighbourReach = 8f;
        private const float MaxHeight = 4f;
        private const float SameLane = 1.8f;
        // quanto cada carro sai pro lado, em metros
        private const float LaneShift = 2.1f;
        private const float NeighbourShift = 0.9f;
        private const float ResponderLean = 1.2f;
        private const float LeanTrigger = 30f;
        private const float OncomingReach = 5f;
        // distancia em que o carro comeca a sair
        private const float YieldSeconds = 4f;
        private const float MinYield = 35f;
        private const float MaxYield = 90f;
        private const float PassMargin = 0.15f;
        // private const float DefaultWidth = 2f;
        private const float SettleTolerance = 0.1f;
        private const float StillSpeed = 1.5f;
        private const float MaxDelayFrames = 45f;
        // 10 segundos, pra fila nao ficar presa se a viatura parar
        private const uint MaxWaitFrames = 600;
        private const float PaceSmoothing = 0.08f;
        private const float JunctionClear = 10f;
        private const uint ForgetFrames = 40;
        private const int ScanGroups = 8;
        private const uint RefreshFrames = 16;
        private const float StopBrake = 0.25f;
        private const uint ReportFrames = 300;
        // volante: vira aos poucos, nao desliza de lado
        private const float WheelBase = 3f;
        private const float MaxSteer = 0.7f;
        private const float SteerRate = 1f;
        private const float MaxYaw = 0.5f;
        private const float MaxSideSpeed = 1.2f;
        private const float HeadingGain = 0.6f;
        // carro parado anda um pouco pra conseguir virar
        private const float CreepSpeed = 2f;
        private const float CreepAccel = 2f;
        private const float MaxCreep = 5f;
        private const float BleedFactor = 0.25f;
        // anda uns metros antes de voltar pra faixa
        private const float MinReturnTravel = 1f;
        private const float MaxReturnTravel = 6f;
        // 3 segundos parada
        private const uint StuckFrames = 180;
        private const float Settled = 0.03f;
        private const float SettledYaw = 0.005f;

        private static readonly Shift[] Shifts = new Shift[Vehicles.MaxIds];
        private static readonly bool[] Tracked = new bool[Vehicles.MaxIds];
        private static readonly bool[] Listed = new bool[Vehicles.MaxIds];
        private static readonly uint[] LastReport = new uint[Vehicles.MaxIds];
        private static readonly uint[] StuckSince = new uint[Vehicles.MaxIds];
        private static readonly uint[] LastScan = new uint[Vehicles.MaxIds];
        private static readonly List<ushort> TrackedIds = new List<ushort>();
        private static readonly List<ushort> Responders = new List<ushort>();
        private static readonly List<ushort> Near = new List<ushort>();

        private static volatile bool active;

        public static void Reset()
        {
            active = false;
            foreach (ushort id in TrackedIds)
            {
                Tracked[id] = false;
                Listed[id] = false;
            }
            TrackedIds.Clear();
            Responders.Clear();
            JunctionPriority.Reset();
            LightPass.Reset();
        }

        public static void Step()
        {
            if (!Settings.ModEnabled.value || !Settings.GiveWay.value)
            {
                if (active || TrackedIds.Count > 0)
                {
                    Reset();
                }
                return;
            }

            active = true;
            uint frame = Singleton<SimulationManager>.instance.m_currentFrameIndex;
            if (frame % RefreshFrames == 0)
            {
                FindResponders();
                JunctionPriority.Update(Responders, frame);
            }

            int group = (int)(frame % ScanGroups);
            foreach (ushort responder in Responders)
            {
                if (responder % ScanGroups == group)
                {
                    Scan(responder, frame);
                }
            }

            foreach (ushort id in TrackedIds)
            {
                if (Tracked[id])
                {
                    Drive(id, frame);
                }
            }
            Expire(frame);
        }

        public static void Forget(ushort id)
        {
            Tracked[id] = false;
        }

        public static bool IsWaiting(ushort id)
        {
            if (!active || !Tracked[id])
            {
                return false;
            }
            Shift shift = Shifts[id];
            uint frame = Singleton<SimulationManager>.instance.m_currentFrameIndex;
            return shift.Stops && shift.Target != 0f && !shift.Returning && frame - shift.Seen <= ForgetFrames &&
                   frame - shift.WaitFrom <= MaxWaitFrames && !Routing.NearJunctionAhead(id, JunctionClear);
        }

        public static void Brake(ref Vehicle vehicle, ref Vehicle.Frame frame)
        {
            Vehicle.Frame last = vehicle.GetLastFrameData();
            float allowed = Mathf.Max(0f, last.m_velocity.magnitude - StopBrake);
            float speed = frame.m_velocity.magnitude;
            if (speed <= allowed)
            {
                return;
            }

            float scale = allowed / speed;
            frame.m_velocity *= scale;
            frame.m_position = last.m_position + (frame.m_position - last.m_position) * scale;
            frame.m_travelDistance = last.m_travelDistance + (frame.m_travelDistance - last.m_travelDistance) * scale;
        }

        private static bool IsDone(ushort id)
        {
            if (!Tracked[id] || Shifts[id].Target == 0f)
            {
                return false;
            }
            Shift shift = Shifts[id];
            return Mathf.Abs(shift.Target - shift.Lateral) < SettleTolerance ||
                   (shift.Ahead >= MaxCreep - 0.05f && Vehicles.Speed(id) < StillSpeed);
        }

        public static bool LetsThrough(ushort responder, ushort id)
        {
            Vehicle[] buf = Vehicles.Buffer;
            ushort leader = buf[id].GetFirstVehicle(id);
            if (!active || !Tracked[leader] || Shifts[leader].Target == 0f)
            {
                return false;
            }

            Shift shift = Shifts[leader];
            float lean = Tracked[responder] ? Shifts[responder].Lateral : 0f;
            float needed = (Vehicles.Width(leader) + Vehicles.Width(responder)) * 0.5f + PassMargin;
            bool room = Mathf.Abs(shift.Lateral - lean) >= needed;
            bool settled = Mathf.Abs(shift.Target - shift.Lateral) < SettleTolerance;
            bool stuck = shift.Ahead >= MaxCreep - 0.05f && Vehicles.Speed(leader) < StillSpeed;
            return room || settled || stuck;
        }

        public static bool IsTracked(ushort id)
        {
            return active && Tracked[Vehicles.Buffer[id].GetFirstVehicle(id)];
        }

        public static bool TakesTurns
        {
            get { return active && Settings.PullOverOneByOne.value; }
        }

        // private static float Width(VehicleInfo info)
        // {
        //     return info != null && info.m_generatedInfo != null && info.m_generatedInfo.m_size.x > 0.5f
        //         ? info.m_generatedInfo.m_size.x
        //         : DefaultWidth;
        // }

        public static bool TryGetPose(ushort id, out float lateral, out float forward, out float yaw)
        {
            lateral = 0f;
            forward = 0f;
            yaw = 0f;
            if (!active || !Tracked[id] || Vehicles.Pinned[id])
            {
                return false;
            }

            float t = Mathf.Clamp01(Singleton<SimulationManager>.instance.m_referenceTimer);
            Shift shift = Shifts[id];
            lateral = Mathf.Lerp(shift.LastLateral, shift.Lateral, t);
            forward = Mathf.Lerp(shift.LastAhead, shift.Ahead, t);
            yaw = Mathf.Lerp(shift.LastYaw, shift.Yaw, t) * Mathf.Rad2Deg;
            return true;
        }

        private static void Drive(ushort id, uint frame)
        {
            ref Shift shift = ref Shifts[id];
            shift.LastLateral = shift.Lateral;
            shift.LastAhead = shift.Ahead;
            shift.LastYaw = shift.Yaw;

            Vehicle[] buf = Vehicles.Buffer;
            if (!Vehicles.IsSpawned(buf, id))
            {
                Tracked[id] = false;
                return;
            }
            if (frame < shift.Start)
            {
                return;
            }

            shift.Pace = Mathf.Lerp(shift.Pace, Vehicles.Speed(id), PaceSmoothing);
            float speed = shift.Pace;
            float error = shift.Target - shift.Lateral;
            bool needsRoom = !shift.Returning && Mathf.Abs(error) > Settled;

            float creepRoom = Mathf.Sqrt(2f * CreepAccel * Mathf.Max(0f, MaxCreep - shift.Ahead));
            float creepGoal = needsRoom && shift.Creeps && speed < CreepSpeed && !Routing.NearJunctionAhead(id, JunctionClear)
                ? Mathf.Min(Mathf.Max(0f, CreepSpeed * Vary(id, 4, 0.25f) - speed), creepRoom)
                : 0f;
            shift.Creep = Mathf.MoveTowards(shift.Creep, creepGoal, CreepAccel * Units.FrameSeconds);
            float creep = Mathf.Clamp(shift.Creep * Units.FrameSeconds, 0f, Mathf.Max(0f, MaxCreep - shift.Ahead));
            float real = speed * Units.FrameSeconds;
            shift.Ahead += creep;
            if (!needsRoom)
            {
                shift.Ahead = Mathf.Max(0f, shift.Ahead - real * BleedFactor);
            }

            float travel = real + creep;
            float pace = travel / Units.FrameSeconds;
            float sideSpeed = MaxSideSpeed * Vary(id, 5, 0.2f);
            float maxHeading = pace > sideSpeed ? Mathf.Min(MaxYaw, Mathf.Asin(sideSpeed / pace)) : MaxYaw;
            float wanted = Mathf.Clamp(error * HeadingGain, -maxHeading, maxHeading);
            float turn = Mathf.Min(travel / WheelBase * Mathf.Tan(MaxSteer), SteerRate * Units.FrameSeconds);
            shift.Yaw = Mathf.MoveTowards(shift.Yaw, wanted, turn);
            shift.Lateral += travel * Mathf.Sin(shift.Yaw);
        }

        // private static float Speed(ushort id)
        // {
        //     return Vehicles.Buffer[id].GetLastFrameVelocity().magnitude * StepsToMetersPerSecond;
        // }

        private static void FindResponders()
        {
            Responders.Clear();
            Vehicle[] buf = Vehicles.Buffer;
            for (int i = 1; i < buf.Length; i++)
            {
                if ((buf[i].m_flags & Vehicle.Flags.Emergency2) != 0 && Vehicles.IsSpawned(buf, i) &&
                    !Vehicles.Pinned[i] && buf[i].m_leadingVehicle == 0 && Vehicles.IsEmergency(buf[i].Info))
                {
                    Responders.Add((ushort)i);
                }
            }
        }

        private static void Scan(ushort responder, uint frame)
        {
            Vehicle[] buf = Vehicles.Buffer;
            if (!Vehicles.IsSpawned(buf, responder) || (buf[responder].m_flags & Vehicle.Flags.Emergency2) == 0)
            {
                return;
            }

            Vehicle.Frame data = buf[responder].GetLastFrameData();
            Vector3 forward = data.m_rotation * Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
            {
                return;
            }
            forward.Normalize();

            Quaternion toLocal = Quaternion.Inverse(Quaternion.LookRotation(forward));
            float speed = data.m_velocity.magnitude * Units.StepsPerSecond;
            float reach = Mathf.Clamp(speed * LeadSeconds, MinReach, MaxReach);
            float yieldReach = Mathf.Clamp(speed * YieldSeconds, MinYield, MaxYield);
            bool stuck = IsStuck(responder, speed, frame);
            Vector3 center = data.m_position + forward * ((reach - RearReach) * 0.5f);
            Vehicles.Nearby(center, (reach + RearReach) * 0.5f + SideReach, Near);

            // se a faixa da viatura ta livre, os carros do lado nem se mexem
            bool laneTaken = false;
            foreach (ushort id in Near)
            {
                Vector3 local;
                bool opposing;
                if (InReach(buf, responder, id, forward, toLocal, data.m_position, reach, out local, out opposing) &&
                    !opposing && local.z >= 0f && InRespondersLane(responder, id, local))
                {
                    laneTaken = true;
                    break;
                }
            }

            bool oneByOne = Settings.PullOverOneByOne.value;
            ushort next = 0;
            // um por vez: so o carro mais perto
            if (oneByOne)
            {
                float nearest = yieldReach;
                foreach (ushort id in Near)
                {
                    Vector3 local;
                    bool opposing;
                    if (InReach(buf, responder, id, forward, toLocal, data.m_position, reach, out local, out opposing) &&
                        !opposing && local.z >= 0f && local.z <= nearest && !IsDone(id) &&
                        InRespondersLane(responder, id, local) &&
                        (Tracked[id] || !Routing.NearJunctionAhead(id, JunctionClear)))
                    {
                        nearest = local.z;
                        next = id;
                    }
                }
            }

            float responderOutward = Outward(buf[responder].m_flags);
            float lean = 0f;
            float leanDistance = LeanTrigger;
            int inReach = 0;
            int inLane = 0;
            int moving = 0;
            ushort sample = 0;
            foreach (ushort id in Near)
            {
                Vector3 local;
                bool opposing;
                if (!InReach(buf, responder, id, forward, toLocal, data.m_position, reach, out local, out opposing))
                {
                    continue;
                }

                inReach++;
                bool sameLane = !opposing && InRespondersLane(responder, id, local);
                if (stuck && sameLane && local.z >= 0f && Vehicles.Speed(id) < StillSpeed && Routing.NearJunctionAhead(id, JunctionClear))
                {
                    LightPass.Allow(id, frame);
                }
                bool oncoming = opposing && local.x * responderOutward < 0f && Mathf.Abs(local.x) < OncomingReach;
                bool neighbour = !opposing && !sameLane && local.x * responderOutward > 0f &&
                                 Mathf.Abs(local.x) < NeighbourReach;
                bool yielding = Tracked[id] && Shifts[id].Target != 0f;
                bool wanted = oneByOne
                    ? sameLane && (id == next || yielding)
                    : sameLane || (laneTaken && (oncoming || neighbour));
                if (wanted && !yielding && Routing.NearJunctionAhead(id, JunctionClear))
                {
                    wanted = false;
                }
                if (sameLane && local.z >= 0f)
                {
                    inLane++;
                    if (sample == 0)
                    {
                        sample = id;
                    }
                }
                if (local.z < 0f || local.z > yieldReach || !wanted)
                {
                    if (Tracked[id] && (local.z < 0f || (wanted && local.z <= yieldReach)))
                    {
                        Shifts[id].Seen = frame;
                    }
                    continue;
                }

                float target;
                if (Tracked[id] && Shifts[id].Target != 0f)
                {
                    target = Shifts[id].Target;
                }
                else
                {
                    target = Outward(buf[id].m_flags) * (sameLane || oncoming ? LaneShift : NeighbourShift) * Vary(id, 0, 0.1f);
                }

                if (sameLane && local.z < leanDistance)
                {
                    leanDistance = local.z;
                    lean = -Mathf.Sign(target) * ResponderLean;
                }

                Move(id, target, frame, true, sameLane || oncoming);
                moving++;
            }

            if (lean != 0f)
            {
                Move(responder, lean, frame, false, false);
            }
            else if (Tracked[responder])
            {
                Shifts[responder].Seen = frame;
            }

            if (frame - LastReport[responder] >= ReportFrames)
            {
                LastReport[responder] = frame;
                Report(responder, speed, Near.Count, inReach, inLane, moving, sample);
            }
        }

        private static bool IsStuck(ushort responder, float speed, uint frame)
        {
            if (speed >= StillSpeed || frame - LastScan[responder] > RefreshFrames * 2)
            {
                StuckSince[responder] = frame;
            }
            LastScan[responder] = frame;
            return frame - StuckSince[responder] >= StuckFrames;
        }

        private static void Report(ushort responder, float speed, int near, int inReach, int inLane, int moving, ushort sample)
        {
            string text = "Pull-over: responder " + responder + " at " + speed.ToString("0.0") + " m/s sees " + near +
                          " vehicle(s), " + inReach + " in reach, " + inLane + " in its lane ahead, " + moving +
                          " moving aside, " + TrackedIds.Count + " tracked, lean " +
                          (Tracked[responder] ? Shifts[responder].Lateral.ToString("0.00") + "/" + Shifts[responder].Target.ToString("0.00") : "none") + ".";
            if (sample != 0)
            {
                Shift s = Shifts[sample];
                PathUnit.Position pos;
                string lane = Vehicles.TryGetPathPosition(sample, out pos)
                    ? "segment " + pos.m_segment + " lane " + pos.m_lane + ", route lane " + Routing.LaneOnRoute(responder, pos.m_segment)
                    : "no path";
                text += " Car " + sample + " (" + lane + "): tracked " + Tracked[sample] + ", target " + s.Target.ToString("0.00") +
                        ", lateral " + s.Lateral.ToString("0.00") + ", ahead " + s.Ahead.ToString("0.00") + ", speed " +
                        Vehicles.Speed(sample).ToString("0.0") + ".";
            }
            Settings.Log(text);
        }

        private static bool InRespondersLane(ushort responder, ushort id, Vector3 local)
        {
            PathUnit.Position pos;
            int lane = Vehicles.TryGetPathPosition(id, out pos) ? Routing.LaneOnRoute(responder, pos.m_segment) : -1;
            return lane >= 0 ? lane == pos.m_lane : Mathf.Abs(local.x) < SameLane;
        }

        private static bool InReach(Vehicle[] buf, ushort responder, ushort id, Vector3 forward, Quaternion toLocal,
                                    Vector3 origin, float reach, out Vector3 local, out bool opposing)
        {
            local = Vector3.zero;
            opposing = false;
            if (id == responder || !CanYield(buf, responder, id, forward, out opposing))
            {
                return false;
            }

            local = toLocal * (buf[id].GetLastFramePosition() - origin);
            return Mathf.Abs(local.y) <= MaxHeight && Mathf.Abs(local.x) <= SideReach && local.z >= -RearReach &&
                   local.z <= reach;
        }

        public static bool YieldsToAccident(ushort responder, ushort id)
        {
            return active && Settings.AccidentPriority.value && Vehicles.Responding[responder] && !Vehicles.Responding[id];
        }

        private static bool CanYield(Vehicle[] buf, ushort responder, ushort id, Vector3 forward, out bool opposing)
        {
            opposing = false;
            if (!Vehicles.IsSpawned(buf, id) || buf[id].m_leadingVehicle != 0 || Vehicles.IsBusy(id) ||
                ((buf[id].m_flags & Vehicle.Flags.Emergency2) != 0 && !YieldsToAccident(responder, id)))
            {
                return false;
            }

            VehicleInfo info = buf[id].Info;
            if (info == null || !(info.m_vehicleAI is CarAI))
            {
                return false;
            }

            Vector3 heading = buf[id].GetLastFrameData().m_rotation * Vector3.forward;
            heading.y = 0f;
            if (heading.sqrMagnitude < 0.01f)
            {
                return false;
            }

            float dot = Vector3.Dot(heading.normalized, forward);
            opposing = dot < -0.5f;
            return dot > 0.5f || opposing;
        }

        private static void Move(ushort id, float target, uint frame, bool creeps, bool stops)
        {
            if (Vehicles.Pinned[id])
            {
                return;
            }

            ref Shift shift = ref Shifts[id];
            if (Tracked[id] && shift.Target != 0f)
            {
                shift.Seen = frame;
                if (stops && !shift.Stops)
                {
                    shift.Stops = true;
                    shift.WaitFrom = frame;
                }
                return;
            }

            if (!Tracked[id])
            {
                shift = new Shift { Start = frame + (uint)(Unit(id, 1) * MaxDelayFrames), Creeps = creeps, Pace = Vehicles.Speed(id) };
                Tracked[id] = true;
                if (!Listed[id])
                {
                    Listed[id] = true;
                    TrackedIds.Add(id);
                }
            }

            shift.Target = target;
            shift.Returning = false;
            shift.ReturnAfter = Mathf.Lerp(MinReturnTravel, MaxReturnTravel, Unit(id, 3));
            shift.Seen = frame;
            shift.Stops = stops;
            shift.WaitFrom = frame;
        }

        private static void Expire(uint frame)
        {
            for (int i = TrackedIds.Count - 1; i >= 0; i--)
            {
                ushort id = TrackedIds[i];
                ref Shift shift = ref Shifts[id];

                if (!Tracked[id])
                {
                    Listed[id] = false;
                    TrackedIds.RemoveAt(i);
                    continue;
                }

                if (frame - shift.Seen <= ForgetFrames)
                {
                    continue;
                }

                if (!shift.Returning)
                {
                    shift.ReturnAfter -= Vehicles.Speed(id) * Units.FrameSeconds;
                    if (shift.ReturnAfter > 0f)
                    {
                        continue;
                    }
                    shift.Target = 0f;
                    shift.Returning = true;
                    continue;
                }

                if (Mathf.Abs(shift.Lateral) < Settled && Mathf.Abs(shift.Yaw) < SettledYaw && shift.Ahead <= 0.01f)
                {
                    Tracked[id] = false;
                    Listed[id] = false;
                    TrackedIds.RemoveAt(i);
                }
            }
        }

        private static float Outward(Vehicle.Flags flags)
        {
            return (flags & Vehicle.Flags.LeftHandDrive) != 0 ? -1f : 1f;
        }

        private static float Vary(ushort id, int channel, float amount)
        {
            return 1f + (Unit(id, channel) * 2f - 1f) * amount;
        }

        // numero "aleatorio" fixo: o mesmo carro sempre da o mesmo valor
        private static float Unit(ushort id, int channel)
        {
            uint h = id * 2654435761u ^ (uint)channel * 40503u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return (h & 0xFFFF) / 65535f;
        }
    }
}
