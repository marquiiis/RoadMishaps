using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class Candidates
    {
        public const double HeavyRain = 0.6;

        private const int Tries = 400;
        private const int CameraChance = 80;
        private const float PartnerRadius = 40f;
        private static readonly List<ushort> Near = new List<ushort>();
        private static readonly System.Random Rnd = new System.Random();

        public static double RainLevel()
        {
            WeatherManager w = Singleton<WeatherManager>.instance;
            return Mathf.Clamp01(Mathf.Max((float)w.m_currentRain, (float)w.m_groundWetness * 0.7f));
        }

        public static double RainMultiplier(double rain)
        {
            return 1.0 + 3.0 * rain;
        }

        public static bool TryPick(out ushort vehicle, out byte density)
        {
            // if (CameraWatch.Focused && Rnd.Next(100) < CameraChance && TryPickNearCamera(out vehicle, out density))
            // {
            //     return true;
            // }

            vehicle = 0;
            density = 0;

            Vehicle[] buf = Vehicles.Buffer;
            double bestScore = -1;

            for (int i = 0; i < Tries; i++)
            {
                ushort id = (ushort)(1 + Rnd.Next(buf.Length - 1));
                byte d;
                if (!IsEligible(buf, id, out d))
                {
                    continue;
                }

                double dn = d / 255.0;
                double score = Rnd.NextDouble() * (1.0 + dn * dn * 8.0);
                if (score > bestScore)
                {
                    bestScore = score;
                    vehicle = id;
                    density = d;
                }
            }
            return vehicle != 0;
        }

        private static bool TryPickNearCamera(out ushort vehicle, out byte density)
        {
            vehicle = 0;
            density = 0;

            Vehicle[] buf = Vehicles.Buffer;
            double bestScore = -1;
            Vehicles.Nearby(CameraWatch.Pos, CameraWatch.Radius, Near);
            foreach (ushort id in Near)
            {
                byte d;
                if (!IsEligible(buf, id, out d))
                {
                    continue;
                }

                double score = Rnd.NextDouble();
                if (score > bestScore)
                {
                    bestScore = score;
                    vehicle = id;
                    density = d;
                }
            }
            return vehicle != 0;
        }

        public static ushort FindPartner(ushort a)
        {
            Vehicle[] buf = Vehicles.Buffer;
            Vector3 pos = buf[a].GetLastFramePosition();
            ushort partner = 0;
            float bestSqr = PartnerRadius * PartnerRadius;

            Vehicles.Nearby(pos, PartnerRadius, Near);
            foreach (ushort id in Near)
            {
                int i = id;
                if (id == a || Vehicles.IsBusy(id) || !Vehicles.IsSpawned(buf, i) || !Vehicles.IsCivilCar(buf[i].Info) ||
                    !Vehicles.IsSingleBody(buf, i))
                {
                    continue;
                }

                Vector3 delta = buf[i].GetLastFramePosition() - pos;
                if (Mathf.Abs(delta.y) > 8f)
                {
                    continue;
                }

                float sqr = delta.sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    partner = id;
                }
            }
            return partner;
        }

        public static bool CanSwerveCrash(ushort id)
        {
            byte density;
            PathUnit.Position pos;
            return IsEligible(Vehicles.Buffer, id, out density) && Vehicles.TryGetPathPosition(id, out pos) &&
                   !Routing.IsSingleLane(pos.m_segment, pos.m_lane) && Reachability.IsServiceable(id) && FindPartner(id) != 0;
        }

        private static bool IsEligible(Vehicle[] buf, ushort id, out byte density)
        {
            density = 0;
            if (!Vehicles.IsSpawned(buf, id) || Vehicles.IsBusy(id) || !Vehicles.IsCivilCar(buf[id].Info) ||
                !Vehicles.IsSingleBody(buf, id) || buf[id].GetLastFrameVelocity().sqrMagnitude < 4f ||
                Singleton<GameAreaManager>.instance.PointOutOfArea(buf[id].GetLastFramePosition()))
            {
                return false;
            }

            PathUnit.Position pos;
            if (!Vehicles.TryGetPathPosition(id, out pos) || !Routing.IsPublicRoad(pos.m_segment))
            {
                return false;
            }

            density = Singleton<NetManager>.instance.m_segments.m_buffer[pos.m_segment].m_trafficDensity;
            return true;
        }
    }
}
