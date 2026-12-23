using UnityEngine;

namespace RoadMishaps
{
    public struct AccidentMark
    {
        public Vector3 Pos;
        public AccidentLevel Level;
        public bool IsTrafficStop;
        public bool StopPulled;
        public bool StopFleeing;
        public bool IsWarning;
        public ushort Follow;
        public ushort Segment;
        public int Heading;
        public int OnScene;
        public int Id;
        public Responder[] Incoming;
    }
}
