using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class Accidents
    {
        public static readonly object IconLock = new object();
        public static readonly List<AccidentMark> IconMarks = new List<AccidentMark>();

        private static readonly List<Accident> Active = new List<Accident>();
        private static readonly System.Random Rnd = new System.Random();

        // private const float FrameSeconds = 1f / 60f;
        private const double DispatchDelay = 3.0;
        private const int CrashAmbulances = 2;
        private const double ForcedDispatchDelay = 1.0;

        private const float ArriveRadius = 30f;
        private const float SceneArriveRadius = 50f;
        private const float HoldBehindScene = 12f;
        private const float QueueRadius = 90f;
        private const float SameLevelHeight = 5f;
        private const double QueueSeconds = 12.0;
        private const int MaxReplacements = 2;

        // depois do prazo ainda espera 1 minuto pelo helicoptero
        private const double HeliGraceSeconds = 60.0;
        private const double HeliRetrySeconds = 5.0;
        private const double MaxExtraSeconds = 180.0;
        private const double ClearVariation = 0.25;
        private const double HeliLingerSeconds = 45.0;
        private const double CrewReturnSeconds = 10.0;
        private const double FailLingerSeconds = 8.0;
        private const double LaneCheckSeconds = 1.0;
        private const float BypassRadius = 150f;
        private const double BypassAfter = 3.0;
        private const double BypassRetrySeconds = 1.0;
        private const double RepathAfter = 20.0;
        private const int MaxRepaths = 2;
        // 3 s preso no cruzamento e o socorro passa por dentro dos carros
        private const double JunctionPassAfter = 3.0;
        private const float JunctionPassMeters = 15f;
        private const float HoldInside = 6f;
        private const float HoldScanExtra = 60f;
        private const float SlowRadius = 60f;
        private static readonly List<ushort> Near = new List<ushort>();
        private const double HoldScanSeconds = 0.5;

        public static int ActiveCount
        {
            get { return Active.Count; }
        }

        private const double IconRefreshSeconds = 0.5;
        private static double iconTimer;
        private static int lastId;

        private const double RetrySeconds = 10.0;
        private const double SkidMinRain = 0.2;
        private const float SkidSeconds = 1.5f;
        private const float SkidMinMeters = 5f;
        private const float SkidMaxMeters = 12f;
        private const float SkidMaxDrift = 1.2f;
        // private const float StepsToMetersPerSecond = 3.75f;
        private const double BreakdownLingerSeconds = 25.0;
        private const float BreakdownPoliceBack = 6f;
        private const float ImpactPush = 1.2f;
        private const float ImpactSeconds = 0.6f;

        private static double Deadline
        {
            get { return Settings.RescueDeadlineSeconds.value; }
        }

        public static void Reset()
        {
            Active.Clear();
            Vehicles.Clear();
            Reachability.Reset();
            Helicopters.Reset();
            Crew.Reset();
            PullOver.Reset();
            TrafficStops.Reset();
            AccidentWarning.Reset();
            TrafficPatrols.Reset();
            Smoke.Reset();
            RefreshIcons();
        }

        public static void Create(ushort a, bool forced)
        {
            Create(a, forced, PickLevel());
        }

        public static void CreateCollision(ushort a)
        {
            Create(a, false, PickCollisionLevel());
        }

        private static void Create(ushort a, bool forced, AccidentLevel level)
        {
            Vehicle[] buf = Vehicles.Buffer;
            bool skid = level != AccidentLevel.Breakdown && Candidates.RainLevel() >= SkidMinRain;
            ushort b = level == AccidentLevel.Breakdown || skid ? (ushort)0 : Candidates.FindPartner(a);

            Accident acc = new Accident
            {
                Id = ++lastId,
                A = a,
                B = b,
                Level = level,
                Pos = buf[a].GetLastFramePosition(),
                DispatchTimer = forced ? ForcedDispatchDelay : DispatchDelay
            };

            Vector3 fwd = buf[a].GetLastFrameData().m_rotation * Vector3.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.01f)
            {
                acc.Forward = fwd.normalized;
            }

            PathUnit.Position pa;
            if (Vehicles.TryGetPathPosition(a, out pa))
            {
                acc.Segment = pa.m_segment;
                acc.LaneOffset = Routing.LaneOffsetAt(pa.m_segment, pa.m_lane, acc.Pos, pa.m_offset / 255f);
                acc.BlockedLanes.Add(pa.m_lane);
                acc.Road = Routing.RoadKindOf(pa.m_segment, pa.m_lane);
                acc.Shape = Routing.SceneShapeOf(pa.m_segment, pa.m_lane);
                acc.SingleLane = Routing.IsSingleLane(pa.m_segment, pa.m_lane);
                if (!acc.SingleLane)
                {
                    acc.CorridorLane = Routing.PickCorridor(acc);
                    acc.CiviliansUseWreckLane = acc.CorridorLane >= 0 && !Routing.HasCivilianLane(acc);
                }

                PathUnit.Position pb;
                if (b != 0 && Vehicles.TryGetPathPosition(b, out pb) && pb.m_segment == pa.m_segment &&
                    pb.m_lane != pa.m_lane)
                {
                    acc.BlockedLanes.Add(pb.m_lane);
                }
            }

            if (level == AccidentLevel.Breakdown)
            {
                Vehicles.Pin(a, 0f);
            }
            else if (!skid || !StartSkid(acc, a))
            {
                bool mayFlip = level == AccidentLevel.Serious;
                PinWreck(acc, a, mayFlip);
                PinWreck(acc, b, mayFlip);
            }

            Vehicles.Hazard[a] = true;
            Vehicles.Hazard[b] = b != 0;
            if (level != AccidentLevel.Breakdown)
            {
                PlanScene(acc);
            }
            Active.Add(acc);
            Settings.Log(level + ": vehicle " + a + (b != 0 ? " and " + b : " (alone)") + " at " + acc.Pos +
                         ", segment " + acc.Segment + (acc.SingleLane ? " (single lane)" : "") +
                         (Routing.IsUnderground(acc.Pos) ? " (underground)" : "") +
                         (Routing.IsElevated(acc.Pos) ? " (elevated)" : "") +
                         (acc.CorridorLane >= 0 ? " (corridor on lane " + acc.CorridorLane + ")" : "") +
                         (acc.Skid != null ? " (skid)" : "") + " Road: " + acc.Road + ", scene: " + acc.Shape + "." +
                         " Deadline: " + Deadline + " s.");

            if (forced)
            {
                Notifier.FocusCamera(acc.Pos, a);
            }
            RefreshIcons();
        }

        private static bool StartSkid(Accident acc, ushort id)
        {
            if (acc.Segment == 0 || acc.BlockedLanes.Count == 0)
            {
                return false;
            }

            float speed = Vehicles.Speed(id);
            float meters = Mathf.Clamp(speed * SkidSeconds * 0.5f, SkidMinMeters, SkidMaxMeters);
            float room = Routing.CurbRoom(acc.Segment, acc.BlockedLanes[0]);
            float drift = Mathf.Clamp(room - 1f, 0f, SkidMaxDrift);
            float yaw = (float)(25.0 + Rnd.NextDouble() * 45.0) * (Rnd.Next(2) == 0 ? 1f : -1f);

            Vehicles.Pin(id, 0f);
            Vector3 target;
            Quaternion rot;
            SceneLayout.LaneSlot(acc, id, meters, drift, out target, out rot);

            acc.Skid = Skid.Create(id, target, Quaternion.AngleAxis(yaw, Vector3.up) * rot, SkidSeconds);
            acc.Pos = target;
            acc.LaneOffset = Routing.LaneOffsetAt(acc.Segment, acc.BlockedLanes[0], target, acc.LaneOffset);
            return true;
        }

        private static void EndSkid(Accident acc)
        {
            bool mayFlip = acc.Level == AccidentLevel.Serious;
            Flip flip = mayFlip ? Flip.TryCreate(acc.A, Rnd) : null;
            if (flip != null)
            {
                acc.Flips.Add(flip);
            }

            ushort b = Candidates.FindPartner(acc.A);
            if (b == 0)
            {
                return;
            }

            acc.B = b;
            PathUnit.Position pb;
            if (Vehicles.TryGetPathPosition(b, out pb) && pb.m_segment == acc.Segment && !acc.BlockedLanes.Contains(pb.m_lane))
            {
                acc.BlockedLanes.Add(pb.m_lane);
            }
            PinWreck(acc, b, mayFlip);
        }

        private static AccidentLevel PickCollisionLevel()
        {
            int crash = Settings.CrashChance.value;
            int total = crash + Settings.SeriousChance.value;
            if (total <= 0)
            {
                return AccidentLevel.Crash;
            }
            return Rnd.Next(total) < crash ? AccidentLevel.Crash : AccidentLevel.Serious;
        }

        private static AccidentLevel PickLevel()
        {
            int breakdown = Settings.BreakdownChance.value;
            int crash = Settings.CrashChance.value;
            int total = breakdown + crash + Settings.SeriousChance.value;
            if (total <= 0)
            {
                return AccidentLevel.Crash;
            }

            int roll = Rnd.Next(total);
            if (roll < breakdown)
            {
                return AccidentLevel.Breakdown;
            }
            return roll < breakdown + crash ? AccidentLevel.Crash : AccidentLevel.Serious;
        }

        public static void Tick(double dt)
        {
            Helicopters.Tick(dt);
            Crew.Tick(dt);
            PullOver.Step();
            TrafficStops.Step(dt);
            TrafficPatrols.Step(dt);
            if (Active.Count == 0)
            {
                return;
            }

            if (!Settings.ModEnabled.value)
            {
                CloseAll();
                return;
            }

            iconTimer -= dt;
            bool changed = iconTimer <= 0;
            if (changed)
            {
                iconTimer = IconRefreshSeconds;
            }

            for (int i = Active.Count - 1; i >= 0; i--)
            {
                Accident acc = Active[i];
                acc.Elapsed += dt;

                if (!acc.Dispatched)
                {
                    acc.DispatchTimer -= dt;
                    if (acc.DispatchTimer <= 0)
                    {
                        Dispatch(acc);
                    }
                }

                UpdateWaiting(acc, dt);
                UpdateHeading(acc, dt);
                UpdateOnScene(acc);

                if (acc.Outcome == Outcome.Pending)
                {
                    UpdateOutcome(acc, dt);
                }
                else
                {
                    acc.EndTimer -= dt;
                    if (!acc.CrewRecalled && acc.EndTimer <= CrewReturnSeconds)
                    {
                        acc.CrewRecalled = true;
                        Crew.Recall(acc);
                    }
                }

                Animate(acc);

                acc.HoldTimer -= dt;
                if (acc.HoldTimer <= 0)
                {
                    acc.HoldTimer = HoldScanSeconds;
                    HoldApproachingTraffic(acc);
                    SlowPassingTraffic(acc);
                }

                acc.LaneTimer -= dt;
                if (acc.LaneTimer <= 0)
                {
                    acc.LaneTimer = LaneCheckSeconds;
                    Routing.AvoidBlockedLanes(acc);
                }

                if (ShouldEnd(acc))
                {
                    Finish(acc);
                    Active.RemoveAt(i);
                    changed = true;
                }
            }

            if (changed)
            {
                RefreshIcons();
            }
        }

        private static void CloseAll()
        {
            foreach (Accident acc in Active)
            {
                Finish(acc);
            }
            Active.Clear();
            RefreshIcons();
        }

        private static void ReleaseSlowed(Accident acc)
        {
            foreach (ushort id in acc.SlowedCars)
            {
                Vehicles.Slowed[id] = false;
            }
            acc.SlowedCars.Clear();
        }

        private static void SlowPassingTraffic(Accident acc)
        {
            ReleaseSlowed(acc);

            Vehicle[] buf = Vehicles.Buffer;
            Vehicles.Nearby(acc.Pos, SlowRadius, Near);
            foreach (ushort id in Near)
            {
                int i = id;
                if (Vehicles.Held[id] || !Vehicles.IsSpawned(buf, i) || Vehicles.IsBusy(id) || !Vehicles.IsSingleBody(buf, i))
                {
                    continue;
                }

                VehicleInfo info = buf[i].Info;
                if (info == null || !(info.m_vehicleAI is CarAI) || Vehicles.IsEmergency(info))
                {
                    continue;
                }

                PathUnit.Position pos;
                if (!Vehicles.TryGetPathPosition(id, out pos) || pos.m_segment != acc.Segment)
                {
                    continue;
                }

                Vehicles.Slowed[id] = true;
                acc.SlowedCars.Add(id);
            }
        }

        private static void HoldApproachingTraffic(Accident acc)
        {
            Vehicle[] buf = Vehicles.Buffer;
            int added = 0;

            acc.HeldCars.RemoveAll(id =>
            {
                if (Vehicles.IsSpawned(buf, id) && (acc.SingleLane || acc.MustStopIn(Routing.LaneOnRoute(id, acc.Segment))))
                {
                    return false;
                }
                Vehicles.Held[id] = false;
                return true;
            });

            float stop = Mathf.Max(Settings.StopDistance.value, acc.SceneRear > 0f ? acc.SceneRear + HoldBehindScene : 0f);
            float minDistance = stop - HoldInside;
            float scanRadius = stop + HoldScanExtra;
            Vehicles.Nearby(acc.Pos, scanRadius, Near);
            foreach (ushort id in Near)
            {
                int i = id;
                if (Vehicles.Held[id] || !Vehicles.IsSpawned(buf, i) || Vehicles.IsBusy(id) || !Vehicles.IsSingleBody(buf, i))
                {
                    continue;
                }

                VehicleInfo info = buf[i].Info;
                if (info == null || !(info.m_vehicleAI is CarAI) || Vehicles.IsEmergency(info))
                {
                    continue;
                }

                Vector3 toAccident = acc.Pos - buf[i].GetLastFramePosition();
                if (Mathf.Abs(toAccident.y) > 8f)
                {
                    continue;
                }
                toAccident.y = 0f;
                float dist = toAccident.magnitude;
                if ((dist < minDistance && acc.SceneRear <= 0f) || dist > scanRadius)
                {
                    continue;
                }

                Vector3 velocity = buf[i].GetLastFrameVelocity();
                velocity.y = 0f;
                float speed = velocity.magnitude;
                if (speed < 0.2f || Vector3.Dot(velocity, toAccident) < 0.5f * speed * dist ||
                    !acc.MustStopIn(Routing.LaneOnRoute(id, acc.Segment)) ||
                    (acc.SceneRear > 0f && !Routing.IsOnSegment(id, acc.Segment)))
                {
                    continue;
                }

                Vehicles.Held[id] = true;
                Vehicles.HoldPos[id] = acc.Pos;
                Vehicles.HoldGap[id] = stop;
                acc.HeldCars.Add(id);
                added++;
            }

            if (added > 0)
            {
                Settings.Log("Traffic: " + added + " car(s) holding " + (int)stop + " m before the accident.");
            }
        }

        private static void PinWreck(Accident acc, ushort id, bool mayFlip)
        {
            if (id == 0)
            {
                return;
            }

            float yaw = (float)(40.0 + Rnd.NextDouble() * 45.0) * (Rnd.Next(2) == 0 ? 1f : -1f);
            if (!mayFlip)
            {
                yaw *= 0.4f;
            }

            if (mayFlip && Flip.CanFlip(id) && Rnd.Next(100) < Settings.FlipChance.value)
            {
                Vehicles.Pin(id, yaw);
                acc.Flips.Add(Flip.Create(id, Rnd));
                return;
            }

            Vehicles.Pin(id, 0f);
            Vector3 forward = Vehicles.PinRot[id] * Vector3.forward;
            forward.y = 0f;
            Vector3 target = Vehicles.PinPos[id] + forward.normalized * ImpactPush;
            acc.Impacts.Add(Skid.Create(id, target, Quaternion.AngleAxis(yaw, Vector3.up) * Vehicles.PinRot[id], ImpactSeconds));
        }

        private static List<ServiceKind> Wanted(AccidentLevel level)
        {
            List<ServiceKind> wanted = new List<ServiceKind>();
            if (level == AccidentLevel.Serious)
            {
                for (int i = 0; i < Settings.FireTrucks.value; i++)
                {
                    wanted.Add(ServiceKind.Fire);
                }
            }
            if (level != AccidentLevel.Breakdown)
            {
                int ambulances = level == AccidentLevel.Serious
                    ? Settings.Ambulances.value
                    : Mathf.Min(Settings.Ambulances.value, CrashAmbulances);
                for (int i = 0; i < ambulances; i++)
                {
                    wanted.Add(ServiceKind.Ambulance);
                }
            }

            int cars = level == AccidentLevel.Serious ? Settings.PoliceCars.value : 1;
            for (int i = 0; i < cars; i++)
            {
                wanted.Add(ServiceKind.Police);
            }
            return wanted;
        }

        private static void PlanScene(Accident acc)
        {
            List<ServiceKind> wanted = Wanted(acc.Level);
            float rear = 0f;
            float front = 0f;
            foreach (ServiceKind kind in new[] { ServiceKind.Fire, ServiceKind.Ambulance, ServiceKind.Police })
            {
                int vehicles = wanted.FindAll(k => k == kind).Count;
                rear = Mathf.Max(rear, SceneTemplates.RearExtent(acc.Shape, kind, vehicles));
                front = Mathf.Max(front, SceneTemplates.FrontExtent(acc.Shape, kind, vehicles));
            }
            acc.SceneShift = SceneLayout.SceneShift(acc, front, rear);
            acc.SceneRear = Mathf.Max(rear + acc.SceneShift, 1f);
            acc.Closed = true;
            if (Mathf.Abs(acc.SceneShift) > 0.5f)
            {
                Settings.Log("Scene moved " + acc.SceneShift.ToString("F0") + " m back to stay clear of the junction.");
            }
        }

        private static void Dispatch(Accident acc)
        {
            acc.Dispatched = true;
            List<ServiceKind> wanted = Wanted(acc.Level);
            if (acc.Level == AccidentLevel.Serious)
            {
                acc.Required.Add(ServiceKind.Fire);
            }
            if (acc.Level != AccidentLevel.Breakdown)
            {
                acc.Required.Add(ServiceKind.Ambulance);
            }
            acc.Required.Add(ServiceKind.Police);

            acc.Heading.AddRange(Dispatcher.Request(acc.Pos, wanted));
            acc.PoliceTotal = acc.Heading.FindAll(r => r.Kind == ServiceKind.Police).Count;
            Settings.Log("Dispatched: " + acc.Heading.Count + " vehicle(s), " + acc.PoliceTotal + " police car(s).");
            foreach (Responder r in acc.Heading)
            {
                wanted.Remove(r.Kind);
            }
            acc.Waiting.AddRange(wanted);
            acc.RetryTimer = RetrySeconds;
            if (acc.Waiting.Count > 0)
            {
                Settings.Log("Waiting for " + acc.Waiting.Count + " vehicle(s): retrying every " + RetrySeconds + " s.");
            }
        }

        private static void UpdateWaiting(Accident acc, double dt)
        {
            if (acc.Waiting.Count == 0)
            {
                return;
            }

            if (acc.Elapsed >= Deadline || acc.Outcome != Outcome.Pending)
            {
                Settings.Log("Stopped waiting for " + acc.Waiting.Count + " vehicle(s).");
                acc.Waiting.Clear();
                return;
            }

            acc.RetryTimer -= dt;
            if (acc.RetryTimer > 0)
            {
                return;
            }
            acc.RetryTimer = RetrySeconds;

            for (int i = acc.Waiting.Count - 1; i >= 0; i--)
            {
                Responder r = Dispatcher.Retry(acc.Pos, acc.Waiting[i]);
                if (r == null)
                {
                    continue;
                }
                acc.Heading.Add(r);
                acc.Waiting.RemoveAt(i);
                if (r.Kind == ServiceKind.Police)
                {
                    acc.PoliceTotal++;
                }
            }
        }

        private static void UpdateHeading(Accident acc, double dt)
        {
            Vehicle[] buf = Vehicles.Buffer;

            for (int h = acc.Heading.Count - 1; h >= 0; h--)
            {
                Responder r = acc.Heading[h];

                if (!Vehicles.IsAlive(r.Id) || !Vehicles.IsEmergency(buf[r.Id].Info))
                {
                    StopResponding(r.Id);
                    acc.Heading.RemoveAt(h);
                    Settings.Log("Responder " + r.Id + " vanished before arriving.");
                    TryReplace(acc, r.Kind);
                    continue;
                }

                Vehicles.Siren(r.Id);

                if (r.Bypass != null)
                {
                    r.Bypass.Step(Units.FrameSeconds);
                    if (r.Bypass.Done)
                    {
                        acc.Heading.RemoveAt(h);
                        Arrive(acc, r, true);
                    }
                    continue;
                }

                Vector3 d = buf[r.Id].GetLastFramePosition() - acc.Pos;
                bool sameLevel = Mathf.Abs(d.y) <= SameLevelHeight;
                bool approaching = sameLevel && Routing.ReachesSoon(r.Id, acc.Segment);
                bool onAccidentRoad = acc.Level == AccidentLevel.Breakdown
                    ? approaching
                    : sameLevel && Routing.IsOnSegment(r.Id, acc.Segment);
                d.y = 0f;
                float dist = d.magnitude;
                if (approaching && dist <= ArriveRadius)
                {
                    onAccidentRoad = true;
                }
                r.Stalled = buf[r.Id].GetLastFrameVelocity().sqrMagnitude < 1f ? r.Stalled + dt : 0.0;
                bool passing = Routing.NearJunctionAhead(r.Id, JunctionPassMeters) &&
                               (Vehicles.PassJunction[r.Id] || r.Stalled >= JunctionPassAfter);
                if (passing && !Vehicles.PassJunction[r.Id])
                {
                    Settings.Log(r.Kind + " " + r.Id + " is stuck at a junction: passing through.");
                }
                Vehicles.PassJunction[r.Id] = passing;

                if (acc.CorridorLane >= 0 && !r.InCorridor && Routing.UseLane(r.Id, acc.Segment, acc.CorridorLane) > 0)
                {
                    r.InCorridor = true;
                    Settings.Log(r.Kind + " " + r.Id + " is using the emergency corridor.");
                }

                if (onAccidentRoad && dist <= (acc.Level == AccidentLevel.Breakdown ? ArriveRadius : SceneArriveRadius))
                {
                    acc.Heading.RemoveAt(h);
                    Arrive(acc, r, true);
                    continue;
                }

                // parou na fila perto do acidente: conta como chegou
                if (approaching && dist <= QueueRadius && r.Stalled >= QueueSeconds)
                {
                    acc.Heading.RemoveAt(h);
                    Arrive(acc, r, false);
                    continue;
                }

                // travou longe do acidente: pede outra rota
                if (dist > BypassRadius && r.Stalled >= RepathAfter && r.Repaths < MaxRepaths &&
                    buf[r.Id].m_targetBuilding != 0)
                {
                    r.Repaths++;
                    r.Stalled = 0.0;
                    Vehicles.Retarget(r.Id, buf[r.Id].m_targetBuilding);
                    Settings.Log(r.Kind + " " + r.Id + " stuck " + (int)dist + " m away: asking for a new route.");
                    continue;
                }

                if (onAccidentRoad && dist <= BypassRadius && r.Stalled >= BypassAfter &&
                    acc.Elapsed >= r.NextBypassTry)
                {
                    r.NextBypassTry = acc.Elapsed + BypassRetrySeconds;
                    Bypass bypass = Bypass.TryCreate(r.Id, acc, acc.BypassCount);
                    if (bypass != null)
                    {
                        Vehicles.Pin(r.Id, 0f);
                        r.Bypass = bypass;
                        acc.BypassCount++;
                        Settings.Log(r.Kind + " " + r.Id + " took the opposite lane to reach the accident.");
                        continue;
                    }
                }
            }
        }

        private static void TryReplace(Accident acc, ServiceKind kind)
        {
            if (kind == ServiceKind.Police || acc.Replacements >= MaxReplacements || acc.Elapsed >= Deadline)
            {
                return;
            }

            Responder replacement = Dispatcher.SendOne(acc.Pos, kind);
            if (replacement != null)
            {
                acc.Replacements++;
                acc.Heading.Add(replacement);
                Settings.Log("Replacement responder " + replacement.Id + " sent.");
            }
        }

        private static Glide PlanGlide(Accident acc, Responder r, bool atScene)
        {
            if (acc.Level != AccidentLevel.Breakdown)
            {
                return SceneLayout.TemplateGlide(acc, r.Id, r.Kind);
            }

            Vector3 pos;
            Quaternion rot;
            return atScene && SceneLayout.LaneSlot(acc, r.Id, -BreakdownPoliceBack, 0f, out pos, out rot) ? Route(r.Id, pos, rot) : null;
        }

        private static Glide MoveUp(Accident acc, Responder r)
        {
            Vector3 pos;
            Quaternion rot;
            if (!SceneLayout.CreepSlot(acc, r.Id, out pos, out rot) || !SceneLayout.IsSpotFree(acc, r.Id, pos, rot))
            {
                return null;
            }

            Glide glide = Glide.Create(r.Id, pos, rot);
            if (glide != null)
            {
                SceneLayout.Reserve(acc, r.Id, pos, rot);
                Settings.Log(r.Kind + " " + r.Id + " moved up its lane to " + (int)Flat.Distance(pos, acc.Pos) + " m from the accident.");
            }
            return glide;
        }

        // private static float FlatDistance(Vector3 a, Vector3 b)
        // {
        //     Vector3 d = a - b;
        //     d.y = 0f;
        //     return d.magnitude;
        // }

        private static Glide Route(ushort id, Vector3 pos, Quaternion rot)
        {
            return SceneLayout.IsPathClear(id, pos) ? Glide.Create(id, pos, rot) : null;
        }

        private static void StartGlide(Accident acc, Responder r, Glide glide)
        {
            if (glide == null)
            {
                SceneLayout.Reserve(acc, r.Id, Vehicles.PinPos[r.Id], Vehicles.PinRot[r.Id]);
                Crew.Deploy(acc, r.Id, r.Kind);
                return;
            }
            acc.ReservedSlots.Add(glide.Target);
            glide.Kind = r.Kind;
            acc.Glides.Add(glide);
        }

        private static void Arrive(Accident acc, Responder r, bool atScene)
        {
            Vehicle[] buf = Vehicles.Buffer;
            StopResponding(r.Id);
            Vehicles.Pin(r.Id, 0f);
            buf[r.Id].m_flags |= Vehicle.Flags.Stopped;
            acc.OnScene.Add(r.Id);
            acc.Attending.Add(r);
            if (acc.PoliceSide == 0f)
            {
                acc.PoliceSide = Vector3.Dot(buf[r.Id].GetLastFramePosition() - acc.Pos, acc.Forward) <= 0f ? -1f : 1f;
            }

            StartGlide(acc, r, PlanGlide(acc, r, atScene) ?? MoveUp(acc, r));
            if (r.Kind == ServiceKind.Police)
            {
                acc.PoliceArrived++;
            }
            acc.MarkArrived(r.Kind);

            Settings.Log(r.Kind + " " + r.Id + " arrived at " + (int)acc.Elapsed + " s" + (atScene ? "." : " (stuck in the queue)."));
        }

        private static void UpdateOnScene(Accident acc)
        {
            Vehicle[] buf = Vehicles.Buffer;
            for (int s = acc.OnScene.Count - 1; s >= 0; s--)
            {
                ushort id = acc.OnScene[s];
                if (Vehicles.IsAlive(id))
                {
                    Vehicles.OnScene(id);
                    continue;
                }
                Vehicles.Unpin(id);
                acc.OnScene.RemoveAt(s);
            }
        }

        private static void UpdateOutcome(Accident acc, double dt)
        {
            if (!acc.Dispatched)
            {
                return;
            }

            acc.Required.RemoveWhere(k => k != ServiceKind.Ambulance && !acc.Arrived.Contains(k) && !acc.IsHeading(k) &&
                                          !acc.Waiting.Contains(k));
            if (acc.RescueAt < 0 && acc.RescueArrived)
            {
                acc.RescueAt = acc.Elapsed;
            }

            if (!acc.HasGroundTeam || acc.GroundTeamArrived)
            {
                Resolve(acc, Outcome.Rescued);
                return;
            }

            if (acc.HeliId != 0)
            {
                if (Helicopters.IsOnGround(acc.HeliId))
                {
                    Resolve(acc, Outcome.Helicopter);
                }
                else if (!Helicopters.Exists(acc.HeliId))
                {
                    Settings.Log("Helicopter " + acc.HeliId + " vanished before landing.");
                    Resolve(acc, Outcome.Failed);
                }
                return;
            }

            bool late = acc.Elapsed >= Deadline;
            // helicoptero so no lugar da ambulancia, e nao pousa em tunel nem ponte
            bool needHeli = acc.Required.Contains(ServiceKind.Ambulance) && !acc.Arrived.Contains(ServiceKind.Ambulance) &&
                            (late || acc.AmbulanceMissing) && !Routing.IsUnderground(acc.Pos) &&
                            !Routing.IsElevated(acc.Pos);
            if (!needHeli)
            {
                if (late && acc.Elapsed >= Deadline + HeliGraceSeconds)
                {
                    Resolve(acc, acc.RescueArrived ? Outcome.Rescued : Outcome.Failed);
                }
                return;
            }

            if (!acc.HeliRequested)
            {
                acc.HeliRequested = true;
                Settings.Log(late ? "Deadline missed." : "Ground responders cannot reach the scene.");
            }

            acc.HeliRetry -= dt;
            if (acc.HeliRetry > 0)
            {
                return;
            }
            acc.HeliRetry = HeliRetrySeconds;

            ushort heli = Helicopters.Launch(acc.Pos, acc.Forward);
            if (heli != 0)
            {
                acc.HeliId = heli;
                Notifier.Say(Lang.Get(late ? Txt.HeliLate : Txt.HeliNoRoad));
                return;
            }

            if (!acc.NoHeliLogged)
            {
                acc.NoHeliLogged = true;
                Settings.Log("Helicopter: no helipad with a free helicopter.");
            }

            if (late && acc.Elapsed >= Deadline + HeliGraceSeconds)
            {
                Resolve(acc, Outcome.Failed);
            }
        }

        private static void Resolve(Accident acc, Outcome outcome)
        {
            acc.Outcome = outcome;

            if (acc.Level == AccidentLevel.Breakdown)
            {
                acc.EndTimer = acc.Arrived.Contains(ServiceKind.Police) ? BreakdownLingerSeconds : 0.0;
                Settings.Log("Breakdown outcome: " + outcome + " at " + (int)acc.Elapsed + " s.");
                return;
            }

            switch (outcome)
            {
                case Outcome.Rescued:
                    acc.EndTimer = ClearTime();
                    if (!acc.HasRescueTeam)
                    {
                        break;
                    }
                    if (acc.RescueAt < Deadline)
                    {
                        Economy.Reward(Settings.RewardAmount.value);
                        Notifier.Say(Economy.Simulated
                            ? Lang.Get(Txt.RescuedReward, Economy.Format(Settings.RewardAmount.value))
                            : Lang.Get(Txt.Rescued));
                    }
                    else
                    {
                        Notifier.Say(Lang.Get(Txt.RescuedLate));
                    }
                    break;

                case Outcome.Helicopter:
                    acc.EndTimer = HeliLingerSeconds;
                    Crew.Deploy(acc, acc.HeliId, ServiceKind.Ambulance);
                    Notifier.Say(Lang.Get(Txt.HeliLanded));
                    break;

                default:
                    acc.EndTimer = FailLingerSeconds;
                    Economy.Penalty(Settings.PenaltyAmount.value);
                    Notifier.Say(Economy.Simulated
                        ? Lang.Get(Txt.FailedPenalty, Economy.Format(Settings.PenaltyAmount.value))
                        : Lang.Get(Txt.Failed));
                    break;
            }

            Settings.Log("Outcome: " + outcome + " at " + (int)acc.Elapsed + " s. Clearing in " + (int)acc.EndTimer + " s.");
        }

        private static double ClearTime()
        {
            return Settings.ClearSeconds.value * (1.0 - ClearVariation + Rnd.NextDouble() * ClearVariation * 2.0);
        }

        private static void Animate(Accident acc)
        {
            foreach (Glide glide in acc.Glides)
            {
                if (!Vehicles.Pinned[glide.Id])
                {
                    continue;
                }
                if (SceneLayout.IsTargetTaken(glide.Id, glide.Target, glide.TargetRot))
                {
                    glide.Stop();
                    Settings.Log(glide.Kind + " " + glide.Id + " stopped short: another vehicle is in its spot.");
                }
                else
                {
                    glide.Step(Units.FrameSeconds);
                }
                if (glide.Done)
                {
                    Crew.Deploy(acc, glide.Id, glide.Kind);
                }
            }
            acc.Glides.RemoveAll(g => g.Done || !Vehicles.Pinned[g.Id]);
            acc.Flips.RemoveAll(f => !f.Step(Units.FrameSeconds));
            acc.Impacts.RemoveAll(s => !s.Step(Units.FrameSeconds));

            if (acc.Skid != null && (!Vehicles.Pinned[acc.A] || !acc.Skid.Step(Units.FrameSeconds)))
            {
                bool pinned = Vehicles.Pinned[acc.A];
                acc.Skid = null;
                if (pinned)
                {
                    EndSkid(acc);
                }
            }
        }

        private static bool ShouldEnd(Accident acc)
        {
            bool lostA = !Vehicles.IsAlive(acc.A);
            bool lostB = !Vehicles.IsAlive(acc.B);
            if (lostA)
            {
                Vehicles.Unpin(acc.A);
            }
            if (lostB && acc.B != 0)
            {
                Vehicles.Unpin(acc.B);
            }

            if (acc.Elapsed > Deadline + HeliGraceSeconds + MaxExtraSeconds)
            {
                Settings.Log("Accident exceeded the maximum time: closing.");
                return true;
            }
            return (acc.Outcome != Outcome.Pending && acc.EndTimer <= 0) || (lostA && lostB);
        }

        private static void Finish(Accident acc)
        {
            AccidentEvents.RaiseCleared(acc);
            Vehicle[] buf = Vehicles.Buffer;
            bool remove = acc.Level != AccidentLevel.Breakdown || acc.Arrived.Contains(ServiceKind.Police);

            foreach (ushort id in new[] { acc.A, acc.B })
            {
                if (id == 0)
                {
                    continue;
                }
                Vehicles.Unpin(id);
                if (remove && Vehicles.IsAlive(id) && Vehicles.IsCivilCar(buf[id].Info))
                {
                    Singleton<VehicleManager>.instance.ReleaseVehicle(id);
                }
            }

            foreach (Responder r in acc.Heading)
            {
                SendHome(r.Id);
            }
            foreach (ushort id in acc.OnScene)
            {
                SendHome(id);
            }

            Crew.Dismiss(acc);
            foreach (ushort id in acc.HeldCars)
            {
                Vehicles.Held[id] = false;
            }
            ReleaseSlowed(acc);
            Settings.Log("Accident closed (" + acc.Outcome + ", " + (int)acc.Elapsed + " s).");
        }

        private static void StopResponding(ushort id)
        {
            Vehicles.Responding[id] = false;
            Vehicles.PassJunction[id] = false;
        }

        public static void SendHome(ushort id)
        {
            StopResponding(id);
            Vehicles.Unpin(id);

            Vehicle[] buf = Vehicles.Buffer;
            if (Vehicles.IsAlive(id) && Vehicles.IsEmergency(buf[id].Info))
            {
                Vehicles.SirenOff(id);
                buf[id].m_flags &= ~Vehicle.Flags.Stopped;
                buf[id].Info.m_vehicleAI.SetTarget(id, ref buf[id], 0);
            }
        }

        public static void RefreshIcons()
        {
            lock (IconLock)
            {
                IconMarks.Clear();
                foreach (Accident a in Active)
                {
                    IconMarks.Add(new AccidentMark
                    {
                        Id = a.Id, Pos = a.Pos, Level = a.Level, Incoming = a.Incoming(), Follow = a.A, Segment = a.Segment,
                        Heading = a.Heading.Count, OnScene = a.OnScene.Count
                    });
                }
                TrafficStops.AddMarks(IconMarks);
                AccidentWarning.AddMark(IconMarks);
            }
        }
    }
}
