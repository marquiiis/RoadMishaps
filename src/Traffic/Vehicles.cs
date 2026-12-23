using System;
using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class Vehicles
    {
        public const int MaxIds = 65536;

        private const float DefaultWidth = 2f;

        public static readonly bool[] Pinned = new bool[MaxIds];
        public static readonly Vector3[] PinPos = new Vector3[MaxIds];
        public static readonly Quaternion[] PinRot = new Quaternion[MaxIds];
        public static readonly float[] PinTravel = new float[MaxIds];
        public static readonly float[] PinSteer = new float[MaxIds];

        public static readonly bool[] Held = new bool[MaxIds];
        public static readonly Vector3[] HoldPos = new Vector3[MaxIds];
        public static readonly float[] HoldGap = new float[MaxIds];
        public static readonly bool[] Slowed = new bool[MaxIds];

        public static readonly bool[] Responding = new bool[MaxIds];
        public static readonly bool[] PassJunction = new bool[MaxIds];
        public static readonly bool[] Patrolling = new bool[MaxIds];
        public static readonly byte[] Emergency = new byte[MaxIds];
        public static readonly bool[] Smoking = new bool[MaxIds];
        public static readonly bool[] Hazard = new bool[MaxIds];

        private const byte SirenMode = 2;
        private const byte LightsMode = 1;
        private const byte SceneMode = 3;
        public static readonly Vector3[] RespondPos = new Vector3[MaxIds];

        public static bool Retargeting;

        public static Vehicle[] Buffer
        {
            get { return Singleton<VehicleManager>.instance.m_vehicles.m_buffer; }
        }

        public static void Clear()
        {
            Array.Clear(Pinned, 0, MaxIds);
            Array.Clear(Responding, 0, MaxIds);
            Array.Clear(PassJunction, 0, MaxIds);
            Array.Clear(Patrolling, 0, MaxIds);
            Array.Clear(Held, 0, MaxIds);
            Array.Clear(Slowed, 0, MaxIds);
            Array.Clear(Emergency, 0, MaxIds);
            Array.Clear(Smoking, 0, MaxIds);
            Array.Clear(Hazard, 0, MaxIds);
        }

        public static void Siren(ushort id)
        {
            Emergency[id] = SirenMode;
            ApplyEmergency(id, ref Buffer[id]);
        }

        public static void LightsOnly(ushort id)
        {
            Emergency[id] = LightsMode;
            ApplyEmergency(id, ref Buffer[id]);
        }

        public static void OnScene(ushort id)
        {
            Emergency[id] = SceneMode;
            ApplyEmergency(id, ref Buffer[id]);
        }

        public static bool IsAtScene(ushort id)
        {
            return Emergency[id] == SceneMode;
        }

        public static void SirenOff(ushort id)
        {
            Emergency[id] = 0;
            Buffer[id].m_flags &= ~(Vehicle.Flags.Emergency1 | Vehicle.Flags.Emergency2);
        }

        public static void ApplyEmergency(ushort id, ref Vehicle vehicle)
        {
            if (Emergency[id] == SirenMode || Emergency[id] == SceneMode)
            {
                vehicle.m_flags = (vehicle.m_flags & ~Vehicle.Flags.Emergency1) | Vehicle.Flags.Emergency2;
            }
            else if (Emergency[id] == LightsMode)
            {
                vehicle.m_flags = (vehicle.m_flags & ~Vehicle.Flags.Emergency2) | Vehicle.Flags.Emergency1;
            }
        }

        public static void Forget(ushort id)
        {
            Pinned[id] = false;
            Held[id] = false;
            Slowed[id] = false;
            Responding[id] = false;
            PassJunction[id] = false;
            Patrolling[id] = false;
            Emergency[id] = 0;
            Smoking[id] = false;
            Hazard[id] = false;
        }

        public static bool IsBusy(ushort id)
        {
            return Pinned[id] || Responding[id];
        }

        public static bool IsGuided(ushort id)
        {
            return Pinned[id] || Responding[id] || Patrolling[id];
        }

        public static bool HasGoal(ushort id)
        {
            return Responding[id] || Patrolling[id];
        }

        public static void Pin(ushort id, float extraYaw)
        {
            Vehicle.Frame frame = Buffer[id].GetLastFrameData();
            PinPos[id] = frame.m_position;
            PinRot[id] = Quaternion.AngleAxis(extraYaw, Vector3.up) * frame.m_rotation;
            PinTravel[id] = frame.m_travelDistance;
            PinSteer[id] = 0f;
            Pinned[id] = true;
            PullOver.Forget(id);
            // sem o Stopped o jogo acha que travou e some com o carro
            Buffer[id].m_flags |= Vehicle.Flags.Stopped;
        }

        public static void Retarget(ushort id, ushort building)
        {
            Vehicle[] buf = Buffer;
            Retargeting = true;
            buf[id].Info.m_vehicleAI.SetTarget(id, ref buf[id], building);
            Retargeting = false;
        }

        public static void Unpin(ushort id)
        {
            if (!Pinned[id])
            {
                return;
            }
            Pinned[id] = false;
            Smoking[id] = false;
            Hazard[id] = false;
            if (IsAlive(id))
            {
                Buffer[id].m_flags &= ~Vehicle.Flags.Stopped;
            }
        }

        public static bool IsSingleBody(Vehicle[] buf, int id)
        {
            return buf[id].m_leadingVehicle == 0 && buf[id].m_trailingVehicle == 0;
        }

        public static float Speed(ushort id)
        {
            return Buffer[id].GetLastFrameVelocity().magnitude * Units.StepsPerSecond;
        }

        public static float Width(ushort id)
        {
            VehicleInfo info = Buffer[id].Info;
            return info != null && info.m_generatedInfo != null && info.m_generatedInfo.m_size.x > 0.5f
                ? info.m_generatedInfo.m_size.x
                : DefaultWidth;
        }

        public static bool IsAlive(ushort id)
        {
            return id != 0 && (Buffer[id].m_flags & Vehicle.Flags.Created) != 0;
        }

        public static bool IsSpawned(Vehicle[] buf, int id)
        {
            const Vehicle.Flags live = Vehicle.Flags.Created | Vehicle.Flags.Spawned;
            return (buf[id].m_flags & live) == live;
        }

        public static bool IsCivilCar(VehicleInfo info)
        {
            return info != null && (info.m_vehicleAI is PassengerCarAI || info.m_vehicleAI is CargoTruckAI);
        }

        public static bool IsEmergency(VehicleInfo info)
        {
            return info != null && (info.m_vehicleAI is AmbulanceAI || info.m_vehicleAI is FireTruckAI ||
                                    info.m_vehicleAI is PoliceCarAI || info.m_vehicleAI is MaintenanceTruckAI);
        }

        // usa a grade do jogo, bem mais leve que olhar todos os veiculos
        public static void Nearby(Vector3 center, float radius, List<ushort> result)
        {
            result.Clear();
            VehicleManager vm = Singleton<VehicleManager>.instance;
            Collect(vm.m_vehicleGrid, VehicleManager.VEHICLEGRID_RESOLUTION, VehicleManager.VEHICLEGRID_CELL_SIZE,
                center, radius, result);
            Collect(vm.m_vehicleGrid2, VehicleManager.VEHICLEGRID_RESOLUTION2, VehicleManager.VEHICLEGRID_CELL_SIZE2,
                center, radius, result);
        }

        private static void Collect(ushort[] grid, int resolution, float cellSize, Vector3 center, float radius,
            List<ushort> result)
        {
            Vehicle[] buf = Buffer;
            float half = resolution * 0.5f;
            int minX = Mathf.Max((int)((center.x - radius) / cellSize + half), 0);
            int minZ = Mathf.Max((int)((center.z - radius) / cellSize + half), 0);
            int maxX = Mathf.Min((int)((center.x + radius) / cellSize + half), resolution - 1);
            int maxZ = Mathf.Min((int)((center.z + radius) / cellSize + half), resolution - 1);
            float sqrRadius = radius * radius;

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    ushort id = grid[z * resolution + x];
                    int guard = 0;
                    while (id != 0 && guard++ < MaxIds)
                    {
                        Vector3 d = buf[id].GetLastFramePosition() - center;
                        d.y = 0f;
                        if (d.sqrMagnitude <= sqrRadius)
                        {
                            result.Add(id);
                        }
                        id = buf[id].m_nextGridVehicle;
                    }
                }
            }
        }

        public static bool TryGetPathPosition(ushort id, out PathUnit.Position pos)
        {
            pos = default(PathUnit.Position);
            Vehicle[] buf = Buffer;
            uint path = buf[id].m_path;
            if (path == 0)
            {
                return false;
            }
            return Singleton<PathManager>.instance.m_pathUnits.m_buffer[path]
                .GetPosition(buf[id].m_pathPositionIndex >> 1, out pos);
        }
    }
}
