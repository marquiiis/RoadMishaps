using System.Collections.Generic;
using UnityEngine;

namespace RoadMishaps
{
    public class Chase
    {
        private const float MinGap = 12f;
        private const float MaxGap = 25f;
        private const float MinStep = 0.2f;

        private readonly ushort police;
        private readonly ushort driver;
        private float gap;
        private readonly List<Vector3> trail = new List<Vector3>();

        public Chase(ushort police, ushort driver)
        {
            this.police = police;
            this.driver = driver;
            Vector3 from = Vehicles.Buffer[police].GetLastFramePosition();
            Vector3 to = Vehicles.Buffer[driver].GetLastFramePosition();
            trail.Add(from);
            trail.Add(to);
            gap = Mathf.Clamp(Flat.Vector(to - from).magnitude, MinGap, MaxGap);
            Vehicles.Pin(police, 0f);
        }

        public float Gap
        {
            get { return gap; }
            set { gap = value; }
        }

        public void Step()
        {
            Vector3 head = Vehicles.Buffer[driver].GetSmoothPosition(driver);
            if ((head - trail[trail.Count - 1]).sqrMagnitude >= MinStep * MinStep)
            {
                trail.Add(head);
            }

            float need = gap;
            for (int i = trail.Count - 1; i >= 0; i--)
            {
                Vector3 back = trail[i];
                float length = Flat.Vector(head - back).magnitude;
                if (length >= need && length > 0.001f)
                {
                    Place(Vector3.Lerp(head, back, need / length), head - back);
                    if (i > 0)
                    {
                        trail.RemoveRange(0, i);
                    }
                    return;
                }
                need -= length;
                head = back;
            }
            Place(trail[0], trail[trail.Count - 1] - trail[0]);
        }

        private void Place(Vector3 pos, Vector3 direction)
        {
            Vector3 flat = Flat.Vector(direction);
            Vehicles.PinTravel[police] += Flat.Vector(pos - Vehicles.PinPos[police]).magnitude;
            Vehicles.PinPos[police] = pos;
            Vehicles.PinSteer[police] = 0f;
            if (flat.sqrMagnitude > 0.0001f)
            {
                Vehicles.PinRot[police] = Quaternion.LookRotation(direction.normalized);
            }
        }

        // private static Vector3 Flat(Vector3 v)
        // {
        //     v.y = 0f;
        //     return v;
        // }
    }
}
