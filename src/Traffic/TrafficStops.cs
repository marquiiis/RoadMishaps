using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class TrafficStops
    {
        private const float FrameSeconds = 1f / 60f;
        private const double ScanSeconds = 45.0;
        private const double MaxSeconds = 60.0;
        private const int MaxStops = 2;
        private const int FineChance = 30;
        private const int FineAmount = 1000;
        private const float MinAhead = 12f;
        private const float MaxAhead = 30f;
        private const float SameLane = 1.8f;
        private const float MaxHeight = 4f;
        private const float MinHeading = 0.85f;
        private const float MinSpeedSqr = 4f;
        private const float PullAhead = 14f;
        private const float PoliceGap = 8f;
        private const float CurbMargin = 0.1f;
        private const float DefaultWidth = 2f;
        private const float MinSegmentLength = 60f;
        private const float MinOffset = 0.25f;
        private const float MaxOffset = 0.75f;
        private const double SignalSeconds = 5.0;
        private const double SignalMaxSeconds = 20.0;
        private const float SignalMaxDistance = 80f;
        private const double IconRefreshSeconds = 0.5;

        private static readonly List<TrafficStop> Active = new List<TrafficStop>();
        private static readonly List<ushort> Near = new List<ushort>();
        private static readonly System.Random Rnd = new System.Random();
        private static double timer = ScanSeconds;
        private static double iconTimer;
        private static int lastId;

        public static void Reset()
        {
            Active.Clear();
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
                    Follow = stop.Driver
                });
            }
        }

        public static void Step(double dt)
        {
            if (!Settings.ModEnabled.value || !Settings.PoliceStopsAvailable || !Settings.PoliceStops.value)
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
                if (Active.Count < MaxStops && Rnd.Next(100) < Settings.PoliceStopChance.value)
                {
                    TryStart();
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
                return true;
            }

            if (stop.Signalling)
            {
                Vehicles.Siren(stop.Police);
                return Signal(stop);
            }
            Vehicles.OnScene(stop.Police);
            if (stop.Elapsed >= MaxSeconds)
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

            Settle();
            return true;
        }

        private static bool Signal(TrafficStop stop)
        {
            Vehicle[] buf = Vehicles.Buffer;
            Vector3 gap = buf[stop.Driver].GetLastFramePosition() - buf[stop.Police].GetLastFramePosition();
            if (Vehicles.IsBusy(stop.Police) || Vehicles.IsBusy(stop.Driver) || stop.Elapsed >= SignalMaxSeconds ||
                gap.sqrMagnitude > SignalMaxDistance * SignalMaxDistance)
            {
                return true;
            }
            if (stop.Elapsed >= SignalSeconds)
            {
                Begin(stop);
            }
            return false;
        }

        private static void Settle()
        {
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
            glide.Step(FrameSeconds);
            return glide.Done ? null : glide;
        }

        private static void Release(TrafficStop stop)
        {
            Crew.DismissVehicle(stop.Police);
            Vehicles.Unpin(stop.Driver);
            Vehicles.Unpin(stop.Police);
            if (Vehicles.IsAlive(stop.Police))
            {
                Vehicles.SirenOff(stop.Police);
            }
            Settings.Log(stop.Signalling
                ? "Traffic stop: vehicle " + stop.Driver + " could not pull over, police " + stop.Police + " gave up."
                : "Traffic stop: police " + stop.Police + " released vehicle " + stop.Driver + ".");
        }

        private static void TryStart()
        {
            Vehicle[] buf = Vehicles.Buffer;
            int start = 1 + Rnd.Next(buf.Length - 1);
            for (int n = 1; n < buf.Length; n++)
            {
                int i = 1 + (start + n) % (buf.Length - 1);
                if (IsPatrolling(buf, i) && TryStop((ushort)i))
                {
                    return;
                }
            }
        }

        private static bool IsPatrolling(Vehicle[] buf, int id)
        {
            VehicleInfo info = buf[id].Info;
            return Vehicles.IsSpawned(buf, id) && info != null && info.m_vehicleAI is PoliceCarAI &&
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

            Quaternion toLocal = Quaternion.Inverse(Quaternion.LookRotation(forward));
            Vector3 center = data.m_position + forward * ((MinAhead + MaxAhead) * 0.5f);
            Vehicles.Nearby(center, (MaxAhead - MinAhead) * 0.5f + SameLane, Near);

            foreach (ushort id in Near)
            {
                Vector3 local = toLocal * (buf[id].GetLastFramePosition() - data.m_position);
                if (Mathf.Abs(local.y) <= MaxHeight && Mathf.Abs(local.x) <= SameLane && local.z >= MinAhead &&
                    local.z <= MaxAhead && CanBeStopped(buf, id, forward))
                {
                    Active.Add(new TrafficStop { Id = -(++lastId), Police = police, Driver = id, Signalling = true });
                    Accidents.RefreshIcons();
                    Settings.Log("Traffic stop: police " + police + " is signalling vehicle " + id + " to pull over.");
                    return true;
                }
            }
            return false;
        }

        private static bool CanBeStopped(Vehicle[] buf, ushort id, Vector3 forward)
        {
            Vector3 heading = buf[id].GetLastFrameData().m_rotation * Vector3.forward;
            heading.y = 0f;
            return Vehicles.IsSpawned(buf, id) && Vehicles.IsCivilCar(buf[id].Info) && Vehicles.IsSingleBody(buf, id) &&
                   !Vehicles.IsBusy(id) && !Vehicles.Held[id] && !Active.Exists(s => s.Driver == id) &&
                   heading.sqrMagnitude > 0.01f &&
                   Vector3.Dot(heading.normalized, forward) >= MinHeading &&
                   buf[id].GetLastFrameVelocity().sqrMagnitude >= MinSpeedSqr;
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
            if (!Vehicles.TryGetPathPosition(driver, out pos) || !Routing.IsCurbLane(pos.m_segment, pos.m_lane, here, curbDir) ||
                Singleton<NetManager>.instance.m_segments.m_buffer[pos.m_segment].m_averageLength < MinSegmentLength)
            {
                return false;
            }

            float offset = Routing.LaneOffsetAt(pos.m_segment, pos.m_lane, here, -1f);
            if (offset < MinOffset || offset > MaxOffset)
            {
                return false;
            }

            Accident spot = new Accident { Pos = here, Forward = forward, Segment = pos.m_segment, LaneOffset = offset };
            spot.BlockedLanes.Add(pos.m_lane);

            float room = Routing.CurbRoom(pos.m_segment, pos.m_lane);
            Vector3 driverPos, policePos;
            Quaternion driverRot, policeRot;
            if (!SceneLayout.LaneSlot(spot, driver, PullAhead, ShiftFor(driver, room), out driverPos, out driverRot) ||
                !SceneLayout.LaneSlot(spot, police, PullAhead - PoliceGap, ShiftFor(police, room), out policePos, out policeRot))
            {
                return false;
            }

            Vehicles.Pin(driver, 0f);
            Vehicles.Pin(police, 0f);
            stop.Signalling = false;
            stop.Elapsed = 0;
            stop.Pos = driverPos;
            stop.DriverGlide = Glide.Create(driver, driverPos, driverRot);
            stop.PoliceGlide = Glide.Create(police, policePos, policeRot);
            Accidents.RefreshIcons();
            Settings.Log("Traffic stop: police " + police + " pulled over vehicle " + driver + ".");
            return true;
        }

        private static float ShiftFor(ushort id, float room)
        {
            VehicleInfo info = Vehicles.Buffer[id].Info;
            float width = info != null && info.m_generatedInfo != null && info.m_generatedInfo.m_size.x > 0.5f
                ? info.m_generatedInfo.m_size.x
                : DefaultWidth;
            return Mathf.Max(room - width * 0.5f - CurbMargin, 0f);
        }
    }
}
