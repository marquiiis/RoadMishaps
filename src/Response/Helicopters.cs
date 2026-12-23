using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class Helicopters
    {
        private class Flight
        {
            public ushort Id;
            public Vector3 Landing;
            public double Airborne;
            public double Still;
            public double GroundTimer;
            public bool Landed;
        }

        private static readonly Dictionary<ushort, Flight> Flights = new Dictionary<ushort, Flight>();
        private static readonly List<ushort> Done = new List<ushort>();

        private const float LandOffset = 13f;
        private const float ArriveRadius = 80f;
        private const double StillSeconds = 1.5;
        private const double GroundSeconds = 48.0;
        private const float MaxGroundStep = 3f;
        private const float RoadLandDistance = 20f;
        private const double MaxFlightSeconds = 240.0;

        public static void Reset()
        {
            foreach (ushort id in Flights.Keys)
            {
                Vehicles.Responding[id] = false;
            }
            Flights.Clear();
        }

        public static bool IsOnGround(ushort id)
        {
            Flight f;
            return Flights.TryGetValue(id, out f) && f.Landed;
        }

        public static bool Exists(ushort id)
        {
            return Flights.ContainsKey(id);
        }

        public static ushort Launch(Vector3 accPos, Vector3 forward)
        {
            ushort depot = FindDepot(accPos);
            if (depot == 0)
            {
                return 0;
            }

            Building[] bs = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
            VehicleManager vm = Singleton<VehicleManager>.instance;
            SimulationManager sim = Singleton<SimulationManager>.instance;
            ItemClass c = bs[depot].Info.m_class;

            VehicleInfo info = vm.GetRandomVehicleInfo(ref sim.m_randomizer, c.m_service, c.m_subService, c.m_level,
                VehicleInfo.VehicleType.Helicopter);
            if (info == null || !(info.m_vehicleAI is HelicopterAI))
            {
                Settings.Log("Helicopter: helipad " + depot + " has no helicopter.");
                return 0;
            }

            TransferManager.TransferReason reason = c.m_service == ItemClass.Service.HealthCare
                ? TransferManager.TransferReason.Sick
                : TransferManager.TransferReason.Fire;

            ushort id;
            if (!vm.CreateVehicle(out id, ref sim.m_randomizer, info, bs[depot].m_position, reason, true, false))
            {
                Settings.Log("Helicopter: could not create the vehicle (vehicle limit?).");
                return 0;
            }

            Vector3 landing = PickLanding(accPos, forward);
            Vehicles.RespondPos[id] = landing;
            Vehicles.Responding[id] = true;

            Vehicle[] vs = Vehicles.Buffer;
            info.m_vehicleAI.SetSource(id, ref vs[id], depot);
            Vehicles.Retarget(id, depot);

            Flights[id] = new Flight { Id = id, Landing = landing };
            Settings.Log("Helicopter " + id + " (" + info.name + ") left helipad " + depot + ".");
            return id;
        }

        public static void Tick(double dt)
        {
            if (Flights.Count == 0)
            {
                return;
            }

            Vehicle[] vs = Vehicles.Buffer;
            Done.Clear();

            foreach (Flight f in Flights.Values)
            {
                if (!Vehicles.IsAlive(f.Id))
                {
                    Settings.Log("Helicopter " + f.Id + " was removed by the game.");
                    Done.Add(f.Id);
                    continue;
                }

                if (f.Landed)
                {
                    Vehicles.LightsOnly(f.Id);
                    f.GroundTimer -= dt;
                    if (f.GroundTimer <= 0)
                    {
                        SendHome(f.Id);
                        Done.Add(f.Id);
                        Settings.Log("Helicopter " + f.Id + " returning to the helipad.");
                    }
                    continue;
                }

                Vehicles.Siren(f.Id);
                f.Airborne += dt;
                Vector3 pos = vs[f.Id].GetLastFramePosition();
                bool near = Flat.Distance(pos, f.Landing) <= ArriveRadius;
                bool still = vs[f.Id].GetLastFrameVelocity().sqrMagnitude < 1f;
                f.Still = near && still ? f.Still + dt : 0.0;

                if (f.Still >= StillSeconds)
                {
                    f.Landed = true;
                    f.GroundTimer = GroundSeconds;
                    Settings.Log("Helicopter " + f.Id + " landed after " + (int)f.Airborne + " s in the air.");
                }
                else if (f.Airborne >= MaxFlightSeconds)
                {
                    Settings.Log("Helicopter " + f.Id + " could not land.");
                    SendHome(f.Id);
                    Done.Add(f.Id);
                }
            }

            foreach (ushort id in Done)
            {
                Flights.Remove(id);
            }
        }

        private static void SendHome(ushort id)
        {
            Vehicles.Responding[id] = false;
            if (Vehicles.IsAlive(id))
            {
                Vehicle[] vs = Vehicles.Buffer;
                Vehicles.SirenOff(id);
                vs[id].Info.m_vehicleAI.SetTarget(id, ref vs[id], 0);
            }
        }

        // private static float FlatDistance(Vector3 a, Vector3 b)
        // {
        //     Vector3 d = a - b;
        //     d.y = 0f;
        //     return d.magnitude;
        // }

        private static ushort FindDepot(Vector3 pos)
        {
            ushort health = NearestDepot(pos, ItemClass.Service.HealthCare);
            return health != 0 ? health : NearestDepot(pos, ItemClass.Service.FireDepartment);
        }

        private static ushort NearestDepot(Vector3 pos, ItemClass.Service service)
        {
            BuildingManager bm = Singleton<BuildingManager>.instance;
            Building[] bs = bm.m_buildings.m_buffer;
            FastList<ushort> list = bm.GetServiceBuildings(service);
            ushort best = 0;
            float bestSqr = float.MaxValue;

            for (int n = 0; n < list.m_size; n++)
            {
                ushort i = list.m_buffer[n];
                if (i == 0 || !Dispatcher.IsWorking(bs[i]))
                {
                    continue;
                }

                BuildingInfo info = bs[i].Info;
                HelicopterDepotAI ai = info.m_buildingAI as HelicopterDepotAI;
                if (ai == null || ai.m_helicopterCount <= 0 || info.m_class.m_service != service ||
                    Dispatcher.CountOwnVehicles(bs[i]) >= ai.m_helicopterCount)
                {
                    continue;
                }

                float sqr = (bs[i].m_position - pos).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = i;
                }
            }
            return best;
        }

        private static Vector3 PickLanding(Vector3 accPos, Vector3 forward)
        {
            TerrainManager terrain = Singleton<TerrainManager>.instance;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3[] sides = { accPos + right * LandOffset, accPos - right * LandOffset };

            foreach (Vector3 side in sides)
            {
                float ground = terrain.SampleDetailHeight(side);
                if (Mathf.Abs(ground - accPos.y) <= MaxGroundStep && IsClear(side))
                {
                    return new Vector3(side.x, ground, side.z);
                }
            }

            Vector3 onRoad = accPos + forward * RoadLandDistance;
            onRoad.y = Mathf.Max(accPos.y, terrain.SampleDetailHeight(onRoad));
            return onRoad;
        }

        private static bool IsClear(Vector3 pos)
        {
            return Singleton<BuildingManager>.instance.FindBuilding(pos, 10f,
                ItemClass.Service.None, ItemClass.SubService.None, Building.Flags.None, Building.Flags.None) == 0;
        }
    }
}
