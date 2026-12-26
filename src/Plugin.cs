using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace VendingMachines
{
    [BepInPlugin(Guid, "Vending Machines", Version)]
    [BepInDependency("REPOLib", BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency(PetLink.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("Sokenzane.SafeCracking", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "Sokenzane.VendingMachines", Version = "1.2.0";
        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            Lang.Bind(Config, "1. General");
            ModConfig.Bind(Config);
            Lang.LocalizeConfig(Config);
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
            var go = new GameObject("VendingMachines.Runtime") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Manager>();
            go.AddComponent<DevMenu>();
        }
    }

    internal static class ModConfig
    {
        internal static ConfigEntry<bool> Enabled, ProtectQuota, DevMenuEnabled;
        internal static ConfigEntry<string> DevMenuKey;
        internal static ConfigEntry<int> Minimum, Maximum, SlotsMin, SlotsMax, Growth, Cap, Jam, Noise, Risk, Loss, ItemWeight, CashWeight, DuckWeight, KibbleMin, KibbleMax;
        internal static readonly ConfigEntry<int>[] Prices = new ConfigEntry<int>[6];

        internal static void Bind(ConfigFile f)
        {
            const string general = "1. General", economy = "2. Economy", prices = "3. Prices",
                jam = "4. Jams", prizes = "5. Mystery", dev = "6. Developer";
            ConfigEntry<int> Option(string group, string key, int value, int lo, int hi, string en, string fr, string label)
            {
                Lang.Translate(group, key, label, fr);
                return f.Bind(group, key, value, new ConfigDescription(en, new AcceptableValueRange<int>(lo, hi)));
            }
            Enabled = f.Bind(general, "Enabled", true, "Place vending machines from the next level.");
            Minimum = Option(general, "MachinesMin", 1, 1, 6, "Minimum machines.", "Nombre minimal de distributeurs.", "Distributeurs minimum");
            Maximum = Option(general, "MachinesMax", 2, 1, 6, "Maximum machines.", "Nombre maximal de distributeurs.", "Distributeurs maximum");
            SlotsMin = Option(general, "SlotsMin", 3, 1, 5, "Minimum stocked buttons.", "Nombre minimal de produits par distributeur.", "Stock minimum");
            SlotsMax = Option(general, "SlotsMax", 5, 1, 5, "Maximum stocked buttons.", "Nombre maximal de produits par distributeur.", "Stock maximum");
            ProtectQuota = f.Bind(economy, "ProtectQuota", true, "Refuse loot needed to finish extraction.");
            Growth = Option(economy, "GrowthPercent", 15, 0, 100, "Price increase per cleared level (%).", "Hausse en pourcentage par niveau terminé.", "Hausse par niveau");
            Cap = Option(economy, "MaxMultiplier", 3, 1, 10, "Maximum price multiplier.", "Multiplicateur maximal du prix.", "Plafond du prix");
            var defaults = new[] { 4, 3, 5, 4, 2, 3 };
            for (int i = 0; i < defaults.Length; i++)
                Prices[i] = Option(prices, ((Product)i) + "K", defaults[i], 1, 100, Lang.En[i] + " base price in $K.",
                    "Prix de départ en milliers de dollars.", Lang.Fr[i] + " (k$)");
            KibbleMin = Option(prices, "KibbleMinK", 4, 1, 100, "Lowest price of a bag of kibble in $K. Sold while the crew has a dog from Company Pet.", "Prix le plus bas d'un sac de croquettes, en milliers de dollars. En vente quand l'équipe a un chien de Company Pet.", "Croquettes min (k$)");
            KibbleMax = Option(prices, "KibbleMaxK", 6, 1, 100, "Highest price of a bag of kibble in $K.", "Prix le plus haut d'un sac de croquettes, en milliers de dollars.", "Croquettes max (k$)");
            Jam = Option(jam, "JamPercent", 10, 0, 100, "Chance of jamming per purchase (%).", "Risque de blocage par achat (%).", "Risque de blocage");
            Noise = Option(jam, "NoiseRadius", 15, 0, 100, "Noise radius of a thump or a breakdown in metres.", "Portée du bruit d'un coup ou d'une panne en mètres.", "Portée du bruit");
            Risk = Option(jam, "BreakdownRiskPercent", 100, 0, 200, "How often a machine breaks down when it owes a lot of change, compared with normal (%). 100: no risk up to $5K of change, then 20%, 40% above $15K and 60% above $30K, plus 20 points without a purchase. 0: never.",
                "Fréquence des pannes quand le distributeur doit rendre beaucoup de monnaie, par rapport à la normale (%). 100 : aucun risque jusqu'à 5 000 $ à rendre, puis 20 %, 40 % au-delà de 15 000 $ et 60 % au-delà de 30 000 $, plus 20 points sans achat. 0 : jamais.", "Risque de panne");
            Loss = Option(jam, "BreakdownLossPercent", 50, 10, 100, "Share of the change lost in a breakdown (%).", "Part de la monnaie perdue lors d'une panne (%).", "Perte en cas de panne");
            ItemWeight = Option(prizes, "ProductWeight", 55, 0, 1000, "Weight for another product.", "Poids d'un autre produit dans le tirage.", "Produit");
            CashWeight = Option(prizes, "CashWeight", 20, 0, 1000, "Weight for a cash prize.", "Poids d'un gain en argent dans le tirage.", "Argent");
            DuckWeight = Option(prizes, "DuckWeight", 25, 0, 1000, "Weight for a rubber duck.", "Poids du canard dans le tirage.", "Canard");
            DevMenuEnabled = f.Bind(dev, "DevMenuEnabled", false, "Enable the developer menu.");
            DevMenuKey = f.Bind(dev, "DevMenuKey", "PageUp", KeyChoices.Describe("Toggle the developer menu."));
        }
    }
}
