using System;
using UnityEngine;

namespace RoadMishaps
{
    public static class AccidentEvents
    {
        public static event Action<ushort, ushort, Vector3, int> AccidentCleared;

        public static void RaiseCleared(Accident acc)
        {
            Action<ushort, ushort, Vector3, int> handler = AccidentCleared;
            if (handler != null)
            {
                handler(acc.A, acc.B, acc.Pos, (int)acc.Level);
            }
        }
    }
}
