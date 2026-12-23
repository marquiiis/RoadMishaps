using System;
using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class JunctionPriority
    {
        public const float StopGap = 14f;

        private const float Approach = 30f;
        private const float Catch = 70f;
        private const float Inside = 9f;
        private const uint HoldFrames = 48;

        private static readonly uint[] HoldUntil = new uint[Vehicles.MaxIds];
        private static readonly Vector3[] HoldNode = new Vector3[Vehicles.MaxIds];
        private static readonly List<ushort> Near = new List<ushort>();

        private static volatile bool active;

        public static void Reset()
        {
            active = false;
            Array.Clear(HoldUntil, 0, HoldUntil.Length);
        }

        public static void Update(List<ushort> responders, uint frame)
        {
            active = true;
            NetNode[] nodes = Singleton<NetManager>.instance.m_nodes.m_buffer;
            foreach (ushort responder in responders)
            {
                ushort segment;
                ushort node;
                if (!NextJunction(responder, out segment, out node))
                {
                    continue;
                }

                Vector3 nodePos = nodes[node].m_position;
                if (Flat.Vector(nodePos - Vehicles.Buffer[responder].GetLastFramePosition()).sqrMagnitude > Approach * Approach)
                {
                    continue;
                }

                Vehicles.Nearby(nodePos, Catch, Near);
                foreach (ushort id in Near)
                {
                    if (id != responder && CanHold(id) && Approaches(id, segment, node, nodePos))
                    {
                        HoldUntil[id] = frame + HoldFrames;
                        HoldNode[id] = nodePos;
                    }
                }
            }
        }

        public static bool IsHeld(ushort id, out Vector3 node)
        {
            node = HoldNode[id];
            return active && HoldUntil[id] != 0 &&
                   Singleton<SimulationManager>.instance.m_currentFrameIndex <= HoldUntil[id];
        }

        private static bool NextJunction(ushort responder, out ushort segment, out ushort node)
        {
            segment = 0;
            node = 0;
            PathUnit.Position pos;
            if (!Vehicles.TryGetPathPosition(responder, out pos))
            {
                return false;
            }

            NetManager nm = Singleton<NetManager>.instance;
            Vehicle.Frame data = Vehicles.Buffer[responder].GetLastFrameData();
            Vector3 forward = data.m_rotation * Vector3.forward;
            ushort[] ends = { nm.m_segments.m_buffer[pos.m_segment].m_startNode, nm.m_segments.m_buffer[pos.m_segment].m_endNode };
            foreach (ushort end in ends)
            {
                Vector3 delta = Flat.Vector(nm.m_nodes.m_buffer[end].m_position - data.m_position);
                bool ahead = Vector3.Dot(delta, forward) > 0f;
                bool inside = delta.sqrMagnitude < Inside * Inside;
                if ((nm.m_nodes.m_buffer[end].m_flags & NetNode.Flags.Junction) != 0 && (ahead || inside))
                {
                    segment = pos.m_segment;
                    node = end;
                    return true;
                }
            }
            return false;
        }

        private static bool CanHold(ushort id)
        {
            Vehicle[] buf = Vehicles.Buffer;
            VehicleInfo info = buf[id].Info;
            return Vehicles.IsSpawned(buf, id) && buf[id].m_leadingVehicle == 0 && info != null &&
                   info.m_vehicleAI is CarAI && !Vehicles.IsEmergency(info) && !Vehicles.IsBusy(id) &&
                   (buf[id].m_flags & Vehicle.Flags.Emergency2) == 0;
        }

        private static bool Approaches(ushort id, ushort responderSegment, ushort node, Vector3 nodePos)
        {
            PathUnit.Position pos;
            if (!Vehicles.TryGetPathPosition(id, out pos) || pos.m_segment == responderSegment)
            {
                return false;
            }

            NetSegment seg = Singleton<NetManager>.instance.m_segments.m_buffer[pos.m_segment];
            if (seg.m_startNode != node && seg.m_endNode != node)
            {
                return false;
            }

            Vehicle.Frame data = Vehicles.Buffer[id].GetLastFrameData();
            Vector3 delta = Flat.Vector(nodePos - data.m_position);
            // quem ja entrou no cruzamento segue, pra liberar o caminho
            return delta.sqrMagnitude > Inside * Inside && Vector3.Dot(delta, data.m_rotation * Vector3.forward) > 0f;
        }

        // private static Vector3 Flat(Vector3 v)
        // {
        //     v.y = 0f;
        //     return v;
        // }
    }
}
