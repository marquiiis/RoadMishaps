using System.Collections.Generic;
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
        public string Reason;
        public Chase Chase;
        public bool Rolled;
        public bool Fleeing;
        public bool Arrest;
        public readonly List<ushort> Backups = new List<ushort>();
        public double BackupTimer;
    }
}
