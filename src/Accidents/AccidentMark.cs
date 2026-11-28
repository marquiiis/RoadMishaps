using UnityEngine;

namespace RoadMishaps
{
    public struct AccidentMark
    {
        public Vector3 Pos;
        public AccidentLevel Level;
        public bool IsTrafficStop;
        public bool StopPulled;
        public ushort Follow;
        public int Id;
        public Responder[] Incoming;
    }
}
