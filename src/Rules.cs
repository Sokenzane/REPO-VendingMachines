using System;

namespace VendingMachines
{
    internal enum Product { Can, Bar, Smoke, Foam, Flare, Mystery, Change, Duck, Kibble }
    internal enum Phase { Ready, Eating, Turning, Jammed, Falling, Returning, Refused, Short, Fault, Choking, Broken }

    // No Unity dependencies. Money uses the same whole dollars as RoundDirector.
    internal static class Rules
    {
        /// <summary>Products with a use of their own. Tickets are money and the duck only squeaks.</summary>
        internal static bool Usable(Product p) => p <= Product.Mystery || p == Product.Kibble;

        internal static int Price(int thousands, int cleared, int growth, int cap)
        {
            long percent = Math.Min(100L * cap, 100L + (long)Math.Max(0, cleared) * growth);
            return (int)((thousands * percent + 5) / 10 * 100);
        }

        internal static long Needed(int total, int points, int completed, int activeGoal, int haul)
        {
            if (points <= 0) return long.MaxValue;
            int left = points - completed;
            if (left <= 0) return 0;
            int share = total / points;
            // Do not bank surplus until the game actually returns it to play.
            return (long)share * (left - 1) + Math.Max(0, (activeGoal > 0 ? activeGoal : share) - haul);
        }

        internal static bool Deposit(int balance, int dollars, long loose, long needed, out int result)
        {
            result = balance;
            // A ticket's exact integer amount must round-trip through ValuableObject's float.
            if (dollars <= 0 || dollars > (1 << 24) - balance || loose - dollars < needed) return false;
            result += dollars;
            return true;
        }

        // Commit the debit only after *both* outputs exist. A failed delivery leaves the
        // full balance on the cabinet, including when returning credit without a purchase.
        internal static bool Pay(ref int credit, int price, Func<int, bool> deliver)
        {
            if (credit <= 0 || price < 0 || credit < price || !deliver(credit - price)) return false;
            credit = 0;
            return true;
        }

        /// <summary>Chance in percent that the machine breaks down while printing this much change.</summary>
        /// <param name="scale">The host's setting: 100 is the table below, 0 turns breakdowns off.</param>
        internal static int Risk(int change, bool bought, int scale)
        {
            if (change <= 5000) return 0;
            int risk = change <= 15000 ? 20 : change <= 30000 ? 40 : 60;
            if (!bought) risk += 20;
            return Math.Min(100, risk * scale / 100);
        }

        /// <summary>What a breakdown takes from the change. The torn ticket is worth the rest.</summary>
        internal static int Lost(int change, int percent) => (int)((long)change * percent / 100);

        internal static bool Free(int thump, int roll) => thump >= 4 || roll < 35;
        internal static Product Prize(int item, int cash, int duck, int roll, int choice)
        {
            if (item + cash + duck == 0) return Product.Duck;
            if (roll < item) return (Product)choice;
            return roll < item + cash ? Product.Change : Product.Duck;
        }
    }
}
