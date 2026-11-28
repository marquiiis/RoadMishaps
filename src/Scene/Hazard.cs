using UnityEngine;

namespace RoadMishaps
{
    public static class Hazard
    {
        private const float Period = 0.8f;
        private const float OnShare = 0.5f;
        private const float Bright = 5f;

        public static void Apply(ushort vehicle, ref Vector4 lightState)
        {
            if (Vehicles.IsAtScene(vehicle))
            {
                lightState.x = Bright;
                lightState.y = Bright;
            }

            if (!Vehicles.Hazard[vehicle] || !Settings.VisualEffects.value)
            {
                return;
            }

            float on = Mathf.Repeat(Time.realtimeSinceStartup, Period) < Period * OnShare ? Bright : 0f;
            lightState.z = on;
            lightState.w = on;
        }
    }
}
