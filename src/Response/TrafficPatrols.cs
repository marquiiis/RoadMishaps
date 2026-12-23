using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class TrafficPatrols
    {
        private const int Wanted = 5;
        private const double LaunchSeconds = 10.0;
        private const double GuideSeconds = 2.0;
        private const float MinDistance = 300f;
        private const float MaxDistance = 1500f;
        private const float ArriveDistance = 60f;
        private const double StuckSeconds = 8.0;
        private const float StillSpeed = 1f;
        // private const float StepsPerSecond = 3.75f;

        private static readonly List<ushort> Cars = new List<ushort>();
        private static readonly Dictionary<ushort, double> Still = new Dictionary<ushort, double>();
        private static readonly System.Random Rnd = new System.Random();
        private static double launchTimer = LaunchSeconds;
        private static double guideTimer = GuideSeconds;

        public static void Reset()
        {
            Cars.Clear();
            Still.Clear();
            launchTimer = LaunchSeconds;
            guideTimer = GuideSeconds;
        }

        public static void Step(double dt)
        {
            bool enabled = Settings.ModEnabled.value && Settings.PoliceStops.value && TrafficStations.HasUsable();
            if (!enabled)
            {
                EndAll();
                return;
            }

            guideTimer -= dt;
            if (guideTimer <= 0)
            {
                guideTimer = GuideSeconds;
                Guide();
            }

            launchTimer -= dt;
            if (launchTimer <= 0)
            {
                launchTimer = LaunchSeconds;
                if (Cars.Count < Wanted)
                {
                    Launch();
                }
            }
        }

        // delegacia de transito nao recebe crime, entao sem isso as viaturas nunca saem
        private static void Launch()
        {
            ushort station = Dispatcher.TrafficPatrolStation();
            Vector3 target;
            if (station == 0 || !RandomTarget(station, out target))
            {
                return;
            }

            ushort veh = Dispatcher.StartPatrol(station, target);
            if (veh != 0)
            {
                Cars.Add(veh);
                Settings.Log("Traffic patrol: police " + veh + " left station " + station + " (" + Cars.Count + " on patrol).");
            }
        }

        private static void Guide()
        {
            Vehicle[] buf = Vehicles.Buffer;
            for (int i = Cars.Count - 1; i >= 0; i--)
            {
                ushort id = Cars[i];
                if (!Vehicles.Patrolling[id] || !Vehicles.IsAlive(id))
                {
                    Cars.RemoveAt(i);
                    Still.Remove(id);
                    continue;
                }

                double still;
                Still.TryGetValue(id, out still);
                still = Vehicles.Speed(id) < StillSpeed ? still + GuideSeconds : 0.0;
                Still[id] = still;

                Vector3 d = Vehicles.RespondPos[id] - buf[id].GetLastFramePosition();
                d.y = 0f;
                Vector3 target;
                bool arrived = d.sqrMagnitude <= ArriveDistance * ArriveDistance;
                if ((arrived || still >= StuckSeconds) && RandomTarget(buf[id].m_sourceBuilding, out target))
                {
                    Vehicles.RespondPos[id] = target;
                    Vehicles.Retarget(id, buf[id].m_targetBuilding);
                    Still[id] = 0.0;
                }
            }
        }

        private static void EndAll()
        {
            if (Cars.Count == 0)
            {
                return;
            }

            Still.Clear();
            foreach (ushort id in Cars)
            {
                if (Vehicles.Patrolling[id])
                {
                    Vehicles.Patrolling[id] = false;
                    Accidents.SendHome(id);
                }
            }
            Cars.Clear();
            Settings.Log("Traffic patrol: patrols ended.");
        }

        private static bool RandomTarget(ushort station, out Vector3 target)
        {
            target = Vector3.zero;
            if (station == 0)
            {
                return false;
            }

            Building[] bs = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
            Vector3 center = bs[station].m_position;
            int start = Rnd.Next(1, bs.Length);
            for (int n = 0; n < bs.Length - 1; n++)
            {
                ushort id = (ushort)(1 + (start + n) % (bs.Length - 1));
                if (id == station || !Dispatcher.IsUsableBuilding(bs[id]))
                {
                    continue;
                }

                Vector3 d = bs[id].m_position - center;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist >= MinDistance && dist <= MaxDistance)
                {
                    target = bs[id].m_position;
                    return true;
                }
            }
            return false;
        }
    }
}
