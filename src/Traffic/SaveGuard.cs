using System.Collections.Generic;

namespace RoadMishaps
{
    public static class SaveGuard
    {
        private const Vehicle.Flags ModFlags = Vehicle.Flags.Stopped | Vehicle.Flags.Emergency1 | Vehicle.Flags.Emergency2;

        private static readonly List<ushort> Ids = new List<ushort>();
        private static readonly List<Vehicle.Flags> Flags = new List<Vehicle.Flags>();

        // tira as flags do mod so na hora de salvar, o AfterSave devolve
        public static void BeforeSave()
        {
            Ids.Clear();
            Flags.Clear();
            Vehicle[] buf = Vehicles.Buffer;
            for (int i = 1; i < Vehicles.MaxIds && i < buf.Length; i++)
            {
                if ((Vehicles.Pinned[i] || Vehicles.Responding[i]) && (buf[i].m_flags & ModFlags) != 0)
                {
                    Ids.Add((ushort)i);
                    Flags.Add(buf[i].m_flags & ModFlags);
                    buf[i].m_flags &= ~ModFlags;
                }
            }
        }

        public static void AfterSave()
        {
            Vehicle[] buf = Vehicles.Buffer;
            for (int i = 0; i < Ids.Count; i++)
            {
                buf[Ids[i]].m_flags |= Flags[i];
            }
            if (Ids.Count > 0)
            {
                Settings.Log("Save: " + Ids.Count + " vehicle(s) held by accidents were saved as free vehicles.");
            }
            Ids.Clear();
            Flags.Clear();
        }
    }
}
