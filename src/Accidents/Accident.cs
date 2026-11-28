using System.Collections.Generic;
using UnityEngine;

namespace RoadMishaps
{
    public class Accident
    {
        public int Id;
        public ushort A;
        public ushort B;
        public Vector3 Pos;
        public Vector3 Forward = Vector3.forward;
        public ushort Segment;
        public float LaneOffset;
        public readonly List<byte> BlockedLanes = new List<byte>();
        public bool SingleLane;
        public int CorridorLane = -1;
        public bool CiviliansUseWreckLane;
        public readonly List<ushort> HeldCars = new List<ushort>();
        public readonly List<ushort> SlowedCars = new List<ushort>();

        public double Elapsed;
        public double DispatchTimer;
        public double EndTimer;
        public double LaneTimer;
        public double HoldTimer;
        public double HeliRetry;

        public bool CrewRecalled;
        public bool Dispatched;
        public bool HeliRequested;
        public ushort HeliId;
        public int Replacements;
        public int BypassCount;
        public Outcome Outcome;

        public AccidentLevel Level;
        public readonly HashSet<ServiceKind> Required = new HashSet<ServiceKind>();
        public readonly HashSet<ServiceKind> Arrived = new HashSet<ServiceKind>();

        public readonly List<Responder> Heading = new List<Responder>();
        public readonly List<ushort> OnScene = new List<ushort>();
        public readonly List<Responder> Attending = new List<Responder>();
        public readonly List<ServiceKind> Waiting = new List<ServiceKind>();
        public double RetryTimer;
        public double RescueAt = -1.0;
        public bool NoHeliLogged;

        public int PoliceTotal;
        public int PoliceArrived;
        public float PoliceSide;

        public readonly List<Glide> Glides = new List<Glide>();
        public readonly List<Flip> Flips = new List<Flip>();
        public readonly List<Skid> Impacts = new List<Skid>();
        public readonly List<Vector3> ReservedSlots = new List<Vector3>();
        public Skid Skid;
        public RoadKind Road;
        public SceneShape Shape;
        public readonly bool[,] SlotUsed = new bool[3, SceneTemplates.MaxSlots];
        public readonly List<Footprint> Footprints = new List<Footprint>();
        public float SceneRear;
        public float SceneShift;
        public bool Closed;

        public bool HasGroundTeam
        {
            get { return Required.Count > 0; }
        }

        public bool GroundTeamArrived
        {
            get
            {
                return HasGroundTeam && Required.IsSubsetOf(Arrived) && !IsHeading(ServiceKind.Police) &&
                       !Waiting.Contains(ServiceKind.Police);
            }
        }

        public bool HasRescueTeam
        {
            get { return Required.Contains(ServiceKind.Ambulance) || Required.Contains(ServiceKind.Fire); }
        }

        public bool RescueArrived
        {
            get
            {
                foreach (ServiceKind kind in Required)
                {
                    if (kind != ServiceKind.Police && !Arrived.Contains(kind))
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        public bool AmbulanceMissing
        {
            get
            {
                return Dispatched && Required.Contains(ServiceKind.Ambulance) && !Arrived.Contains(ServiceKind.Ambulance) &&
                       !IsHeading(ServiceKind.Ambulance) && !Waiting.Contains(ServiceKind.Ambulance);
            }
        }

        public bool MustStopIn(int lane)
        {
            return lane >= 0 && (SingleLane || Closed || lane == CorridorLane || BlockedLanes.Contains((byte)lane));
        }

        public bool AvoidsLane(int lane)
        {
            return lane == CorridorLane || (!CiviliansUseWreckLane && BlockedLanes.Contains((byte)lane));
        }

        public Responder[] Incoming()
        {
            List<Responder> incoming = new List<Responder>(Heading);
            incoming.AddRange(Attending);
            if (HeliId != 0)
            {
                incoming.Add(new Responder { Id = HeliId, Kind = ServiceKind.Ambulance });
            }            return incoming.ToArray();
        }

        public bool IsHeading(ServiceKind kind)
        {
            return Heading.Exists(r => r.Kind == kind);
        }

        public void MarkArrived(ServiceKind kind)
        {
            Arrived.Add(kind);
        }

        public bool IsWreck(ushort id)
        {
            return id != 0 && (id == A || id == B);
        }
    }
}
