using UnityEngine;

namespace RoadMishaps
{
    public static class Flat
    {
        public static Vector3 Vector(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        public static float Distance(Vector3 a, Vector3 b)
        {
            return Vector(a - b).magnitude;
        }

        public static Vector3 Direction(Vector3 v, float minSqrLength)
        {
            v.y = 0f;
            return v.sqrMagnitude < minSqrLength ? Vector3.zero : v.normalized;
        }
    }
}
