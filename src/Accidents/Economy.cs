using System.Globalization;
using ColossalFramework;

namespace RoadMishaps
{
    public static class Economy
    {
        private const int CentsPerUnit = 100;

        public static bool Simulated
        {
            get { return Settings.GameMode.value == 1; }
        }

        public static bool CanPay(int amount)
        {
            return !Simulated || Singleton<EconomyManager>.instance.InternalCashAmount >= amount * CentsPerUnit;
        }

        public static void Reward(int amount)
        {
            if (!Simulated || amount <= 0)
            {
                return;
            }

            EconomyManager em = Singleton<EconomyManager>.instance;
            long before = em.InternalCashAmount;
            int cents = amount * CentsPerUnit;

            em.AddResource(EconomyManager.Resource.RewardAmount, cents,
                ItemClass.Service.None, ItemClass.SubService.None, ItemClass.Level.None);

            if (em.InternalCashAmount <= before)
            {
                em.AddResource(EconomyManager.Resource.RefundAmount, cents,
                    ItemClass.Service.None, ItemClass.SubService.None, ItemClass.Level.None);
            }

            LogCash("+", amount, before, em.InternalCashAmount);
        }

        public static void Penalty(int amount)
        {
            if (!Simulated || amount <= 0)
            {
                return;
            }

            EconomyManager em = Singleton<EconomyManager>.instance;
            long before = em.InternalCashAmount;

            em.FetchResource(EconomyManager.Resource.Construction, amount * CentsPerUnit,
                ItemClass.Service.None, ItemClass.SubService.None, ItemClass.Level.None);

            LogCash("-", amount, before, em.InternalCashAmount);
        }

        public static string Format(int amount)
        {
            return amount.ToString("N0", CultureInfo.InvariantCulture).Replace(",", ".");
        }

        private static void LogCash(string sign, int amount, long before, long after)
        {
            Settings.Log("Money: " + sign + amount + " (balance " + before / CentsPerUnit + " -> " + after / CentsPerUnit + ").");
        }
    }
}
