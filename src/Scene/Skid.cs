using UnityEngine;

namespace RoadMishaps
{
    public class Skid
    {
        private ushort id;
        private Vector3 start;
        private Vector3 target;
        private Quaternion fromRot;
        private Quaternion toRot;
        private float seconds;
        private float t;

        public static Skid Create(ushort id, Vector3 target, Quaternion targetRot, float seconds)
        {
            return new Skid
            {
                id = id,
                start = Vehicles.PinPos[id],
                target = target,
                fromRot = Vehicles.PinRot[id],
                toRot = targetRot,
                seconds = seconds
            };
        }

        public bool Step(float dt)
        {
            if (!Vehicles.Pinned[id])
            {
                return false;
            }
            t += dt / seconds;
            float k = Mathf.Clamp01(t);
            float eased = 1f - (1f - k) * (1f - k);

            Vector3 next = Vector3.Lerp(start, target, eased);
            Vehicles.PinTravel[id] += Vector3.Distance(Vehicles.PinPos[id], next);
            Vehicles.PinPos[id] = next;
            Vehicles.PinRot[id] = Quaternion.Slerp(fromRot, toRot, eased);
            return t < 1f;
        }
    }
}
