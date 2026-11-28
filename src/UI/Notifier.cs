using ColossalFramework;
using ICities;
using UnityEngine;

namespace RoadMishaps
{
    public static class Notifier
    {
        public static IThreading Threading;

        public static void Say(string message, bool always = false)
        {
            if (always || Settings.ChirperAlerts.value)
            {
                OnMainThread(() => Queue(message));
            }
        }

        public static void FocusCamera(Vector3 pos, ushort vehicleId)
        {
            OnMainThread(() =>
            {
                InstanceID id = default(InstanceID);
                id.Vehicle = vehicleId;
                ToolsModifierControl.cameraController.SetTarget(id, pos, true);
            });
        }

        private static void OnMainThread(System.Action action)
        {
            if (Threading != null)
            {
                Threading.QueueMainThread(action);
            }
        }

        private static void Queue(string text)
        {
            ChirpPanel panel = ChirpPanel.instance;
            if (panel != null)
            {
                panel.AddMessage(new DispatchMessage(Lang.Get(Txt.DispatchName), text));
            }
        }
    }
}
