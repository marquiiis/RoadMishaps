using System;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework.UI;
using HarmonyLib;
using UnityEngine;

namespace RoadMishaps
{
    public static class Patcher
    {
        private const string HarmonyId = "com.roadmishaps.mod";
        private const float HoldBrake = 0.35f;
        private const float PassingSpeed = 2.5f;
        private const float FleeSpeedFactor = 1.6f;
        private const string ChirpTemplate = "ChirpTemplate";

        private static readonly Type[] FrameStepArgs =
        {
            typeof(ushort), typeof(Vehicle).MakeByRefType(), typeof(Vehicle.Frame).MakeByRefType(),
            typeof(ushort), typeof(Vehicle).MakeByRefType(), typeof(int)
        };

        private static readonly Type[] CarPathArgs =
        {
            typeof(ushort), typeof(Vehicle).MakeByRefType(), typeof(Vector3), typeof(Vector3),
            typeof(bool), typeof(bool), typeof(bool)
        };

        private static readonly Type[] HeliPathArgs =
        {
            typeof(ushort), typeof(Vehicle).MakeByRefType(), typeof(Vector3), typeof(Vector3)
        };

        private static readonly Type[] SegmentPositionArgs =
        {
            typeof(ushort), typeof(Vehicle).MakeByRefType(), typeof(PathUnit.Position), typeof(PathUnit.Position), typeof(uint),
            typeof(byte), typeof(PathUnit.Position), typeof(uint), typeof(byte), typeof(int), typeof(Vector3).MakeByRefType(),
            typeof(Vector3).MakeByRefType(), typeof(float).MakeByRefType()
        };

        private static readonly Type[] TargetSpeedArgs = { typeof(ushort), typeof(Vehicle).MakeByRefType(), typeof(float), typeof(float) };

        private static readonly Type[] OuterStepArgs = { typeof(ushort), typeof(Vehicle).MakeByRefType(), typeof(Vector3) };

        private static readonly Type[] SetTargetArgs = { typeof(ushort), typeof(Vehicle).MakeByRefType(), typeof(ushort) };
        private static readonly Type[] ArriveArgs = { typeof(ushort), typeof(Vehicle).MakeByRefType() };
        private static readonly Type[] StatusArgs = { typeof(ushort), typeof(Vehicle).MakeByRefType(), typeof(InstanceID).MakeByRefType() };

        private static readonly Type[] TransferArgs =
        {
            typeof(ushort), typeof(Vehicle).MakeByRefType(), typeof(TransferManager.TransferReason),
            typeof(TransferManager.TransferOffer)
        };

        private static readonly Type[] BuildingTargetArgs =
        {
            typeof(ushort), typeof(Vehicle).MakeByRefType(), typeof(Vector3), typeof(ushort),
            typeof(Vehicle).MakeByRefType(), typeof(int).MakeByRefType(), typeof(float)
        };

        private static readonly Type[] CitizenTargetArgs =
        {
            typeof(ushort), typeof(CitizenInstance).MakeByRefType(), typeof(float)
        };

        private static readonly Type[] CitizenArriveArgs = { typeof(ushort), typeof(CitizenInstance).MakeByRefType() };

        private static readonly Type[] RenderArgs =
        {
            typeof(RenderManager.CameraInfo), typeof(VehicleInfo), typeof(Vector3), typeof(Quaternion), typeof(Vector3),
            typeof(Vector4), typeof(Vector4), typeof(Vector3), typeof(float), typeof(Color), typeof(Vehicle.Flags),
            typeof(Vehicle.Flags2), typeof(int), typeof(InstanceID), typeof(bool), typeof(bool)
        };

        private static readonly Type[] CrewAIs =
        {
            typeof(HumanAI), typeof(PoliceOfficerAI), typeof(ParamedicAI), typeof(FiremanAI)
        };

        private static readonly Type[] GroundResponders =
        {
            typeof(AmbulanceAI), typeof(FireTruckAI), typeof(PoliceCarAI), typeof(CarAI)
        };

        private static Harmony harmony;
        private static HashSet<MethodBase> patched;

        public static void Apply()
        {
            harmony = new Harmony(HarmonyId);
            patched = new HashSet<MethodBase>();

            foreach (Type t in AiFamily(typeof(CarAI)))
            {
                Patch(AccessTools.DeclaredMethod(t, "SimulationStep", FrameStepArgs), null, "PinPostfix");
            }

            foreach (Type t in GroundResponders)
            {
                Patch(AccessTools.DeclaredMethod(t, "SimulationStep", OuterStepArgs), null, "EmergencyPostfix");
                Patch(AccessTools.DeclaredMethod(t, "StartPathFind", CarPathArgs), "CarPathPrefix", null);
                PatchResponder(t);
            }

            foreach (Type t in AiFamily(typeof(HelicopterAI)))
            {
                Patch(AccessTools.DeclaredMethod(t, "StartPathFind", HeliPathArgs), "PathPrefix", null);
                PatchResponder(t);
            }

            Patch(AccessTools.DeclaredMethod(typeof(CarAI), "CheckOtherVehicles"), "GhostPrefix", null);
            Patch(AccessTools.DeclaredMethod(typeof(CarAI), "CheckOtherVehicle"), "GiveWayPrefix", null);
            Patch(AccessTools.DeclaredMethod(typeof(CarAI), "CalculateSegmentPosition", SegmentPositionArgs), "LightPassPrefix",
                "LightPassPostfix");
            Patch(AccessTools.DeclaredMethod(typeof(PassengerCarAI), "CalculateTargetSpeed", TargetSpeedArgs), null, "FleeSpeedPostfix");
            MethodInfo render = AccessTools.DeclaredMethod(typeof(Vehicle), "RenderInstance", RenderArgs);
            Patch(render, "RenderPrefix", null);
            PatchLast(render, "PinnedRenderPrefix");
            Patch(AccessTools.DeclaredMethod(typeof(Vehicle), "PlayAudio"), "AudioPrefix", null);
            Patch(AccessTools.DeclaredMethod(typeof(TransferManager), "AddIncomingOffer"), "CrimeOfferPrefix", null);
            Patch(AccessTools.DeclaredMethod(typeof(TransferManager), "AddOutgoingOffer"), "CrimeOfferPrefix", null);
            Patch(AccessTools.DeclaredMethod(typeof(BuildingManager), "ReleaseBuilding"), "ReleaseBuildingPrefix", null);
            Patch(AccessTools.DeclaredMethod(typeof(ChirpPanel), "OnClick"), "ChirpRemovePrefix", null);
            Patch(AccessTools.DeclaredMethod(typeof(VehicleManager), "ReleaseVehicle", new[] { typeof(ushort) }), "ReleasePrefix", null);
            Patch(AccessTools.DeclaredMethod(typeof(VehicleManager.Data), "Serialize"), "SavePrefix", "SavePostfix");
            foreach (Type t in CrewAIs)
            {
                Patch(AccessTools.DeclaredMethod(t, "GetBuildingTargetPosition", CitizenTargetArgs), "CrewTargetPrefix", null);
                Patch(AccessTools.DeclaredMethod(t, "ArriveAtTarget", CitizenArriveArgs), "CrewArrivePrefix", null);
            }

            Settings.Log("Version " + Mod.Version + ": " + patched.Count + " patches applied.");
        }

        public static void Remove()
        {
            new Harmony(HarmonyId).UnpatchAll(HarmonyId);
        }

        private static void PatchResponder(Type t)
        {
            Patch(AccessTools.DeclaredMethod(t, "GetLocalizedStatus", StatusArgs), null, "StatusPostfix");
            Patch(AccessTools.DeclaredMethod(t, "ShouldReturnToSource", ArriveArgs), "KeepRespondingPrefix", null);
            Patch(AccessTools.DeclaredMethod(t, "SetTarget", SetTargetArgs), "BlockRecallPrefix", null);
            Patch(AccessTools.DeclaredMethod(t, "ArriveAtDestination", ArriveArgs), "BlockArrivalPrefix", null);
            Patch(AccessTools.DeclaredMethod(t, "ArriveAtTarget", ArriveArgs), "BlockArrivalPrefix", null);
            Patch(AccessTools.DeclaredMethod(t, "StartTransfer", TransferArgs), "BlockTransferPrefix", null);
            Patch(AccessTools.DeclaredMethod(t, "UpdateBuildingTargetPositions", BuildingTargetArgs), "BuildingTargetPrefix", null);
        }

        private static IEnumerable<Type> AiFamily(Type root)
        {
            foreach (Type t in root.Assembly.GetTypes())
            {
                if (t == root || t.IsSubclassOf(root))
                {
                    yield return t;
                }
            }
        }

        private static void Patch(MethodInfo original, string prefix, string postfix)
        {
            if (original == null || original.IsAbstract || !patched.Add(original))
            {
                return;
            }

            harmony.Patch(original, Hook(prefix), Hook(postfix));
            Settings.Log("Patch: " + original.DeclaringType.Name + "." + original.Name);
        }

        private static void PatchLast(MethodInfo original, string prefix)
        {
            if (original == null)
            {
                return;
            }

            // Last de proposito: tem que rodar depois do offset do Right of Way
            harmony.Patch(original, new HarmonyMethod(typeof(Patcher).GetMethod(prefix)) { priority = Priority.Last });
            Settings.Log("Patch (last): " + original.DeclaringType.Name + "." + original.Name);
        }

        private static HarmonyMethod Hook(string name)
        {
            if (name == null)
            {
                return null;
            }
            return new HarmonyMethod(typeof(Patcher).GetMethod(name)) { priority = Priority.First };
        }

        public static void EmergencyPostfix(ushort vehicleID, ref Vehicle data)
        {
            if (Vehicles.Emergency[vehicleID] != 0)
            {
                Vehicles.ApplyEmergency(vehicleID, ref data);
            }
        }

        public static void PinPostfix(ushort vehicleID, ref Vehicle vehicleData, ref Vehicle.Frame frameData)
        {
            if (Vehicles.Emergency[vehicleID] != 0)
            {
                Vehicles.ApplyEmergency(vehicleID, ref vehicleData);
            }

            if (Vehicles.Pinned[vehicleID])
            {
                frameData.m_position = Vehicles.PinPos[vehicleID];
                frameData.m_rotation = Vehicles.PinRot[vehicleID];
                // velocity = pos nova - pos antiga, senao o render interpola errado e o carro fica tremendo
                frameData.m_velocity = Vehicles.PinPos[vehicleID] - vehicleData.GetLastFrameData().m_position;
                frameData.m_travelDistance = Vehicles.PinTravel[vehicleID];
                frameData.m_steerAngle = Vehicles.PinSteer[vehicleID];
                frameData.m_swayVelocity = Vector3.zero;
                frameData.m_swayPosition = Vector3.zero;
                vehicleData.m_blockCounter = 0;
                return;
            }

            if (Vehicles.Held[vehicleID])
            {
                HoldBack(vehicleID, ref vehicleData, ref frameData);
            }
            else if (Vehicles.Slowed[vehicleID])
            {
                SlowDown(ref vehicleData, ref frameData);
            }
            Vector3 junction;
            if (JunctionPriority.IsHeld(vehicleID, out junction))
            {
                StopBefore(ref vehicleData, ref frameData, junction, JunctionPriority.StopGap);
            }
            if (PullOver.IsWaiting(vehicleID))
            {
                PullOver.Brake(ref vehicleData, ref frameData);
            }
            if (Swerves.Open && !Vehicles.Responding[vehicleID])
            {
                Swerves.Check(vehicleID, ref vehicleData, ref frameData);
            }
        }

        private static void HoldBack(ushort vehicleID, ref Vehicle vehicleData, ref Vehicle.Frame frameData)
        {
            StopBefore(ref vehicleData, ref frameData, Vehicles.HoldPos[vehicleID], Vehicles.HoldGap[vehicleID]);
        }

        private static void StopBefore(ref Vehicle vehicleData, ref Vehicle.Frame frameData, Vector3 target, float gap)
        {
            Vehicle.Frame last = vehicleData.GetLastFrameData();
            Vector3 toTarget = target - last.m_position;
            toTarget.y = 0f;

            float room = Mathf.Max(toTarget.magnitude - gap, 0f);
            float allowed = Mathf.Sqrt(2f * HoldBrake * room);
            float speed = frameData.m_velocity.magnitude;
            if (speed <= allowed)
            {
                return;
            }

            float scale = allowed / speed;
            frameData.m_velocity *= scale;
            frameData.m_position = last.m_position + (frameData.m_position - last.m_position) * scale;
            frameData.m_travelDistance = last.m_travelDistance + (frameData.m_travelDistance - last.m_travelDistance) * scale;
        }

        private static void SlowDown(ref Vehicle vehicleData, ref Vehicle.Frame frameData)
        {
            Vehicle.Frame last = vehicleData.GetLastFrameData();
            float allowed = Mathf.Max(PassingSpeed, last.m_velocity.magnitude - HoldBrake);
            float speed = frameData.m_velocity.magnitude;
            if (speed <= allowed)
            {
                return;
            }

            float scale = allowed / speed;
            frameData.m_velocity *= scale;
            frameData.m_position = last.m_position + (frameData.m_position - last.m_position) * scale;
            frameData.m_travelDistance = last.m_travelDistance + (frameData.m_travelDistance - last.m_travelDistance) * scale;
        }

        public static void StatusPostfix(ushort vehicleID, ref string __result)
        {
            string stop = TrafficStops.StatusOf(vehicleID);
            if (stop != null)
            {
                __result = stop;
            }
            else if (Vehicles.Responding[vehicleID])
            {
                __result = Lang.Get(Txt.StatusResponding);
            }
        }

        public static void PathPrefix(ushort vehicleID, ref Vector3 endPos)
        {
            if (Vehicles.Responding[vehicleID])
            {
                endPos = Vehicles.RespondPos[vehicleID];
            }
        }

        public static void CarPathPrefix(ushort vehicleID, ref Vector3 endPos, ref bool undergroundTarget)
        {
            if (Vehicles.HasGoal(vehicleID))
            {
                endPos = Vehicles.RespondPos[vehicleID];
                undergroundTarget |= Routing.IsUnderground(endPos);
            }
        }

        public static bool KeepRespondingPrefix(ushort vehicleID, ref bool __result)
        {
            return Skip(Vehicles.IsGuided(vehicleID), ref __result);
        }

        public static bool BlockRecallPrefix(ushort vehicleID)
        {
            return Vehicles.Retargeting || !Vehicles.IsGuided(vehicleID);
        }

        public static bool BlockTransferPrefix(ushort vehicleID)
        {
            return !Vehicles.IsGuided(vehicleID);
        }

        public static bool BlockArrivalPrefix(ushort vehicleID, ref bool __result)
        {
            return Skip(Vehicles.IsGuided(vehicleID), ref __result);
        }

        public static bool BuildingTargetPrefix(ushort vehicleID, ref Vehicle vehicleData, ref int index)
        {
            if (!Vehicles.HasGoal(vehicleID) || (vehicleData.m_flags & Vehicle.Flags.GoingBack) != 0)
            {
                return true;
            }

            if (vehicleData.Info != null && vehicleData.Info.m_vehicleAI is HelicopterAI)
            {
                Vector3 landing = Vehicles.RespondPos[vehicleID];
                vehicleData.SetTargetPos(index++, new Vector4(landing.x, landing.y, landing.z, 0f));
            }
            return false;
        }

        // com Emergency2 o jogo deixa furar o sinal, entao liga so aqui e desliga no Postfix
        public static void LightPassPrefix(ushort vehicleID, ref Vehicle vehicleData, out bool __state)
        {
            __state = (vehicleData.m_flags & Vehicle.Flags.Emergency2) == 0 && LightPass.Allowed(vehicleID);
            if (__state)
            {
                vehicleData.m_flags |= Vehicle.Flags.Emergency2;
            }
        }

        public static void LightPassPostfix(ref Vehicle vehicleData, bool __state)
        {
            if (__state)
            {
                vehicleData.m_flags &= ~Vehicle.Flags.Emergency2;
            }
        }

        public static void FleeSpeedPostfix(ushort vehicleID, ref float __result)
        {
            if (TrafficStops.IsFleeing(vehicleID))
            {
                __result *= FleeSpeedFactor;
            }
        }

        public static bool GhostPrefix(ushort vehicleID)
        {
            return !(Vehicles.Responding[vehicleID] && (Settings.GhostMode.value || Vehicles.PassJunction[vehicleID]));
        }

        public static bool GiveWayPrefix(ushort vehicleID, ref Vehicle vehicleData, ushort otherID, ref Vehicle otherData,
            ref ushort __result)
        {
            if ((vehicleData.m_flags & Vehicle.Flags.Emergency2) == 0)
            {
                return true;
            }
            bool sceneOrQueue = (Vehicles.Held[otherID] && !PullOver.IsTracked(otherID) && !PullOver.TakesTurns) ||
                                (Vehicles.Pinned[otherID] && !Vehicles.Responding[vehicleID]);
            if (!sceneOrQueue && (((otherData.m_flags & Vehicle.Flags.Emergency2) != 0 && !PullOver.YieldsToAccident(vehicleID, otherID)) ||
                                  !PullOver.LetsThrough(vehicleID, otherID)))
            {
                return true;
            }
            // pula esse carro, senao a viatura freia atras dele
            __result = otherData.m_nextGridVehicle;
            return false;
        }

        public static void RenderPrefix(RenderManager.CameraInfo cameraInfo, ref Vector3 position, ref Quaternion rotation,
            ref Vector4 lightState, InstanceID id)
        {
            ushort vehicle = id.Vehicle;
            if (vehicle == 0)
            {
                return;
            }

            if (Vehicles.Pinned[vehicle])
            {
                position = Vehicles.PinPos[vehicle];
                rotation = Vehicles.PinRot[vehicle];
            }

            Smoke.Render(cameraInfo, vehicle, position);
            Hazard.Apply(vehicle, ref lightState);

            float lateral;
            float forward;
            float yaw;
            ushort leader = Vehicles.Buffer[vehicle].GetFirstVehicle(vehicle);
            if (!PullOver.TryGetPose(leader, out lateral, out forward, out yaw))
            {
                return;
            }

            // so o desenho sai pro lado, na simulacao o carro continua na faixa
            position += rotation * new Vector3(lateral, 0f, forward);
            if (leader == vehicle)
            {
                rotation *= Quaternion.Euler(0f, yaw, 0f);
            }
        }

        public static void PinnedRenderPrefix(ref Vector3 position, ref Quaternion rotation, InstanceID id)
        {
            ushort vehicle = id.Vehicle;
            if (vehicle != 0 && Vehicles.Pinned[vehicle])
            {
                position = Vehicles.PinPos[vehicle];
                rotation = Vehicles.PinRot[vehicle];
            }
        }

        // delegacia de transito nao pega chamado de crime
        public static bool CrimeOfferPrefix(TransferManager.TransferReason material, TransferManager.TransferOffer offer)
        {
            return TrafficStations.Count == 0 || material != TransferManager.TransferReason.Crime ||
                   !Settings.ModEnabled.value || !TrafficStations.Contains(OfferStation(offer));
        }

        private static ushort OfferStation(TransferManager.TransferOffer offer)
        {
            return offer.Vehicle != 0 ? Vehicles.Buffer[offer.Vehicle].m_sourceBuilding : offer.Building;
        }

        public static void ReleaseBuildingPrefix(ushort building)
        {
            TrafficStations.Forget(building);
        }

        public static bool ChirpRemovePrefix(ChirpPanel __instance, UIMouseEventParameter p)
        {
            UIComponent entry = p != null && p.source is UIButton && p.source.name == "Remove" ? p.source.parent : null;
            if (entry == null || !(entry.objectUserData is DispatchMessage))
            {
                return true;
            }

            UIComponent container = entry.parent;
            UITemplateManager.RemoveInstance(ChirpTemplate, entry);
            if (container != null && container.childCount == 0)
            {
                __instance.Hide();
            }
            return false;
        }

        // no local do acidente fica so o giroflex, sem sirene
        public static bool AudioPrefix(ushort vehicleID)
        {
            return !Vehicles.Hazard[vehicleID] && !Vehicles.IsAtScene(vehicleID);
        }

        public static void SavePrefix()
        {
            SaveGuard.BeforeSave();
        }

        public static void SavePostfix()
        {
            SaveGuard.AfterSave();
        }

        public static void ReleasePrefix(ushort vehicle)
        {
            PullOver.Forget(vehicle);
            Vehicles.Forget(vehicle);
        }

        public static bool CrewTargetPrefix(ushort instanceID, ref CitizenInstance citizenData)
        {
            return !Crew.Guide(instanceID, ref citizenData);
        }

        public static bool CrewArrivePrefix(ushort instanceID, ref bool __result)
        {
            return Skip(Crew.IsCrew(instanceID), ref __result);
        }

        private static bool Skip(bool condition, ref bool result)
        {
            if (condition)
            {
                result = false;
            }
            return !condition;
        }
    }
}
