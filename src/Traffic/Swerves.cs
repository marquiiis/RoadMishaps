using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class Swerves
    {
        private const float MinSpeedSqr = 9f;
        private const float MinTurnDot = 0.99985f;
        private const float MaxLaneDot = 0.988f;
        private const float MinLaneOffset = 0.1f;
        private const float MaxLaneOffset = 0.9f;
        private const uint CooldownFrames = 1024;
        private const int CrashPercent = 50;

        private static readonly uint[] NextCheck = new uint[Vehicles.MaxIds];
        private static readonly System.Random Rnd = new System.Random();
        private static ushort candidate;

        public static volatile bool Open;

        public static void Reset()
        {
            Open = false;
            candidate = 0;
            System.Array.Clear(NextCheck, 0, Vehicles.MaxIds);
        }

        public static ushort Take()
        {
            ushort id = candidate;
            candidate = 0;
            return id;
        }

        public static void Check(ushort id, ref Vehicle vehicle, ref Vehicle.Frame frame)
        {
            if (candidate != 0 || frame.m_velocity.sqrMagnitude < MinSpeedSqr)
            {
                return;
            }

            Vector3 forward = frame.m_rotation * Vector3.forward;
            Vector3 lastForward = vehicle.GetLastFrameData().m_rotation * Vector3.forward;
            if (Vector3.Dot(forward, lastForward) > MinTurnDot || !Vehicles.IsCivilCar(vehicle.Info))
            {
                return;
            }

            uint now = Singleton<SimulationManager>.instance.m_currentFrameIndex;
            PathUnit.Position pos;
            if (now < NextCheck[id] || !Vehicles.TryGetPathPosition(id, out pos) || pos.m_segment == 0)
            {
                return;
            }

            NetLane[] lanes = Singleton<NetManager>.instance.m_lanes.m_buffer;
            uint lane = PathManager.GetLaneID(pos);
            Vector3 closest;
            float offset;
            lanes[lane].GetClosestPosition(frame.m_position, out closest, out offset);
            // nas pontas da rua o carro vira por causa do cruzamento, nao conta
            if (offset < MinLaneOffset || offset > MaxLaneOffset)
            {
                return;
            }

            Vector3 tangent = lanes[lane].m_bezier.Tangent(offset);
            tangent.y = 0f;
            forward.y = 0f;
            if (Mathf.Abs(Vector3.Dot(forward.normalized, tangent.normalized)) > MaxLaneDot)
            {
                return;
            }

            NextCheck[id] = now + CooldownFrames;
            if (Rnd.Next(100) < CrashPercent)
            {
                candidate = id;
            }
        }
    }
}
