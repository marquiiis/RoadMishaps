using System.Collections.Generic;
using ColossalFramework;
using UnityEngine;

namespace RoadMishaps
{
    public static class Smoke
    {
        private const float Radius = 0.8f;
        private const float Height = 0.6f;
        private const float Magnitude = 0.6f;

        private static readonly string[] Preferred = { "Factory Smoke Small", "Factory Smoke" };

        private static EffectInfo effect;
        private static bool searched;

        public static void Reset()
        {
            effect = null;
            searched = false;
        }

        public static void Render(RenderManager.CameraInfo cameraInfo, ushort id, Vector3 position)
        {
            if (!Vehicles.Smoking[id] || !Settings.VisualEffects.value)
            {
                return;
            }

            EffectInfo smoke = Find();
            if (smoke == null)
            {
                return;
            }

            InstanceID instance = default(InstanceID);
            instance.Vehicle = id;
            EffectInfo.SpawnArea area = new EffectInfo.SpawnArea(position + Vector3.up * Height, Vector3.up, Radius);
            smoke.RenderEffect(instance, area, Vector3.zero, 0f, Magnitude, -1f,
                Singleton<SimulationManager>.instance.m_simulationTimeDelta, cameraInfo);
        }

        private static EffectInfo Find()
        {
            if (searched)
            {
                return effect;
            }
            searched = true;

            List<string> names = new List<string>();
            int rank = Preferred.Length;
            for (uint i = 0; i < PrefabCollection<PropInfo>.LoadedCount(); i++)
            {
                PropInfo prop = PrefabCollection<PropInfo>.GetLoaded(i);
                if (prop == null || prop.m_effects == null)
                {
                    continue;
                }
                foreach (PropInfo.Effect entry in prop.m_effects)
                {
                    EffectInfo info = entry.m_effect;
                    if (info == null || !info.name.ToLower().Contains("smoke") || names.Contains(info.name))
                    {
                        continue;
                    }
                    names.Add(info.name);
                    int index = System.Array.IndexOf(Preferred, info.name);
                    if (index >= 0 && index < rank)
                    {
                        rank = index;
                        effect = info;
                    }
                    else if (effect == null)
                    {
                        effect = info;
                    }
                }
            }

            Settings.Log("Smoke effects found: " + string.Join(", ", names.ToArray()) + ". Using: " +
                         (effect == null ? "none" : effect.name) + ".");
            return effect;
        }
    }
}
