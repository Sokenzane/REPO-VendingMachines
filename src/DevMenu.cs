using System.Linq;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;
using static VendingMachines.Lang;

namespace VendingMachines
{
    internal sealed partial class DevMenu : MonoBehaviour
    {
        internal static DevMenu Instance;
        internal bool IsOpen;
        int choice;
        string result = "";
        const int Count = 14;
        void Awake() => Instance = this;
        Machine Nearest()
        {
            var from = Placement.Viewer(PlayerAvatar.instance);
            return Manager.Instance.State.Machines.OrderBy(m => (m.Pos - from).sqrMagnitude).FirstOrDefault();
        }

        static string Action(int index) => index switch
        {
            0 => T("Place machine in front", "Placer un distributeur devant moi"),
            1 => T("Add $10K", "Ajouter 10 000 $"),
            2 => T("Restock", "Réapprovisionner"),
            3 => T("Jam next sale", "Bloquer le prochain achat"),
            10 => T("Print $5K ticket", "Imprimer un bon de 5 000 $"),
            11 => T("Spawn test valuable", "Faire apparaître un objet de valeur"),
            12 => T("Give ", "Donner ") + Lang.Name(Product.Kibble),
            13 => T("Break down on the next change", "Panne à la prochaine monnaie"),
            _ => T("Give ", "Donner ") + Lang.Name((Product)(index - 4))
        };

        void Update()
        {
            if (!ModConfig.DevMenuEnabled.Value || !Manager.InLevel || !PlayerAvatar.instance) { IsOpen = false; return; }
            var kb = Keyboard.current;
            if (kb == null || !SemiFunc.NoTextInputsActive()) return;
            if (kb[KeyChoices.Parse(ModConfig.DevMenuKey.Value, Key.PageUp)].wasPressedThisFrame) IsOpen = !IsOpen;
            if (!IsOpen) return;
            if (kb.downArrowKey.wasPressedThisFrame) choice = (choice + 1) % Count;
            if (kb.upArrowKey.wasPressedThisFrame) choice = (choice + Count - 1) % Count;
            if (Manager.Host && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                DevPanel.Remember("Vending Machines", Action(choice));
                Go();
            }
        }

        string Go()
        {
                result = Run() ? Action(choice) : !Prefabs.Ready ? T("Products failed to load, see the log", "Produits non chargés, voir le journal") :
                    (choice >= 1 && choice <= 3 || choice == 13) && Nearest() == null ? T("No machine in this level yet", "Aucun distributeur dans ce niveau") :
                    T("Unavailable or busy", "Indisponible ou occupé");
                Plugin.Log.LogInfo("[Dev] " + result);
                return result;
        }

        bool Run()
        {
            if (!Prefabs.Ready || !Camera.main) return false;
            var manager = Manager.Instance;
            if (choice == 0)
            {
                if (!Placement.InFrontOf(PlayerAvatar.instance, out var pos, out float yaw)) return false;
                manager.Add(pos, yaw);
                return true;
            }
            if (choice <= 3 || choice == 13)
            {
                var m = Nearest();
                if (m == null || m.Phase != Phase.Ready && !(choice == 2 && m.Phase == Phase.Broken)) return false;
                if (choice == 1) m.Credit = Mathf.Min(1 << 24, m.Credit + 10000);
                if (choice == 2) manager.Restock(m);
                if (choice == 3) m.ForceJam = true;
                if (choice == 13) m.ForceBreak = true;
                manager.Set(m, Phase.Ready);
                return true;
            }
            var cam = Camera.main.transform;
            var at = cam.position + cam.forward * .8f;
            if (choice == 11)
            {
                var pool = ValuableDirector.instance.smallValuables;
                if (pool == null || pool.Count == 0) return false;
                var prefab = pool[Random.Range(0, pool.Count)];
                var obj = SemiFunc.IsMultiplayer() ? PhotonNetwork.InstantiateRoomObject(prefab.ResourcePath, at, Quaternion.identity) :
                    Instantiate(prefab.Prefab, at, Quaternion.identity);
                if (!obj) return false;
                obj.GetComponent<ValuableObject>().dollarValueOverride = 9000;
                return true;
            }
            var kind = choice == 12 ? Product.Kibble : (Product)(choice - 4);
            return Prefabs.Spawn(kind, at, Quaternion.LookRotation(-cam.forward), kind == Product.Change ? 5000 : Manager.Price(kind));
        }

        float quotaAt;
        (long loose, long need, int haul) q;
        internal static readonly Color Accent = new Color(.41f, .84f, 1f); // the machine's lamp
        void OnGUI()
        {
            if (!IsOpen || !Manager.InLevel || !PlayerAvatar.instance || Event.current.type != EventType.Repaint) return;
            var m = Nearest();
            var rows = new DevPanel.Row[Count];
            for (int i = 0; i < Count; i++) rows[i] = i == 3 && m != null ? DevPanel.Row.Toggle(Action(i), m.ForceJam) : i == 13 && m != null ? DevPanel.Row.Toggle(Action(i), m.ForceBreak) : Action(i);
            string key = ModConfig.DevMenuKey.Value;
            DevPanel.Draw("Vending Machines", Accent, null, rows, choice, Manager.Host ? null : T("Host only.", "Hôte seulement."), result, Info(),
                T($"Up/Down: choose   Enter: run   {key}: close", $"Haut/Bas : choisir   Entrée : lancer   {key} : fermer"));
        }

        internal System.Collections.Generic.IEnumerable<string> Info()
        {
            var info = new System.Collections.Generic.List<string>();
            if (!Manager.InLevel || !PlayerAvatar.instance) return info;
            var m = Nearest();
            if (m != null)
            {
                info.Add(T($"Nearest machine: ${m.Credit} credit, {m.Phase}", $"Distributeur le plus proche : {m.Credit} $ de crédit, {m.Phase}"));
                info.Add(string.Join("   ", Enumerable.Range(0, 5).Select(i => (i + 1) + ". " + Cabinet.Offer(m, i))));
            }
            if (Manager.Host)
            {
                if (Time.time >= quotaAt) { q = Manager.Instance.Quota(); quotaAt = Time.time + .25f; }
                info.Add(T($"Loose ${q.loose}   Haul ${q.haul}   Needed ${q.need}", $"Au sol {q.loose} $   Collecte {q.haul} $   Reste {q.need} $"));
                info.Add(T("Quota guard: ", "Protection du quota : ") + (ModConfig.ProtectQuota.Value ? T("on", "oui") : T("off", "non")));
            }
            return info;
        }
    }
}
