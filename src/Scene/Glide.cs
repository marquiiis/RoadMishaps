using UnityEngine;

namespace RoadMishaps
{
    public class Glide
    {
        private const float Brake = 2.5f;
        private const float SpeedUp = 2f;
        private const float SlowDown = 4f;
        private const float MaxSpeed = 4f;
        private const float MinDistance = 5f;
        private const float WheelBase = 3f;
        private const float MaxSteer = 0.6f;
        private const float SteerSmoothing = 0.2f;

        public ushort Id;
        public ServiceKind Kind;
        public Vector3 Target;
        public Quaternion TargetRot;
        public bool Done;

        private Vector3 p0;
        private Vector3 c1;
        private Vector3 c2;
        private float length;
        private float travelled;
        private float speed;
        private float cap;
        private Vector3 lastDir;
        private float steer;

        public static Glide Create(ushort id, Vector3 target, Quaternion targetRot)
        {
            Vector3 start = Vehicles.PinPos[id];
            Vector3 t0 = Flat(Vehicles.PinRot[id] * Vector3.forward);
            if (t0 == Vector3.zero)
            {
                return null;
            }

            Vector3 flat = target - start;
            flat.y = 0f;
            float dist = flat.magnitude;
            if (dist < MinDistance || Vector3.Dot(flat / dist, t0) < 0.35f)
            {
                return null;
            }

            Vector3 t1 = Flat(targetRot * Vector3.forward);
            if (t1 == Vector3.zero)
            {
                t1 = t0;
            }

            float k = Mathf.Max(dist * 0.45f, 3f);
            float v0 = Mathf.Min(Vehicles.Buffer[id].GetLastFrameVelocity().magnitude, MaxSpeed);

            Glide g = new Glide
            {
                Id = id,
                Target = target,
                TargetRot = targetRot,
                p0 = start,
                c1 = start + t0 * k,
                c2 = target - t1 * k,
                speed = v0,
                cap = MaxSpeed,
                lastDir = t0
            };
            g.length = Mathf.Max(g.MeasureLength(), 0.5f);
            return g;
        }

        public void Step(float dt)
        {
            float remaining = Mathf.Max(length - travelled, 0f);
            float want = Mathf.Max(Mathf.Min(cap, Mathf.Sqrt(2f * Brake * remaining)), 1f);
            speed = want > speed ? Mathf.Min(want, speed + SpeedUp * dt) : Mathf.Max(want, speed - SlowDown * dt);

            float step = speed * dt;
            travelled += step;
            Vehicles.PinTravel[Id] += step;

            if (travelled >= length - 0.05f)
            {
                Vehicles.PinPos[Id] = Target;
                Vehicles.PinRot[Id] = TargetRot;
                Vehicles.PinSteer[Id] = 0f;
                Done = true;
                return;
            }

            float u = travelled / length;
            Vector3 tan = Tangent(u);
            tan = tan.sqrMagnitude < 0.0001f ? lastDir : tan.normalized;

            float turn = Mathf.Atan2(Vector3.Cross(lastDir, tan).y, Vector3.Dot(lastDir, tan));
            float wantSteer = step > 0.0001f ? Mathf.Clamp(turn / step * WheelBase, -MaxSteer, MaxSteer) : steer;
            steer = Mathf.Lerp(steer, wantSteer, SteerSmoothing);
            lastDir = tan;

            Vehicles.PinPos[Id] = Point(u);
            Vehicles.PinRot[Id] = Quaternion.LookRotation(tan);
            Vehicles.PinSteer[Id] = steer;
        }

        private float MeasureLength()
        {
            float len = 0f;
            Vector3 prev = p0;
            for (int i = 1; i <= 10; i++)
            {
                Vector3 q = Point(i / 10f);
                len += Vector3.Distance(prev, q);
                prev = q;
            }
            return len;
        }

        private Vector3 Point(float u)
        {
            float v = 1f - u;
            return v * v * v * p0 + 3f * v * v * u * c1 + 3f * v * u * u * c2 + u * u * u * Target;
        }

        private Vector3 Tangent(float u)
        {
            float v = 1f - u;
            return 3f * v * v * (c1 - p0) + 6f * v * u * (c2 - c1) + 3f * u * u * (Target - c2);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 0.01f ? Vector3.zero : v.normalized;
        }
    }
}
