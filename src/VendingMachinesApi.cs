using System.Linq;

namespace VendingMachines
{
    /// <summary>Read-only, level-local counters. Query on the host.</summary>
    public static class VendingMachinesApi
    {
        public const int Version = 1;
        public static bool IsEnabled() => ModConfig.Enabled.Value && Prefabs.Ready;
        public static int MachineCount() => Manager.Instance && Manager.InLevel && Manager.Instance.State.Level != 0 ? Manager.Instance.State.Machines.Count : -1;
        public static int StockCount() => MachineCount() <= 0 ? 0 : Manager.Instance.State.Machines.Where(m => m.Phase != Phase.Broken).Sum(m => m.Stock.Count(k => k >= 0));
        public static int PurchaseCount() => Manager.Instance ? Manager.Instance.State.Purchases : 0;
        public static bool WasSpent(int instanceId) => Manager.Instance && Manager.Instance.Spent.Contains(instanceId);
    }
}
