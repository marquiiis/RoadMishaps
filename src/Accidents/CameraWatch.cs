using UnityEngine;

namespace RoadMishaps
{
    public static class CameraWatch
    {
        public const float Radius = 300f;
        public const double Multiplier = 2.0;

        private const double StillSeconds = 60.0;
        private const float MoveTolerance = 40f;

        private static Vector3 anchor;
        private static double still;
        private static volatile bool focused;
        private static volatile float x;
        private static volatile float z;

        public static bool Focused
        {
            get { return focused; }
        }

        public static Vector3 Pos
        {
            get { return new Vector3(x, 0f, z); }
        }

        public static void Reset()
        {
            still = 0;
            focused = false;
        }

        public static void Update(float dt)
        {
            CameraController cam = ToolsModifierControl.cameraController;
            if (cam == null)
            {
                Reset();
                return;
            }

            Vector3 target = cam.m_targetPosition;
            target.y = 0f;
            if ((target - anchor).sqrMagnitude > MoveTolerance * MoveTolerance)
            {
                anchor = target;
                still = 0;
                if (focused)
                {
                    focused = false;
                    Settings.Log("Camera moved: accidents are spread over the city again.");
                }
                return;
            }

            still += dt;
            if (!focused && still >= StillSeconds)
            {
                x = anchor.x;
                z = anchor.z;
                focused = true;
                Settings.Log("Camera still for " + StillSeconds + " s: more accidents around it.");
            }
        }
    }
}
