using System.Collections.Generic;

namespace RoadMishaps
{
    public static class AccidentWarning
    {
        private const int MarkId = int.MinValue + 1;
        private const double IconRefreshSeconds = 0.5;

        private static ushort vehicle;
        private static double left;
        private static double iconTimer;
        private static bool forced;
        private static bool rain;

        public static bool Pending
        {
            get { return vehicle != 0; }
        }

        public static void Reset()
        {
            vehicle = 0;
        }

        public static void Start(ushort id, bool isForced, bool isRain, double seconds)
        {
            vehicle = id;
            left = seconds;
            forced = isForced;
            rain = isRain;
            iconTimer = 0;
            Accidents.RefreshIcons();
            Settings.Log("Accident warning: vehicle " + id + " will crash in " + seconds + " s.");
        }

        public static void Step(double dt)
        {
            if (vehicle == 0)
            {
                return;
            }

            if (!Settings.ModEnabled.value)
            {
                vehicle = 0;
                Accidents.RefreshIcons();
                return;
            }

            left -= dt;
            iconTimer -= dt;
            if (iconTimer <= 0)
            {
                iconTimer = IconRefreshSeconds;
                Accidents.RefreshIcons();
            }
            if (left > 0)
            {
                return;
            }

            ushort id = vehicle;
            vehicle = 0;
            Accidents.RefreshIcons();
            if (!Vehicles.IsAlive(id) || !Vehicles.IsSpawned(Vehicles.Buffer, id) ||
                Vehicles.IsBusy(id) || Vehicles.Held[id])
            {
                Settings.Log("Accident warning: vehicle " + id + " is no longer available, accident cancelled.");
                return;
            }

            if (rain)
            {
                Accidents.CreateCollision(id);
            }
            else
            {
                Accidents.Create(id, forced);
            }
        }

        public static void AddMark(List<AccidentMark> marks)
        {
            if (vehicle == 0)
            {
                return;
            }

            marks.Add(new AccidentMark
            {
                Id = MarkId,
                Pos = Vehicles.Buffer[vehicle].GetLastFramePosition(),
                IsWarning = true,
                Follow = vehicle
            });
        }
    }
}
