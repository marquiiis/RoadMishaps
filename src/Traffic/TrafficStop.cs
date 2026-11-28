using UnityEngine;

namespace RoadMishaps
{
    public class TrafficStop
    {
        public int Id;
        public Vector3 Pos;
        public ushort Police;
        public ushort Driver;
        public bool Signalling;
        public Glide PoliceGlide;
        public Glide DriverGlide;
        public bool OfficerSent;
        public double Elapsed;
    }
}
