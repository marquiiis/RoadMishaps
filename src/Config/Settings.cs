using ColossalFramework;

namespace RoadMishaps
{
    public static class Settings
    {
        public const string FileName = "RoadMishapsSettings";

        public const int MinIntervalSeconds = 10;
        public const int MaxIntervalSeconds = 3600;

        public static readonly SavedInt Language = new SavedInt("language", FileName, 0, true);

        public static readonly SavedBool ModEnabled = new SavedBool("modEnabled", FileName, true, true);

        public static readonly SavedInt IntervalSeconds = new SavedInt("intervalSecondsV3", FileName, 240, true);
        public static readonly SavedInt MaxAccidents = new SavedInt("maxAccidents", FileName, 2, true);
        public static readonly SavedInt BreakdownChance = new SavedInt("breakdownChance", FileName, 30, true);
        public static readonly SavedInt CrashChance = new SavedInt("crashChance", FileName, 40, true);
        public static readonly SavedInt SeriousChance = new SavedInt("seriousChance", FileName, 30, true);
        public static readonly SavedInt WarnSeconds = new SavedInt("warnSeconds", FileName, 0, true);
        public static readonly SavedInt PoliceCars = new SavedInt("policeCars", FileName, 2, true);
        public static readonly SavedInt Ambulances = new SavedInt("ambulances", FileName, 1, true);
        public static readonly SavedInt FireTrucks = new SavedInt("fireTrucks", FileName, 1, true);

        public static readonly SavedBool GhostMode = new SavedBool("ghostMode", FileName, false, true);
        public static readonly SavedInt FlipChance = new SavedInt("flipChance", FileName, 25, true);
        public static readonly SavedInt RescueDeadlineSeconds = new SavedInt("rescueDeadlineSeconds", FileName, 180, true);
        public static readonly SavedInt ClearSeconds = new SavedInt("clearSeconds", FileName, 45, true);
        public static readonly SavedInt StopDistance = new SavedInt("stopDistance", FileName, 30, true);
        public static readonly SavedBool PaidExtraVehicle = new SavedBool("paidExtraVehicle", FileName, false, true);
        public static readonly SavedBool PatrolResponse = new SavedBool("patrolResponse", FileName, false, true);
        public static readonly SavedInt GameMode = new SavedInt("gameMode", FileName, 0, true);
        public static readonly SavedInt RewardAmount = new SavedInt("rewardAmount", FileName, 25000, true);
        public static readonly SavedInt PenaltyAmount = new SavedInt("penaltyAmount", FileName, 75000, true);

        public static readonly SavedBool ChirperAlerts = new SavedBool("chirperAlerts", FileName, true, true);
        public static readonly SavedBool VisualEffects = new SavedBool("visualEffects", FileName, true, true);
        public static readonly SavedBool ShowButton = new SavedBool("showButton", FileName, true, true);
        public static readonly SavedInt ButtonX = new SavedInt("buttonX", FileName, 10, true);
        public static readonly SavedInt ButtonY = new SavedInt("buttonY", FileName, 110, true);

        public static readonly SavedBool GiveWay = new SavedBool("giveWayBeta", FileName, false, true);
        public static readonly SavedBool PullOverOneByOne = new SavedBool("pullOverOneByOne", FileName, false, true);
        public static readonly SavedBool AccidentPriority = new SavedBool("accidentPriority", FileName, false, true);
        public static readonly SavedBool PoliceStops = new SavedBool("policeStopsBeta", FileName, false, true);
        public static readonly SavedInt PoliceStopChance = new SavedInt("policeStopChance", FileName, 50, true);
        public static readonly SavedInt PoliceStopFollowSeconds = new SavedInt("policeStopFollowSeconds", FileName, 5, true);
        public static readonly SavedInt PoliceStopWaitSeconds = new SavedInt("policeStopWaitSeconds", FileName, 3, true);
        public static readonly SavedInt PoliceChaseChance = new SavedInt("policeChaseChance", FileName, 10, true);
        public static readonly SavedBool DebugLog = new SavedBool("debugLog", FileName, true, true);

        public static void EnsureFile()
        {
            if (GameSettings.FindSettingsFileByName(FileName) == null)
            {
                GameSettings.AddSettingsFile(new SettingsFile { fileName = FileName });
            }
        }

        public static void Log(string msg)
        {
            if (DebugLog.value)
            {
                UnityEngine.Debug.Log("[RoadMishaps] " + msg);
            }
        }
    }
}
