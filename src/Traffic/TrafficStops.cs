using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class TrafficStops
    {
        // private const float FrameSeconds = 1f / 60f;
        private const double ScanSeconds = 45.0;
        private const double HuntSeconds = 1.0;
        // nao para o mesmo carro de novo por 10 minutos
        private const double RepeatSeconds = 600.0;
        private const int RecentLimit = 200;
        private const double MaxSeconds = 60.0;
        private const int MaxStops = 2;
        private const int FineChance = 30;
        private const int FineAmount = 1000;
        private const float MinAhead = 12f;
        private const float MaxAhead = 40f;
        private const float SameLane = 1.8f;
        private const float MaxHeight = 4f;
        private const float MinHeading = 0.85f;
        private const float MinSpeedSqr = 1f;
        private const float PullAhead = 14f;
        private const float PoliceGap = 8f;
        private const float PullMargin = 6f;
        private const float MaxPullAhead = 45f;
        private const float GlideBrake = 2.5f;
        private const float StopSpeedCap = 16f;
        // private const float StepsPerSecond = 3.75f;
        private const float CurbMargin = 0.1f;
        // private const float DefaultWidth = 2f;
        private const float MinSegmentLength = 40f;
        private const float StartClear = 30f;
        private const float JunctionAhead = 40f;
        private const double SignalGraceSeconds = 10.0;
        private const double IconRefreshSeconds = 0.5;
        private const int ArrestReward = 3000;
        private const byte RoleStop = 1;
        private const byte RoleChase = 2;
        private const int BackupCount = 2;
        private const double BackupRouteSeconds = 6.0;
        private const double PullAwaySeconds = 8.0;
        private const double MaxChaseSeconds = 60.0;
        // na fuga o carro abre ate 40 m, depois a policia encosta
        private const float FleeGap = 40f;
        private const float CatchGap = 10f;
        private const float PullAwayRate = 4f;
        private const float CloseRate = 2.5f;

        private static readonly List<TrafficStop> Active = new List<TrafficStop>();
        private static readonly Dictionary<ushort, double> Recent = new Dictionary<ushort, double>();
        private static readonly bool[] Fleeing = new bool[Vehicles.MaxIds];
        private static readonly byte[] Role = new byte[Vehicles.MaxIds];
        private static readonly List<ushort> Near = new List<ushort>();
        private static readonly System.Random Rnd = new System.Random();
        private static double timer = ScanSeconds;
        private static double clock;
        private static double huntTimer;
        private static bool hunting;
        private static int patrolsSeen;
        private static double iconTimer;
        private static int lastId;

        public static string StatusOf(ushort id)
        {
            switch (Role[id])
            {
                case RoleStop: return Lang.Get(Txt.StatusTrafficStop);
                case RoleChase: return Lang.Get(Txt.StatusChase);
                default: return null;
            }
        }

        public static bool IsFleeing(ushort id)
        {
            return Fleeing[id];
        }

        public static int Count
        {
            get { return Active.Count; }
        }

        public static void Reset()
        {
            Active.Clear();
            Recent.Clear();
            System.Array.Clear(Fleeing, 0, Fleeing.Length);
            hunting = false;
            System.Array.Clear(Role, 0, Role.Length);
            timer = ScanSeconds;
        }

        public static void AddMarks(List<AccidentMark> marks)
        {
            foreach (TrafficStop stop in Active)
            {
                marks.Add(new AccidentMark
                {
                    Id = stop.Id,
                    Pos = stop.Signalling ? Vehicles.Buffer[stop.Driver].GetLastFramePosition() : stop.Pos,
                    IsTrafficStop = true,
                    StopPulled = !stop.Signalling,
                    StopFleeing = stop.Fleeing,
                    Follow = stop.Driver
                });
            }
        }

        public static void Step(double dt)
        {
            clock += dt;
            if (!Settings.ModEnabled.value || !Settings.PoliceStops.value)
            {
                ReleaseAll();
                return;
            }

            for (int i = Active.Count - 1; i >= 0; i--)
            {
                if (Update(Active[i], dt))
                {
                    Release(Active[i]);
                    Active.RemoveAt(i);
                    Accidents.RefreshIcons();
                }
            }

            iconTimer -= dt;
            if (iconTimer <= 0 && Active.Exists(s => s.Signalling))
            {
                iconTimer = IconRefreshSeconds;
                Accidents.RefreshIcons();
            }

            timer -= dt;
            if (timer <= 0)
            {
                timer = ScanSeconds;
                if (hunting)
                {
                    Settings.Log("Traffic stop: no car to stop was found next to the " + patrolsSeen + " patrol car(s) in the last " +
                                 ScanSeconds + " s.");
                }
                else
                {
                    hunting = Rnd.Next(100) < Settings.PoliceStopChance.value;
                    huntTimer = 0;
                }
                patrolsSeen = 0;
            }

            if (hunting && Active.Count < MaxStops)
            {
                huntTimer -= dt;
                if (huntTimer <= 0)
                {
                    huntTimer = HuntSeconds;
                    hunting = !TryStart();
                }
            }
        }

        private static void ReleaseAll()
        {
            if (Active.Count == 0)
            {
                return;
            }

            foreach (TrafficStop stop in Active)
            {
                Release(stop);
            }
            Active.Clear();
            Accidents.RefreshIcons();
        }

        private static bool Update(TrafficStop stop, double dt)
        {
            stop.Elapsed += dt;
            if (!Vehicles.IsAlive(stop.Police) || !Vehicles.IsAlive(stop.Driver))
            {
                stop.Reason = "a vehicle was removed";
                return true;
            }

            if (stop.Signalling)
            {
                Vehicles.Siren(stop.Police);
                return Signal(stop, dt);
            }
            Vehicles.OnScene(stop.Police);
            if (stop.Elapsed >= MaxSeconds + Settings.PoliceStopWaitSeconds.value)
            {
                return true;
            }

            stop.PoliceGlide = StepGlide(stop.PoliceGlide);
            stop.DriverGlide = StepGlide(stop.DriverGlide);
            if (stop.PoliceGlide != null || stop.DriverGlide != null)
            {
                return false;
            }

            if (!stop.OfficerSent)
            {
                stop.OfficerSent = true;
                return !Crew.Inspect(stop.Police, stop.Driver);
            }
            if (Crew.IsInspecting(stop.Police))
            {
                return false;
            }

            Settle(stop);
            return true;
        }

        private static bool Signal(TrafficStop stop, double dt)
        {
            if (Vehicles.Responding[stop.Police] || Vehicles.IsBusy(stop.Driver))
            {
                stop.Reason = "a vehicle was called elsewhere";
                return true;
            }

            stop.Chase.Step();
            if (stop.Fleeing)
            {
                return Flee(stop, dt);
            }

            double follow = Settings.PoliceStopFollowSeconds.value;
            // se vem cruzamento, manda parar antes
            bool due = stop.Elapsed >= follow || Routing.NearJunctionAhead(stop.Driver, JunctionAhead);
            if (due && !stop.Rolled)
            {
                stop.Rolled = true;
                if (CanFlee(stop.Driver) && Rnd.Next(100) < Settings.PoliceChaseChance.value)
                {
                    StartFlee(stop);
                    return false;
                }
            }
            if (due && Begin(stop))
            {
                return false;
            }
            if (stop.Elapsed >= follow + SignalGraceSeconds)
            {
                stop.Reason = "no room to pull over";
                return true;
            }
            return false;
        }

        private static bool CanFlee(ushort driver)
        {
            VehicleInfo info = Vehicles.Buffer[driver].Info;
            return info != null && info.m_vehicleAI is PassengerCarAI;
        }

        private static void StartFlee(TrafficStop stop)
        {
            stop.Fleeing = true;
            stop.Arrest = true;
            stop.Elapsed = 0;
            Fleeing[stop.Driver] = true;
            Accidents.RefreshIcons();
            Role[stop.Police] = RoleChase;
            CallBackup(stop);
            Notifier.Say(Lang.Get(Txt.ChaseStarted));
            Settings.Log("Traffic stop: vehicle " + stop.Driver + " is fleeing from police " + stop.Police + ".");
        }

        private static bool Flee(TrafficStop stop, double dt)
        {
            LightPass.Allow(stop.Driver, Singleton<SimulationManager>.instance.m_currentFrameIndex);
            stop.BackupTimer -= dt;
            if (stop.BackupTimer <= 0)
            {
                stop.BackupTimer = BackupRouteSeconds;
                GuideBackup(stop);
            }
            float step = (float)dt;
            stop.Chase.Gap = stop.Elapsed < PullAwaySeconds
                ? Mathf.MoveTowards(stop.Chase.Gap, FleeGap, PullAwayRate * step)
                : Mathf.MoveTowards(stop.Chase.Gap, CatchGap, CloseRate * step);

            if (stop.Elapsed >= PullAwaySeconds && stop.Chase.Gap <= CatchGap + 0.01f && Begin(stop))
            {
                Settings.Log("Traffic stop: police " + stop.Police + " caught vehicle " + stop.Driver + ".");
                return false;
            }
            if (stop.Elapsed >= MaxChaseSeconds)
            {
                stop.Reason = "the suspect got away";
                Notifier.Say(Lang.Get(Txt.ChaseEscaped));
                return true;
            }
            return false;
        }

        private static void CallBackup(TrafficStop stop)
        {
            Vector3 pos = Vehicles.Buffer[stop.Driver].GetLastFramePosition();
            for (int i = 0; i < BackupCount; i++)
            {
                Responder backup = Dispatcher.SendOne(pos, ServiceKind.Police);
                if (backup == null)
                {
                    break;
                }
                stop.Backups.Add(backup.Id);
                Role[backup.Id] = RoleChase;
                Settings.Log("Traffic stop: police " + backup.Id + " is backing up the chase of vehicle " + stop.Driver + ".");
            }
            stop.BackupTimer = BackupRouteSeconds;
        }

        private static void GuideBackup(TrafficStop stop)
        {
            Vector3 pos = Vehicles.Buffer[stop.Driver].GetLastFramePosition();
            foreach (ushort id in stop.Backups)
            {
                if (Vehicles.IsAlive(id) && Vehicles.Responding[id] && !Vehicles.Pinned[id])
                {
                    Vehicles.RespondPos[id] = pos;
                    Vehicles.Retarget(id, Vehicles.Buffer[id].m_targetBuilding);
                }
            }
        }

        private static void Arrest(TrafficStop stop)
        {
            Vehicles.Unpin(stop.Driver);
            Singleton<VehicleManager>.instance.ReleaseVehicle(stop.Driver);
            Economy.Reward(ArrestReward);
            Notifier.Say(Economy.Simulated
                ? Lang.Get(Txt.ChaseArrestedReward, Economy.Format(ArrestReward))
                : Lang.Get(Txt.ChaseArrested));
            Settings.Log("Traffic stop: the suspect in vehicle " + stop.Driver + " was arrested.");
        }

        private static void Settle(TrafficStop stop)
        {
            if (stop.Arrest)
            {
                Arrest(stop);
                return;
            }

            if (Rnd.Next(100) >= FineChance)
            {
                Settings.Log("Traffic stop: nothing found.");
                return;
            }

            Economy.Reward(FineAmount);
            Notifier.Say(Economy.Simulated
                ? Lang.Get(Txt.StopFineReward, Economy.Format(FineAmount))
                : Lang.Get(Txt.StopFine));
            Settings.Log("Traffic stop: driver fined.");
        }

        private static Glide StepGlide(Glide glide)
        {
            if (glide == null)
            {
                return null;
            }
            glide.Step(Units.FrameSeconds);
            return glide.Done ? null : glide;
        }

        private static void Release(TrafficStop stop)
        {
            Remember(stop.Driver);
            Fleeing[stop.Driver] = false;
            Role[stop.Police] = 0;
            foreach (ushort id in stop.Backups)
            {
                Role[id] = 0;
                Accidents.SendHome(id);
            }
            stop.Backups.Clear();
            Crew.DismissVehicle(stop.Police);
            Vehicles.Unpin(stop.Driver);
            Vehicles.Unpin(stop.Police);
            if (Vehicles.IsAlive(stop.Police))
            {
                Vehicles.SirenOff(stop.Police);
                Vehicles.Retarget(stop.Police, Vehicles.Buffer[stop.Police].m_targetBuilding);
            }
            Settings.Log(stop.Signalling
                ? "Traffic stop: police " + stop.Police + " gave up on vehicle " + stop.Driver + " (" +
                  (stop.Reason ?? "stopped") + ")."
                : "Traffic stop: police " + stop.Police + " released vehicle " + stop.Driver + ".");
        }

        private static bool TryStart()
        {
            Vehicle[] buf = Vehicles.Buffer;
            bool trafficOnly = TrafficStations.HasUsable();
            int start = 1 + Rnd.Next(buf.Length - 1);
            int seen = 0;
            for (int n = 1; n < buf.Length; n++)
            {
                int i = 1 + (start + n) % (buf.Length - 1);
                if (!IsPatrolling(buf, i, trafficOnly))
                {
                    continue;
                }
                seen++;
                if (TryStop((ushort)i))
                {
                    return true;
                }
            }
            patrolsSeen = Mathf.Max(patrolsSeen, seen);
            return false;
        }

        private static bool IsPatrolling(Vehicle[] buf, int id, bool trafficOnly)
        {
            VehicleInfo info = buf[id].Info;
            return Vehicles.IsSpawned(buf, id) && info != null && info.m_vehicleAI is PoliceCarAI &&
                   (!trafficOnly || TrafficStations.Contains(buf[id].m_sourceBuilding)) &&
                   (buf[id].m_flags & Vehicle.Flags.GoingBack) == 0 && buf[id].m_transferSize == 0 &&
                   info.m_class.m_level < ItemClass.Level.Level4 && Vehicles.IsSingleBody(buf, id) &&
                   !Vehicles.IsBusy((ushort)id) && (buf[id].m_flags & Vehicle.Flags.Emergency2) == 0 &&
                   buf[id].GetLastFrameVelocity().sqrMagnitude >= MinSpeedSqr;
        }

        private static bool TryStop(ushort police)
        {
            Vehicle[] buf = Vehicles.Buffer;
            Vehicle.Frame data = buf[police].GetLastFrameData();
            Vector3 forward = data.m_rotation * Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
            {
                return false;
            }
            forward.Normalize();

            PathUnit.Position policeLane;
            if (!Vehicles.TryGetPathPosition(police, out policeLane))
            {
                return false;
            }

            Quaternion toLocal = Quaternion.Inverse(Quaternion.LookRotation(forward));
            Vector3 center = data.m_position + forward * ((MinAhead + MaxAhead) * 0.5f);
            Vehicles.Nearby(center, (MaxAhead - MinAhead) * 0.5f + SameLane, Near);

            foreach (ushort id in Near)
            {
                Vector3 local = toLocal * (buf[id].GetLastFramePosition() - data.m_position);
                if (Mathf.Abs(local.y) <= MaxHeight && Mathf.Abs(local.x) <= SameLane && local.z >= MinAhead &&
                    local.z <= MaxAhead && CanBeStopped(buf, id, forward) && IsGoodRoad(id, policeLane))
                {
                    Active.Add(new TrafficStop
                    {
                        Id = -(++lastId), Police = police, Driver = id, Signalling = true, Chase = new Chase(police, id)
                    });
                    Role[police] = RoleStop;
                    Vehicles.Patrolling[police] = false;
                    Accidents.RefreshIcons();
                    Settings.Log("Traffic stop: police " + police + " is signalling vehicle " + id + " to pull over.");
                    return true;
                }
            }
            return false;
        }

        private static bool WasStopped(ushort id)
        {
            double at;
            return Recent.TryGetValue(id, out at) && clock - at < RepeatSeconds;
        }

        private static void Remember(ushort id)
        {
            if (Recent.Count >= RecentLimit)
            {
                List<ushort> old = new List<ushort>();
                foreach (KeyValuePair<ushort, double> entry in Recent)
                {
                    if (clock - entry.Value >= RepeatSeconds)
                    {
                        old.Add(entry.Key);
                    }
                }
                foreach (ushort key in old)
                {
                    Recent.Remove(key);
                }
            }
            Recent[id] = clock;
        }

        private static bool CanBeStopped(Vehicle[] buf, ushort id, Vector3 forward)
        {
            Vector3 heading = buf[id].GetLastFrameData().m_rotation * Vector3.forward;
            heading.y = 0f;
            return Vehicles.IsSpawned(buf, id) && Vehicles.IsCivilCar(buf[id].Info) && Vehicles.IsSingleBody(buf, id) &&
                   !Vehicles.IsBusy(id) && !Vehicles.Held[id] && !Active.Exists(s => s.Driver == id) && !WasStopped(id) &&
                   heading.sqrMagnitude > 0.01f &&
                   Vector3.Dot(heading.normalized, forward) >= MinHeading &&
                   buf[id].GetLastFrameVelocity().sqrMagnitude >= MinSpeedSqr;
        }

        private static bool IsGoodRoad(ushort driver, PathUnit.Position policeLane)
        {
            PathUnit.Position pos;
            if (!Vehicles.TryGetPathPosition(driver, out pos) || pos.m_segment != policeLane.m_segment ||
                pos.m_lane != policeLane.m_lane || !Routing.IsPublicRoad(pos.m_segment) ||
                Singleton<NetManager>.instance.m_segments.m_buffer[pos.m_segment].m_averageLength < MinSegmentLength)
            {
                return false;
            }

            return !Routing.NearJunctionAhead(driver, StartClear);
        }

        private static bool Begin(TrafficStop stop)
        {
            ushort police = stop.Police;
            ushort driver = stop.Driver;
            Vector3 forward = Vehicles.Buffer[driver].GetLastFrameData().m_rotation * Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
            {
                return false;
            }
            forward.Normalize();

            Vector3 here = Vehicles.Buffer[driver].GetLastFramePosition();
            Vector3 curbDir = Vector3.Cross(Vector3.up, forward) * SceneLayout.CurbSign();

            PathUnit.Position pos;
            if (!Vehicles.TryGetPathPosition(driver, out pos) || !Routing.IsPublicRoad(pos.m_segment))
            {
                return false;
            }

            float offset = Routing.LaneOffsetAt(pos.m_segment, pos.m_lane, here, -1f);
            if (offset < 0f)
            {
                return false;
            }

            Accident spot = new Accident { Pos = here, Forward = forward, Segment = pos.m_segment, LaneOffset = offset };
            spot.BlockedLanes.Add(pos.m_lane);

            float room = Routing.CurbRoomFrom(pos.m_segment, pos.m_lane, here, curbDir);
            float driverSpeed = Vehicles.Speed(driver);
            float ahead = Mathf.Clamp(driverSpeed * driverSpeed / (2f * GlideBrake) + PullMargin, PullAhead, MaxPullAhead);

            Vector3 driverPos, policePos;
            Quaternion driverRot, policeRot;
            if (!Slots(spot, driver, police, room, ahead, out driverPos, out driverRot, out policePos, out policeRot) &&
                !Slots(spot, driver, police, room, PullAhead, out driverPos, out driverRot, out policePos, out policeRot))
            {
                return false;
            }

            Vehicles.Pin(driver, 0f);
            if (!Vehicles.Pinned[police])
            {
                Vehicles.Pin(police, 0f);
            }
            Glide driverGlide = Glide.Create(driver, driverPos, driverRot, driverSpeed, StopSpeedCap);
            Glide policeGlide = Glide.Create(police, policePos, policeRot, driverSpeed, StopSpeedCap);
            if (driverGlide == null || policeGlide == null)
            {
                Vehicles.Unpin(driver);
                return false;
            }

            stop.Signalling = false;
            stop.Chase = null;
            stop.Fleeing = false;
            Fleeing[driver] = false;
            stop.Elapsed = 0;
            stop.Pos = driverPos;
            stop.DriverGlide = driverGlide;
            stop.PoliceGlide = policeGlide;
            Accidents.RefreshIcons();
            Settings.Log("Traffic stop: police " + police + " pulled over vehicle " + driver + ".");
            return true;
        }

        private static bool Slots(Accident spot, ushort driver, ushort police, float room, float ahead, out Vector3 driverPos,
            out Quaternion driverRot, out Vector3 policePos, out Quaternion policeRot)
        {
            policePos = Vector3.zero;
            policeRot = Quaternion.identity;
            return SceneLayout.LaneSlot(spot, driver, ahead, ShiftFor(driver, room), out driverPos, out driverRot) &&
                   SceneLayout.LaneSlot(spot, police, ahead - PoliceGap, ShiftFor(police, room), out policePos, out policeRot);
        }

        // private static float SpeedOf(ushort id)
        // {
        //     return Vehicles.Buffer[id].GetLastFrameVelocity().magnitude * StepsPerSecond;
        // }

        private static float ShiftFor(ushort id, float room)
        {
            return Mathf.Max(room - Vehicles.Width(id) * 0.5f - CurbMargin, 0f);
        }
    }
}
