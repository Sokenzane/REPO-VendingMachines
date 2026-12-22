using System.Collections.Generic;

namespace VendingMachines
{
    internal static partial class Lang
    {
        internal static readonly string[] En = { "Healing Can", "Energy Bar", "Smoke Grenade", "Anti-Shock Foam", "Flare", "Mystery Ticket", "Change Ticket", "Rubber Duck" };
        internal static readonly string[] Fr = { "Canette de soins", "Barre énergétique", "Grenade fumigène", "Mousse antichoc", "Fusée éclairante", "Ticket mystère", "Bon de monnaie", "Canard en plastique" };
        internal static string Name(Product p) => (French ? Fr : En)[(int)p];
        internal static string Sold => T("SOLD OUT", "ÉPUISÉ");
        internal static string Thump => T("Thump", "Donner un coup");
        internal static string Refund => T("Return credit", "Récupérer la monnaie");
        static readonly Dictionary<string, string> ConfigNamesFr = new Dictionary<string, string>
        {
            ["1. General"] = "1. Général",
            ["2. Economy"] = "2. Économie",
            ["3. Prices"] = "3. Prix",
            ["4. Jams"] = "4. Blocages",
            ["5. Mystery"] = "5. Ticket mystère",
            ["6. Developer"] = "6. Développement",
            ["Enabled"] = "Activé",
            ["Language"] = "Langue",
            ["ProtectQuota"] = "Protéger le quota",
            ["DevMenuEnabled"] = "Menu de test",
            ["DevMenuKey"] = "Touche du menu de test"
        };
        static readonly Dictionary<string, string> ConfigDescFr = new Dictionary<string, string>
        {
            ["1. General|Enabled"] = "Placer des distributeurs à partir du prochain niveau.",
            ["2. Economy|ProtectQuota"] = "Refuser le butin nécessaire pour terminer les extractions.",
            ["6. Developer|DevMenuEnabled"] = "Activer le menu de test.",
            ["6. Developer|DevMenuKey"] = "Ouvrir ou fermer le menu de test."
        };
        internal static void Translate(string group, string key, string label, string description)
        {
            ConfigNamesFr[key] = label;
            ConfigDescFr[group + "|" + key] = description;
        }
    }
}
