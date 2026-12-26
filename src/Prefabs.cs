using System;
using System.Linq;
using HarmonyLib;
using Photon.Pun;
using REPOLib.Modules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace VendingMachines
{
    internal static class Prefabs
    {
        static readonly PrefabRef[] Registered = new PrefabRef[9];
        static Transform holder;
        internal static bool Ready => Registered.All(p => p != null);

        static readonly string[] Templates = { "Item Grenade Stun", "Item Grenade Explosive", "Item Grenade Shockwave", "Item Grenade Duct Taped" };

        // The game fills StatsManager.itemDictionary here, on every peer and before any room is joined.
        // Its items are not under a "ScriptableObjects" resource path, so always read the game's own list.
        [HarmonyPatch(typeof(StatsManager), "LoadItemsFromFolder")]
        static class Startup
        {
            [HarmonyPostfix] static void Postfix(StatsManager __instance) => Build(__instance);
        }

        static GameObject Template(StatsManager stats)
        {
            var items = stats && stats.itemDictionary != null ? stats.itemDictionary.Values.Where(i => i).ToArray() : new Item[0];
            var item = Templates.Select(n => items.FirstOrDefault(i => i.name == n)).FirstOrDefault(i => i) ??
                items.FirstOrDefault(i => i.itemType == SemiFunc.itemType.grenade && i.prefab != null && i.prefab.IsValid());
            if (!item || item.prefab == null)
            {
                Plugin.Log.LogWarning($"No grenade to build the products from among the game's {items.Length} items.");
                return null;
            }
            GameObject source = null;
            try { source = item.prefab.Prefab; } catch (Exception ex) { Plugin.Log.LogWarning("PrefabRef load failed: " + ex.Message); }
            if (!source) source = Resources.Load<GameObject>(item.prefab.ResourcePath);
            if (!source) Plugin.Log.LogError("Could not load " + item.prefab.ResourcePath);
            return source;
        }

        internal static void Build(StatsManager stats)
        {
            if (Ready) return;
            try
            {
                var template = Template(stats);
                if (!template) return;
                Model.Load();
                if (!holder)
                {
                    holder = new GameObject("VendingMachines.Prefabs").transform;
                    holder.gameObject.SetActive(false);
                    Object.DontDestroyOnLoad(holder.gameObject);
                    holder.gameObject.hideFlags = HideFlags.HideAndDontSave;
                }
                for (int i = 0; i < Registered.Length; i++)
                {
                    if (Registered[i] != null) continue;
                    var kind = (Product)i;
                    var go = Object.Instantiate(template, holder);
                    go.name = Plugin.Guid + "." + kind;
                    Prepare(go, kind);
                    Registered[i] = NetworkPrefabs.RegisterNetworkPrefab(go);
                    if (Registered[i] == null) throw new InvalidOperationException(go.name);
                }
                Plugin.Log.LogInfo("Registered nine level-only network prefabs.");
            }
            catch (Exception ex) { Plugin.Log.LogError(ex); }
        }

        static void Prepare(GameObject go, Product kind)
        {
            var solid = go.GetComponentsInChildren<Collider>(true).First(c => !c.isTrigger);
            var layer = solid.gameObject.layer;
            string tag = solid.tag;
            var surface = solid.sharedMaterial;
            // Keep the grab, physics, room checks, audio and Photon transform. In
            // particular, ItemAttributes and ItemEquippable would write to the save.
            foreach (var script in go.GetComponents<MonoBehaviour>().Reverse())
                if (script.GetType().Name.StartsWith("Item", StringComparison.Ordinal) || script is MapCustom)
                    Object.DestroyImmediate(script);
            while (go.transform.childCount > 0) Object.DestroyImmediate(go.transform.GetChild(0).gameObject);
            foreach (var c in go.GetComponents<Collider>()) Object.DestroyImmediate(c);
            var view = go.GetComponent<PhotonView>();
            view.ObservedComponents?.RemoveAll(c => !c);
            go.transform.localScale = Vector3.one;
            var body = go.GetComponent<NotValuableObject>();
            var mass = ScriptableObject.CreateInstance<PhysAttribute>();
            mass.mass = kind == Product.Change ? .18f : .45f;
            mass.hideFlags = HideFlags.HideAndDontSave;
            var impact = go.GetComponent<PhysGrabObjectImpactDetector>();
            impact.destroyDisable = kind != Product.Change;
            impact.indestructibleBreakEffects = false;
            if (kind == Product.Change)
            {
                var v = go.AddComponent<ValuableObject>();
                v.status = ValuableObject.Status.Finalized;
                v.volumeType = ValuableVolume.Type.Tiny;
                v.physAttributePreset = mass;
                v.audioPreset = body.audioPreset;
                v.particleColors = body.particleColors;
                v.valuePreset = ScriptableObject.CreateInstance<Value>();
                v.durabilityPreset = ScriptableObject.CreateInstance<Durability>();
                v.durabilityPreset.fragility = 3;
                v.durabilityPreset.durability = 100;
                v.debugVolume = false;
                Object.DestroyImmediate(body);
            }
            else
            {
                body.physAttributePreset = mass;
                body.hasHealth = false;
                body.durabilityPreset = null;
            }
            var visual = Model.Node(kind.ToString(), go.transform, Vector3.zero);
            visual.gameObject.layer = layer;
            visual.tag = tag;
            var box = visual.gameObject.AddComponent<BoxCollider>();
            box.size = Model.Size(kind);
            box.sharedMaterial = surface;
            visual.gameObject.AddComponent<PhysGrabObjectCollider>();
            go.AddComponent<Goods>().Kind = kind;
            go.SetActive(true);
        }

        internal static Goods Spawn(Product kind, Vector3 point, Quaternion rotation, int amount, bool torn = false)
        {
            GameObject go = null;
            try
            {
                if (!Ready || !Manager.Host || (kind == Product.Change && amount <= 0)) return null;
                go = NetworkPrefabs.SpawnNetworkPrefab(Registered[(int)kind], point, rotation, 0, torn ? new object[] { amount, true } : new object[] { amount });
                if (!go) return null;
                if (!go.activeSelf) go.SetActive(true);
                if (!go.activeInHierarchy || !go.GetComponent<PhysGrabObject>() ||
                    (SemiFunc.IsMultiplayer() && go.GetComponent<PhotonView>().ViewID == 0))
                    throw new InvalidOperationException("Incomplete vending spawn: " + kind);
                var goods = go.GetComponent<Goods>();
                goods.SetAmount(amount);
                goods.Torn = torn;
                return goods;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError(ex);
                if (go) Rollback(go);
                return null;
            }
        }

        // A failed paired delivery can be rolled back in the spawn frame,
        // before PhysGrabObject.Start assigns its cached photonView.
        internal static void Rollback(GameObject go)
        {
            var pv = go.GetComponent<PhotonView>();
            if (SemiFunc.IsMultiplayer() && pv && pv.ViewID > 0) PhotonNetwork.Destroy(go);
            else Object.Destroy(go);
        }

        internal static int Id(Component obj) => SemiFunc.IsMultiplayer() ? obj.GetComponent<PhotonView>().ViewID : obj.gameObject.GetInstanceID();

        internal static void Remove(PhysGrabObject body)
        {
            int id = SemiFunc.IsMultiplayer() ? body.photonView.ViewID : -1;
            foreach (var grab in body.playerGrabbing.ToArray())
                if (grab && grab.grabbedPhysGrabObject == body) grab.OverrideGrabRelease(id, .12f);
            body.DestroyPhysGrabObject();
        }
    }

    internal sealed class Goods : MonoBehaviour
    {
        public Product Kind;
        internal int Amount;
        internal bool Used, Armed, Torn;
        internal float FireAt;
        float squeakAt;
        TMPro.TextMeshPro ink;
        ValuableObject ticket;

        void Start()
        {
            var data = SemiFunc.IsMultiplayer() ? GetComponent<PhotonView>().InstantiationData : null;
            if (data != null && data.Length >= 1 && data[0] is int dollars) SetAmount(dollars);
            if (data != null && data.Length >= 2 && data[1] is bool torn) Torn = torn;
            if (Kind == Product.Change)
            {
                ink = Cabinet.Label(transform, new Vector3(0, -.005f - (Torn ? Rip() : 0), .0027f), .09f, .04f, new Color(.09f, .055f, .1f));
                ink.text = "$" + Amount;
            }
        }

        // Swaps the whole ticket for its torn half. Returns how far the paper was moved to stay centred.
        float Rip()
        {
            var paper = GetComponentInChildren<MeshFilter>();
            paper.sharedMesh = Model.TornTicket;
            paper.GetComponent<BoxCollider>().size = Model.TornTicket.bounds.size;
            return Model.TornShift;
        }

        internal void SetAmount(int dollars)
        {
            Amount = dollars;
            if (Kind != Product.Change) return;
            ticket = GetComponent<ValuableObject>();
            ticket.dollarValueOverride = dollars;
            ticket.DollarValueSetLogic();
        }

        void Update()
        {
            if (ticket && ink && (int)ticket.dollarValueCurrent != Amount)
            {
                Amount = (int)ticket.dollarValueCurrent;
                ink.text = "$" + Amount;
            }
            if (!Armed || Used || !Manager.Host || !Manager.InLevel) return;
            if (Time.time >= FireAt)
                Manager.Instance.Ignite(this);
        }

        void OnCollisionEnter(Collision hit)
        {
            if (Kind == Product.Duck && hit.relativeVelocity.sqrMagnitude > .45f && Time.time >= squeakAt && Manager.Host && Manager.InLevel)
            {
                squeakAt = Time.time + .32f;
                Manager.Instance.Sound(Cue.Squeak, transform.position);
            }
        }
    }
}
