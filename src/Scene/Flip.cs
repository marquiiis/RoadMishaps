using System;
using UnityEngine;

namespace RoadMishaps
{
    public class Flip
    {
        private const float Seconds = 1.2f;
        private const float Hop = 1.1f;
        private const float BounceStart = 0.8f;
        private const float Bounce = 0.25f;
        private const float LiftSide = 0.9f;
        private const float LiftRoof = 1.5f;

        private ushort id;
        private Vector3 basePos;
        private Quaternion from;
        private Quaternion to;
        private float lift;
        private float t;

        public static bool CanFlip(ushort id)
        {
            VehicleInfo info = id == 0 ? null : Vehicles.Buffer[id].Info;
            return info != null && info.m_vehicleAI is PassengerCarAI;
        }

        public static Flip TryCreate(ushort id, System.Random rnd)
        {
            return CanFlip(id) && rnd.Next(100) < Settings.FlipChance.value ? Create(id, rnd) : null;
        }

        public static Flip Create(ushort id, System.Random rnd)
        {
            // 15% cai de teto, o resto tomba de lado
            bool roof = rnd.Next(100) < 15;
            float roll = roof ? 180f : (rnd.Next(2) == 0 ? 90f : -90f);
            Quaternion start = Vehicles.PinRot[id];
            Vehicles.Smoking[id] = true;

            return new Flip
            {
                id = id,
                basePos = Vehicles.PinPos[id],
                from = start,
                to = Quaternion.AngleAxis(roll, start * Vector3.forward) * start,
                lift = roof ? LiftRoof : LiftSide
            };
        }

        public bool Step(float dt)
        {
            if (!Vehicles.Pinned[id])
            {
                return false;
            }

            t += dt / Seconds;
            float k = Mathf.Clamp01(t);
            float eased = Mathf.SmoothStep(0f, 1f, k);

            Vector3 p = basePos;
            p.y += lift * eased + Mathf.Sin(Mathf.PI * k) * Hop;
            // quicadinha no final
            if (k > BounceStart)
            {
                p.y += Mathf.Sin((k - BounceStart) / (1f - BounceStart) * Mathf.PI) * Bounce;
            }
            Vehicles.PinPos[id] = p;
            Vehicles.PinRot[id] = Quaternion.Slerp(from, to, eased);
            return t < 1f;
        }
    }
}
