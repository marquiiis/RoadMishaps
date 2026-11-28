namespace RoadMishaps
{
    public struct SceneSlot
    {
        public readonly float Forward;
        public readonly float Side;
        public readonly float Angle;

        public SceneSlot(float forward, float side, float angle)
        {
            Forward = forward;
            Side = side;
            Angle = angle;
        }
    }
}
