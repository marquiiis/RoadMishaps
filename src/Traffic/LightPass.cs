using System;
using ColossalFramework;

namespace RoadMishaps
{
    public static class LightPass
    {
        private const uint PassFrames = 300;

        private static readonly uint[] Until = new uint[Vehicles.MaxIds];

        public static void Reset()
        {
            Array.Clear(Until, 0, Until.Length);
        }

        public static void Allow(ushort id, uint frame)
        {
            if (Until[id] < frame)
            {
                Settings.Log("Vehicle " + id + " may cross red lights.");
            }
            Until[id] = frame + PassFrames;
        }

        public static bool Allowed(ushort id)
        {
            return Until[id] != 0 && Settings.ModEnabled.value &&
                   Singleton<SimulationManager>.instance.m_currentFrameIndex <= Until[id];
        }
    }
}
