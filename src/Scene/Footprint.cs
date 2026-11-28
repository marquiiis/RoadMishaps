using UnityEngine;

namespace RoadMishaps
{
    public struct Footprint
    {
        public readonly Vector2 Center;
        public readonly Vector2 Forward;
        public readonly Vector2 Right;
        public readonly float HalfLength;
        public readonly float HalfWidth;

        public Footprint(Vector3 center, Quaternion rotation, float length, float width, float margin)
        {
            Vector3 f = rotation * Vector3.forward;
            Vector2 flat = new Vector2(f.x, f.z);
            Forward = flat.sqrMagnitude < 0.0001f ? new Vector2(0f, 1f) : flat.normalized;
            Right = new Vector2(Forward.y, -Forward.x);
            Center = new Vector2(center.x, center.z);
            HalfLength = length * 0.5f + margin;
            HalfWidth = width * 0.5f + margin;
        }

        public bool Overlaps(Footprint other)
        {
            return !Separated(other, Forward) && !Separated(other, Right) &&
                   !Separated(other, other.Forward) && !Separated(other, other.Right);
        }

        private bool Separated(Footprint other, Vector2 axis)
        {
            float distance = Mathf.Abs(Vector2.Dot(other.Center - Center, axis));
            return distance > Radius(axis) + other.Radius(axis);
        }

        private float Radius(Vector2 axis)
        {
            return HalfLength * Mathf.Abs(Vector2.Dot(Forward, axis)) + HalfWidth * Mathf.Abs(Vector2.Dot(Right, axis));
        }
    }
}
