using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class Dispatcher
    {
        private const int ExtraVehicleCost = 10000;
        // sempre sobra uma viatura na delegacia pra acidente
        private const int PatrolReserve = 1;
        private const Building.Flags Unusable = Building.Flags.Deleted | Building.Flags.Abandoned |
                                                Building.Flags.BurnedDown | Building.Flags.Collapsed |
                                                Building.Flags.Demolishing;

        public static List<Responder> Request(Vector3 pos, IEnumerable<ServiceKind> wanted)
        {
            List<Responder> sent = new List<Responder>();
            HashSet<ServiceKind> failed = new HashSet<ServiceKind>();
            foreach (ServiceKind kind in wanted)
            {
                if (!failed.Contains(kind) && !TrySend(pos, kind, sent))
                {
                    failed.Add(kind);
                }
            }
            return sent;
        }

        public static Responder SendOne(Vector3 pos, ServiceKind kind)
        {
            return ToResponder(Send(pos, kind, false), kind);
        }

        public static Responder Retry(Vector3 pos, ServiceKind kind)
        {
            return ToResponder(Send(pos, kind, true), kind);
        }

        private static Responder ToResponder(ushort id, ServiceKind kind)
        {
            return id == 0 ? null : new Responder { Id = id, Kind = kind };
        }

        public static bool IsUsableBuilding(Building b)
        {
            return (b.m_flags & Building.Flags.Created) != 0 &&
                   (b.m_flags & Building.Flags.Completed) != 0 &&
                   (b.m_flags & Unusable) == 0 &&
                   b.Info != null;
        }

        public static bool IsWorking(Building b)
        {
            return IsUsableBuilding(b) && b.m_productionRate != 0;
        }

        public static int CountOwnVehicles(Building b)
        {
            Vehicle[] vs = Vehicles.Buffer;
            int own = 0;
            for (ushort v = b.m_ownVehicles; v != 0 && own < 1000; v = vs[v].m_nextOwnVehicle)
            {
                own++;
            }
            return own;
        }

        public static ushort TrafficPatrolStation()
        {
            BuildingManager bm = Singleton<BuildingManager>.instance;
            Building[] bs = bm.m_buildings.m_buffer;
            FastList<ushort> list = bm.GetServiceBuildings(ItemClass.Service.PoliceDepartment);
            ushort best = 0;
            int bestFree = PatrolReserve;
            for (int n = 0; n < list.m_size; n++)
            {
                ushort i = list.m_buffer[n];
                if (i == 0 || !TrafficStations.Contains(i) || !IsWorking(bs[i]))
                {
                    continue;
                }
                int free = StationCapacity.Of(bs[i].Info, ServiceKind.Police) - CountOwnVehicles(bs[i], ServiceKind.Police);
                if (free > bestFree && PickVehicleInfo(i, bs[i].Info, ServiceKind.Police) != null)
                {
                    best = i;
                    bestFree = free;
                }
            }
            return best;
        }

        public static ushort StartPatrol(ushort station, Vector3 target)
        {
            Building[] bs = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
            VehicleInfo info = PickVehicleInfo(station, bs[station].Info, ServiceKind.Police);
            ushort veh;
            SimulationManager sim = Singleton<SimulationManager>.instance;
            if (info == null || !Singleton<VehicleManager>.instance.CreateVehicle(out veh, ref sim.m_randomizer, info,
                    bs[station].m_position, TransferManager.TransferReason.Crime, true, false))
            {
                return 0;
            }

            Vehicle[] vs = Vehicles.Buffer;
            info.m_vehicleAI.SetSource(veh, ref vs[veh], station);
            Vehicles.RespondPos[veh] = target;
            Vehicles.Patrolling[veh] = true;
            Vehicles.Retarget(veh, station);
            return veh;
        }

        private static int CountOwnVehicles(Building b, ServiceKind kind)
        {
            Vehicle[] vs = Vehicles.Buffer;
            int own = 0;
            int guard = 0;
            for (ushort v = b.m_ownVehicles; v != 0 && guard++ < 1000; v = vs[v].m_nextOwnVehicle)
            {
                if (IsRightVehicle(vs[v].Info, kind))
                {
                    own++;
                }
            }
            return own;
        }

        private static bool TrySend(Vector3 pos, ServiceKind kind, List<Responder> sent)
        {
            ushort id = Send(pos, kind, false);
            if (id == 0)
            {
                return false;
            }
            sent.Add(new Responder { Id = id, Kind = kind });
            return true;
        }

        public static bool IsRightVehicle(VehicleInfo info, ServiceKind kind)
        {
            if (info == null)
            {
                return false;
            }
            switch (kind)
            {
                case ServiceKind.Ambulance: return info.m_vehicleAI is AmbulanceAI;
                // Level4 pra cima e presidio, nao pode ir pra acidente
                case ServiceKind.Police: return info.m_vehicleAI is PoliceCarAI && info.m_class.m_level < ItemClass.Level.Level4;
                default: return info.m_vehicleAI is FireTruckAI;
            }
        }

        private static TransferManager.TransferReason ReasonOf(ServiceKind kind)
        {
            switch (kind)
            {
                case ServiceKind.Ambulance: return TransferManager.TransferReason.Sick;
                case ServiceKind.Police: return TransferManager.TransferReason.Crime;
                default: return TransferManager.TransferReason.Fire;
            }
        }

        private static ItemClass.Service ServiceOf(ServiceKind kind)
        {
            switch (kind)
            {
                case ServiceKind.Ambulance: return ItemClass.Service.HealthCare;
                case ServiceKind.Police: return ItemClass.Service.PoliceDepartment;
                default: return ItemClass.Service.FireDepartment;
            }
        }

        private static ushort FindStation(Vector3 pos, ServiceKind kind, bool needFree)
        {
            return Search(pos, kind, needFree, kind == ServiceKind.Police && TrafficStations.HasUsable());
        }

        private static ushort Search(Vector3 pos, ServiceKind kind, bool needFree, bool trafficOnly)
        {
            BuildingManager bm = Singleton<BuildingManager>.instance;
            Building[] bs = bm.m_buildings.m_buffer;
            FastList<ushort> list = bm.GetServiceBuildings(ServiceOf(kind));
            ushort best = 0;
            float bestSqr = float.MaxValue;

            for (int n = 0; n < list.m_size; n++)
            {
                ushort i = list.m_buffer[n];
                if (i == 0 || !IsWorking(bs[i]) || (trafficOnly && !TrafficStations.Contains(i)))
                {
                    continue;
                }

                int capacity = StationCapacity.Of(bs[i].Info, kind);
                if (capacity <= 0 || (needFree && CountOwnVehicles(bs[i], kind) >= capacity))
                {
                    continue;
                }

                float sqr = (bs[i].m_position - pos).sqrMagnitude;
                if (sqr < bestSqr && PickVehicleInfo((ushort)i, bs[i].Info, kind) != null)
                {
                    bestSqr = sqr;
                    best = (ushort)i;
                }
            }
            return best;
        }

        // so pro log: por que ninguem foi
        private static string Diagnose(ServiceKind kind)
        {
            BuildingManager bm = Singleton<BuildingManager>.instance;
            Building[] bs = bm.m_buildings.m_buffer;
            FastList<ushort> list = bm.GetServiceBuildings(ServiceOf(kind));
            int usable = 0;
            int noCapacity = 0;
            int full = 0;
            int noVehicle = 0;
            string firstAi = "";

            for (int n = 0; n < list.m_size; n++)
            {
                ushort i = list.m_buffer[n];
                if (i == 0 || !IsWorking(bs[i]))
                {
                    continue;
                }
                usable++;
                int capacity = StationCapacity.Of(bs[i].Info, kind);
                if (capacity <= 0)
                {
                    noCapacity++;
                    if (firstAi.Length == 0 && bs[i].Info.m_buildingAI != null)
                    {
                        firstAi = bs[i].Info.m_buildingAI.GetType().Name;
                    }
                }
                else if (CountOwnVehicles(bs[i], kind) >= capacity)
                {
                    full++;
                }
                else if (PickVehicleInfo(i, bs[i].Info, kind) == null)
                {
                    noVehicle++;
                }
            }

            return "Buildings: " + usable + ", no " + kind + " capacity: " + noCapacity +
                   (firstAi.Length > 0 ? " (" + firstAi + ")" : "") + ", all busy: " + full + ", no matching vehicle: " + noVehicle + ".";
        }

        private static VehicleInfo PickVehicleInfo(ushort building, BuildingInfo station, ServiceKind kind)
        {
            VehicleManager vm = Singleton<VehicleManager>.instance;
            SimulationManager sim = Singleton<SimulationManager>.instance;
            ItemClass c = station.m_class;

            VehicleInfo selected = SelectedVehicles.Pick(building, c, ReasonOf(kind));
            if (IsRightVehicle(selected, kind))
            {
                return selected;
            }

            VehicleInfo info = vm.GetRandomVehicleInfo(ref sim.m_randomizer, c.m_service, c.m_subService, c.m_level,
                VehicleInfo.VehicleType.Car);
            if (!IsRightVehicle(info, kind))
            {
                info = vm.GetRandomVehicleInfo(ref sim.m_randomizer, c.m_service, c.m_subService, c.m_level);
            }
            return IsRightVehicle(info, kind) ? info : null;
        }

        private static ushort SendPatrol(Vector3 pos, ServiceKind kind, ushort station)
        {
            if (kind != ServiceKind.Police || !Settings.PatrolResponse.value)
            {
                return 0;
            }

            float sqr;
            ushort veh = Patrols.Nearest(pos, TrafficStations.HasUsable(), out sqr);
            Building[] bs = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
            if (veh == 0 || (station != 0 && (bs[station].m_position - pos).sqrMagnitude <= sqr))
            {
                return 0;
            }

            Vehicles.Patrolling[veh] = false;
            ushort source = Vehicles.Buffer[veh].m_sourceBuilding;
            Vehicles.RespondPos[veh] = pos;
            Vehicles.Responding[veh] = true;
            Vehicles.Retarget(veh, source);
            Vehicles.Siren(veh);
            Settings.Log("Dispatch: Police " + veh + " on patrol (building " + source + ") answered.");
            return veh;
        }

        private static ushort Send(Vector3 pos, ServiceKind kind, bool quiet)
        {
            string name = kind.ToString();

            ushort station = FindStation(pos, kind, true);
            ushort patrol = SendPatrol(pos, kind, station);
            if (patrol != 0)
            {
                return patrol;
            }

            bool extra = false;
            // todas ocupadas: paga e manda uma a mais
            if (station == 0 && Settings.PaidExtraVehicle.value && Economy.CanPay(ExtraVehicleCost))
            {
                station = FindStation(pos, kind, false);
                extra = station != 0;
            }
            if (station == 0)
            {
                if (!quiet)
                {
                    bool trafficOnly = kind == ServiceKind.Police && TrafficStations.HasUsable();
                    Settings.Log("Dispatch: no free " + name + (trafficOnly ? " at the traffic police stations" : "") + ". " + Diagnose(kind));
                }
                return 0;
            }

            Building[] bs = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
            VehicleInfo info = PickVehicleInfo(station, bs[station].Info, kind);
            if (info == null)
            {
                Settings.Log("Dispatch: building " + station + " has no " + name + " vehicle.");
                return 0;
            }

            ushort veh;
            SimulationManager sim = Singleton<SimulationManager>.instance;
            if (!Singleton<VehicleManager>.instance.CreateVehicle(out veh, ref sim.m_randomizer, info,
                    bs[station].m_position, ReasonOf(kind), true, false))
            {
                Settings.Log("Dispatch: could not create " + name + " (vehicle limit?).");
                return 0;
            }

            Vehicles.RespondPos[veh] = pos;
            Vehicles.Responding[veh] = true;

            Vehicle[] vs = Vehicles.Buffer;
            info.m_vehicleAI.SetSource(veh, ref vs[veh], station);
            Vehicles.Retarget(veh, station);

            if (extra)
            {
                Economy.Penalty(ExtraVehicleCost);
                if (Economy.Simulated)
                {
                    Notifier.Say(Lang.Get(Txt.ExtraVehicleSent, Economy.Format(ExtraVehicleCost)));
                }
            }

            Vehicles.Siren(veh);
            Settings.Log("Dispatch: " + name + " " + veh + (extra ? " (paid extra)" : "") + " left building " + station + ".");
            return veh;
        }
    }
}
