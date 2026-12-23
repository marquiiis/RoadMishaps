using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class Crew
    {
        private class Member
        {
            public ushort Instance;
            public uint Citizen;
            public ServiceKind Kind;
            public ushort Vehicle;
            public Accident Accident;
            public Vector3 Door;
            public Vector3 Target;
            public Vector3 Face;
            public int Leg;
            public double Wait;
            public double LegTime;
            public bool Leaving;
            public ushort Stopped;
            public bool Visited;
        }

        private const int Paramedics = 2;
        private const int Firemen = 2;
        private const int Officers = 1;
        private const float ReachRadius = 2.2f;
        private const float WreckSide = 2.6f;
        private const float RoadEdge = 1.5f;
        // se travar no caminho, desiste e vai pro proximo passo
        private const double LegTimeout = 40.0;
        private const Citizen.AgePhase CrewAge = (Citizen.AgePhase)6;
        private const VehicleInfo.DoorType ExitDoor = (VehicleInfo.DoorType)2;

        private static readonly Dictionary<ushort, Member> Members = new Dictionary<ushort, Member>();
        private static readonly List<ushort> Gone = new List<ushort>();
        private static readonly System.Random Rnd = new System.Random();

        public static void Reset()
        {
            Members.Clear();
        }

        public static void Deploy(Accident acc, ushort vehicle, ServiceKind kind)
        {
            if (!Vehicles.IsAlive(vehicle))
            {
                return;
            }

            int count = kind == ServiceKind.Ambulance ? Paramedics : kind == ServiceKind.Fire ? Firemen : Officers;
            int created = 0;
            for (int i = 0; i < count; i++)
            {
                // so o primeiro paramedico leva a maca
                if (Spawn(acc, vehicle, kind, 0, kind == ServiceKind.Ambulance && i == 0))
                {
                    created++;
                }
            }
            Settings.Log("Crew: " + created + " " + kind + " left vehicle " + vehicle + ".");
        }

        public static bool Inspect(ushort police, ushort stopped)
        {
            return Spawn(null, police, ServiceKind.Police, stopped, false);
        }

        public static bool IsInspecting(ushort police)
        {
            foreach (Member m in Members.Values)
            {
                if (m.Stopped != 0 && m.Vehicle == police)
                {
                    return true;
                }
            }
            return false;
        }

        public static void DismissVehicle(ushort police)
        {
            Gone.Clear();
            foreach (Member m in Members.Values)
            {
                if (m.Stopped != 0 && m.Vehicle == police)
                {
                    Gone.Add(m.Instance);
                }
            }
            foreach (ushort id in Gone)
            {
                Release(Members[id]);
                Members.Remove(id);
            }
        }

        public static void Recall(Accident acc)
        {
            foreach (Member m in Members.Values)
            {
                if (m.Accident == acc && !m.Leaving)
                {
                    m.Leaving = true;
                    m.Wait = 0;
                    SetTarget(m, m.Door, Vehicles.Buffer[m.Vehicle].GetLastFramePosition());
                }
            }
        }

        public static void Dismiss(Accident acc)
        {
            Gone.Clear();
            foreach (Member m in Members.Values)
            {
                if (m.Accident == acc)
                {
                    Gone.Add(m.Instance);
                }
            }
            foreach (ushort id in Gone)
            {
                Release(Members[id]);
                Members.Remove(id);
            }
        }

        public static void Tick(double dt)
        {
            if (Members.Count == 0)
            {
                return;
            }

            CitizenInstance[] instances = Singleton<CitizenManager>.instance.m_instances.m_buffer;
            Gone.Clear();

            foreach (Member m in Members.Values)
            {
                if ((instances[m.Instance].m_flags & CitizenInstance.Flags.Created) == 0 ||
                    instances[m.Instance].m_citizen != m.Citizen)
                {
                    Gone.Add(m.Instance);
                    continue;
                }

                m.LegTime += dt;
                Vector3 pos = instances[m.Instance].GetLastFramePosition();
                Vector3 d = m.Target - pos;
                d.y = 0f;
                bool reached = d.sqrMagnitude <= ReachRadius * ReachRadius;

                if (m.Leaving)
                {
                    if (reached || m.LegTime > LegTimeout)
                    {
                        Gone.Add(m.Instance);
                    }
                    continue;
                }

                if (reached)
                {
                    m.Wait -= dt;
                }
                if ((reached && m.Wait <= 0) || m.LegTime > LegTimeout)
                {
                    NextLeg(m);
                }
            }

            foreach (ushort id in Gone)
            {
                Member m;
                if (Members.TryGetValue(id, out m))
                {
                    Release(m);
                    Members.Remove(id);
                }
            }
        }

        private static CitizenInfo StretcherInfo()
        {
            uint count = (uint)PrefabCollection<CitizenInfo>.LoadedCount();
            for (uint i = 0; i < count; i++)
            {
                CitizenInfo info = PrefabCollection<CitizenInfo>.GetLoaded(i);
                ParamedicAI ai = info != null ? info.m_citizenAI as ParamedicAI : null;
                if (ai != null && ai.m_hasStretcher)
                {
                    return info;
                }
            }
            return null;
        }

        private static bool Spawn(Accident acc, ushort vehicle, ServiceKind kind, ushort stopped, bool stretcher)
        {
            CitizenManager cm = Singleton<CitizenManager>.instance;
            SimulationManager sim = Singleton<SimulationManager>.instance;
            Vehicle[] vs = Vehicles.Buffer;
            VehicleInfo vinfo = vs[vehicle].Info;

            Citizen.Gender gender = (Citizen.Gender)(kind == ServiceKind.Ambulance ? 1 : 0);
            CitizenInfo info = (stretcher ? StretcherInfo() : null) ??
                               cm.GetGroupCitizenInfo(ref sim.m_randomizer, vinfo.m_class.m_service, gender,
                                   Citizen.SubCulture.Generic, CrewAge);
            if (info == null)
            {
                return false;
            }

            uint citizen;
            if (!cm.CreateCitizen(out citizen, 90, sim.m_randomizer.Int32(256), ref sim.m_randomizer, info.m_gender))
            {
                return false;
            }

            ushort instance;
            if (!cm.CreateCitizenInstance(out instance, ref sim.m_randomizer, info, citizen))
            {
                cm.ReleaseCitizen(citizen);
                return false;
            }

            Vector3 door = vs[vehicle].GetRandomDoorPosition(ref sim.m_randomizer, ExitDoor);
            if (door.sqrMagnitude < 1f)
            {
                door = vs[vehicle].GetLastFramePosition();
            }

            CitizenInstance[] instances = cm.m_instances.m_buffer;
            info.m_citizenAI.SetCurrentVehicle(instance, ref instances[instance], 0, 0u, door);

            ushort building = vs[vehicle].m_sourceBuilding != 0 ? vs[vehicle].m_sourceBuilding : vs[vehicle].m_targetBuilding;
            Member m = new Member
            {
                Instance = instance,
                Citizen = citizen,
                Kind = kind,
                Vehicle = vehicle,
                Accident = acc,
                Door = door,
                Leg = Rnd.Next(4),
                Stopped = stopped
            };
            Members[instance] = m;
            NextLeg(m);

            info.m_citizenAI.SetTarget(instance, ref instances[instance], building);
            cm.m_citizens.m_buffer[citizen].SetVehicle(citizen, vehicle, 0u);
            Steer(m);
            return true;
        }

        private static void NextLeg(Member m)
        {
            if (m.Stopped != 0)
            {
                NextInspectLeg(m);
                return;
            }

            m.Leg++;
            Accident acc = m.Accident;

            switch (m.Kind)
            {
                case ServiceKind.Police:
                    {
                        float angle = (float)(Rnd.NextDouble() * Mathf.PI * 2.0);
                        float radius = 7f + (float)Rnd.NextDouble() * 7f;
                        Vector3 p = acc.Pos + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                        p.y = acc.Pos.y;
                        m.Wait = 2.0 + Rnd.NextDouble() * 4.0;
                        SetTarget(m, KeepOnRoad(p, acc.Segment), acc.Pos);
                        break;
                    }

                case ServiceKind.Ambulance:
                    {
                        int step = m.Leg % 3;
                        // volta na ambulancia e depois vai de novo nos carros
                        if (step == 2)
                        {
                            m.Wait = 4.0;
                            SetTarget(m, m.Door, Vehicles.Buffer[m.Vehicle].GetLastFramePosition());
                        }
                        else
                        {
                            ushort wreck = step == 0 || acc.B == 0 ? acc.A : acc.B;
                            m.Wait = 8.0 + Rnd.NextDouble() * 4.0;
                            SetTarget(m, KeepOnRoad(BesideWreck(wreck, m.Door), acc.Segment), Vehicles.PinPos[wreck]);
                        }
                        break;
                    }

                default:
                    {
                        ushort wreck = m.Leg % 2 == 0 || acc.B == 0 ? acc.A : acc.B;
                        m.Wait = 6.0 + Rnd.NextDouble() * 4.0;
                        SetTarget(m, KeepOnRoad(BesideWreck(wreck, m.Door), acc.Segment), Vehicles.PinPos[wreck]);
                        break;
                    }
            }
        }

        private static void NextInspectLeg(Member m)
        {
            if (m.Visited)
            {
                m.Leaving = true;
                m.Wait = 0;
                SetTarget(m, KeepOnRoad(m.Door, StopSegment(m)), Vehicles.Buffer[m.Vehicle].GetLastFramePosition());
                return;
            }

            m.Visited = true;
            m.Wait = Settings.PoliceStopWaitSeconds.value;
            SetTarget(m, KeepOnRoad(BesideWreck(m.Stopped, m.Door), StopSegment(m)), Vehicles.PinPos[m.Stopped]);
        }

        private static ushort StopSegment(Member m)
        {
            PathUnit.Position pos;
            return Vehicles.TryGetPathPosition(m.Stopped, out pos) ? pos.m_segment : (ushort)0;
        }

        private static Vector3 BesideWreck(ushort wreck, Vector3 from)
        {
            Vector3 center = Vehicles.PinPos[wreck];
            Vector3 side = Vehicles.PinRot[wreck] * Vector3.right;
            side.y = 0f;
            side = side.sqrMagnitude < 0.01f ? Vector3.right : side.normalized;
            if (Vector3.Dot(from - center, side) < 0f)
            {
                side = -side;
            }

            Vector3 p = center + side * WreckSide + Vector3.Cross(Vector3.up, side) * (float)(Rnd.NextDouble() * 2.0 - 1.0);
            p.y = center.y;
            return p;
        }

        private static Vector3 KeepOnRoad(Vector3 p, ushort segment)
        {
            NetSegment[] segs = Singleton<NetManager>.instance.m_segments.m_buffer;
            if (segment == 0 || (segs[segment].m_flags & NetSegment.Flags.Created) == 0 || segs[segment].Info == null)
            {
                return p;
            }

            Vector3 center;
            Vector3 dir;
            segs[segment].GetClosestPositionAndDirection(p, out center, out dir);
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            side.y = 0f;
            if (side.sqrMagnitude < 0.01f)
            {
                return p;
            }

            side.Normalize();
            float half = Mathf.Max(segs[segment].Info.m_halfWidth - RoadEdge, 0f);
            float lateral = Mathf.Clamp(Vector3.Dot(p - center, side), -half, half);
            Vector3 result = center + side * lateral;
            result.y = p.y;
            return result;
        }

        private static void SetTarget(Member m, Vector3 target, Vector3 face)
        {
            m.Target = target;
            m.Face = face;
            m.LegTime = 0;
            Steer(m);
        }

        private static void Steer(Member m)
        {
            CitizenInstance[] instances = Singleton<CitizenManager>.instance.m_instances.m_buffer;
            if (!Members.ContainsKey(m.Instance) || (instances[m.Instance].m_flags & CitizenInstance.Flags.Created) == 0)
            {
                return;
            }
            Apply(ref instances[m.Instance], m);
        }

        public static bool Guide(ushort instance, ref CitizenInstance data)
        {
            Member m;
            if (!Members.TryGetValue(instance, out m))
            {
                return false;
            }
            Apply(ref data, m);
            return true;
        }

        public static bool IsCrew(ushort instance)
        {
            return Members.ContainsKey(instance);
        }

        private static void Apply(ref CitizenInstance data, Member m)
        {
            Vector3 target = m.Target;
            Vector3 d = target - data.GetLastFramePosition();
            d.y = 0f;
            if (d.sqrMagnitude > ReachRadius * ReachRadius)
            {
                data.m_flags &= ~CitizenInstance.Flags.AtTarget;
            }
            data.m_targetPos = new Vector4(target.x, target.y, target.z, 1f);

            Vector3 look = m.Face - target;
            look.y = 0f;
            data.m_targetDir = look.sqrMagnitude > 0.01f ? new Vector2(look.x, look.z).normalized : Vector2.zero;
        }

        private static void Release(Member m)
        {
            CitizenManager cm = Singleton<CitizenManager>.instance;
            if ((cm.m_instances.m_buffer[m.Instance].m_flags & CitizenInstance.Flags.Created) != 0 &&
                cm.m_instances.m_buffer[m.Instance].m_citizen == m.Citizen)
            {
                cm.ReleaseCitizenInstance(m.Instance);
            }
            if (m.Citizen != 0)
            {
                cm.ReleaseCitizen(m.Citizen);
            }
        }
    }
}
