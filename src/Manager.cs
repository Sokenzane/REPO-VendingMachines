using System;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;
using Random = UnityEngine.Random;

namespace VendingMachines
{
    [Serializable]
    internal sealed class Machine
    {
        public Vector3 Pos;
        public float Yaw;
        public int Credit, Revision, Slot = -1, Hits;
        public Phase Phase;
        public double Started;
        public int[] Stock = new int[5], Prices = new int[5];
        [NonSerialized] internal bool ForceJam, JamNext, ForceBreak;
        [NonSerialized] internal float HitAt;
        [NonSerialized] internal ValuableObject Candidate;
        [NonSerialized] internal float Since;
        internal Quaternion Rotation => Quaternion.Euler(0, Yaw, 0);
        internal Vector3 World(Vector3 point) => Pos + Rotation * point;
        internal float Age => Mathf.Max(0, (float)(Manager.Clock - Started));
        internal bool Empty => Array.TrueForAll(Stock, n => n < 0);
    }

    [Serializable]
    internal sealed class Snapshot
    {
        public int Level, Purchases, Risk, Loss; // Risk and Loss: the host's settings, shown before you press
        public List<Machine> Machines = new List<Machine>();
        public List<Effect> Effects = new List<Effect>();
    }

    internal sealed partial class Manager : MonoBehaviour, Photon.Realtime.IOnEventCallback
    {
        internal static Manager Instance;
        internal static bool Host => GameManager.instance && SemiFunc.IsMasterClientOrSingleplayer();
        internal static bool InLevel => GameManager.instance && RunManager.instance && SemiFunc.RunIsLevel() &&
            !SemiFunc.RunIsTutorial() && LevelGenerator.Instance && LevelGenerator.Instance.Generated &&
            RoundDirector.instance && ValuableDirector.instance && GameDirector.instance && EnemyDirector.instance;
        internal static double Clock => SemiFunc.IsMultiplayer() && PhotonNetwork.InRoom ? PhotonNetwork.Time : Time.timeAsDouble;
        internal Snapshot State = new Snapshot();
        internal readonly HashSet<int> Spent = new HashSet<int>();
        readonly List<Cabinet> views = new List<Cabinet>();
        RoundDirector session;
        bool listening, dirty, enabledForLevel;
        float placeAt, syncAt, logAt;
        int attempts;

        void Awake() => Instance = this;
        void OnDestroy()
        {
            if (listening) PhotonNetwork.RemoveCallbackTarget(this);
            Clear();
            Instance = null;
        }

        void Clear()
        {
            foreach (var v in views) if (v) Destroy(v.gameObject);
            views.Clear();
            ClearEffects();
            Spent.Clear();
            State = new Snapshot();
            attempts = 0;
            answered.Clear();
            rollAt = 0;
            rolled = false;
            prompt = null;
            dirty = false;
        }

        void Update()
        {
            try { Tick(); }
            catch (Exception ex)
            {
                if (Time.unscaledTime < logAt) return;
                logAt = Time.unscaledTime + 4;
                Plugin.Log.LogError(ex);
            }
        }

        void Tick()
        {
            if (!listening && GameManager.instance)
            {
                PhotonNetwork.AddCallbackTarget(this);
                listening = true;
            }
            var current = InLevel ? RoundDirector.instance : null;
            if (!ReferenceEquals(current, session))
            {
                Clear();
                session = current;
                enabledForLevel = ModConfig.Enabled.Value;
                placeAt = Time.time + 3.6f; // let Safe Cracking create its solid cases first
            }
            if (!current || !PlayerAvatar.instance || GameDirector.instance.currentState != GameDirector.gameState.Main) return;
            if (Host && State.Level == 0 && enabledForLevel && Time.time >= placeAt) Place();
            if (State.Level == 0) return;
            while (views.Count < State.Machines.Count)
            {
                int id = views.Count;
                views.Add(Cabinet.Create(id, State.Machines[id]));
            }
            if (Host)
            {
                State.Risk = ModConfig.Risk.Value;
                State.Loss = ModConfig.Loss.Value;
                for (int i = 0; i < State.Machines.Count; i++) Advance(i, State.Machines[i]);
                UpdateEffects();
                if (dirty || Time.time >= syncAt)
                {
                    Publish();
                    dirty = false;
                    syncAt = Time.time + 1.5f;
                }
            }
            RenderEffects();
            InputTick();
            for (int i = 0; i < views.Count; i++)
                views[i].Draw(State.Machines[i], i == focus ? button : -1);
        }

        static int Count(int a, int b) => Random.Range(Math.Min(a, b), Math.Max(a, b) + 1);
        void Place()
        {
            if (!Prefabs.Ready) Prefabs.Build(StatsManager.instance);
            if (!Prefabs.Ready) { enabledForLevel = false; Plugin.Log.LogError("No vending prefabs."); return; }
            var spots = Placement.Find(Count(ModConfig.Minimum.Value, ModConfig.Maximum.Value));
            if (spots.Count == 0 && ++attempts < 5) { placeAt = Time.time + 1.6f; return; }
            State.Level = Random.Range(1, int.MaxValue);
            foreach (var spot in spots) Add(spot.pos, spot.yaw);
            dirty = true;
            Plugin.Log.LogInfo($"Placed {spots.Count} vending machine(s), {Doors.Refused} spot(s) skipped near doors.");
        }

        internal void Add(Vector3 position, float angle)
        {
            if (State.Level == 0) State.Level = Random.Range(1, int.MaxValue);
            var machine = new Machine { Pos = position, Yaw = angle };
            Restock(machine);
            State.Machines.Add(machine);
        }

        internal static int Price(Product p) => p == Product.Kibble ? Count(ModConfig.KibbleMin.Value, ModConfig.KibbleMax.Value) * 1000 : Rules.Price(ModConfig.Prices[(int)p].Value,
            RunManager.instance.levelsCompleted, ModConfig.Growth.Value, ModConfig.Cap.Value);

        internal void Restock(Machine m)
        {
            var order = Enumerable.Range(0, 6).OrderBy(_ => Random.value).ToArray();
            int count = Count(ModConfig.SlotsMin.Value, ModConfig.SlotsMax.Value);
            if (PetLink.HasPet) order[Random.Range(0, count)] = (int)Product.Kibble; // with a dog, every machine has a bag
            for (int i = 0; i < 5; i++)
            {
                m.Stock[i] = i < count ? order[i] : -1;
                m.Prices[i] = i < count ? Price((Product)order[i]) : 0;
            }
            Set(m, Phase.Ready);
        }

        internal void Set(Machine m, Phase phase)
        {
            m.Phase = phase;
            m.Started = Clock;
            m.Candidate = null;
            m.Revision++;
            dirty = true;
        }

        void Advance(int index, Machine m)
        {
            switch (m.Phase)
            {
                case Phase.Ready:
                    if (m.Empty)
                    {
                        if (m.Credit > 0) Refund(m);
                    }
                    else Intake(m, views[index]);
                    break;
                case Phase.Turning:
                    if (m.Age >= .46f) Set(m, m.JamNext ? Phase.Jammed : Phase.Falling);
                    break;
                case Phase.Jammed: break;
                case Phase.Falling:
                case Phase.Returning:
                    if (m.Age < .73f) break;
                    if (Fails(m)) Choke(m, index);
                    else Deliver(m);
                    break;
                case Phase.Choking:
                    if (m.Age >= 1.5f) Deliver(m);
                    break;
                case Phase.Broken: break; // for the rest of the level
                default:
                    if (m.Age >= (m.Phase == Phase.Eating ? .78f : 1.8f)) Set(m, Phase.Ready);
                    break;
            }
        }

        internal void Thump(int index)
        {
            if (!Host || !InLevel || index < 0 || index >= State.Machines.Count) return;
            var m = State.Machines[index];
            if (m.Phase != Phase.Jammed || Time.time < m.HitAt) return;
            m.HitAt = Time.time + .4f;
            Set(m, Rules.Free(++m.Hits, Random.Range(0, 100)) ? Phase.Falling : Phase.Jammed);
            Sound(Cue.Bang, m.Pos, index);
            Alert(m);
        }

        static void Alert(Machine m)
        {
            int radius = ModConfig.Noise.Value;
            if (radius > 0) EnemyDirector.instance.SetInvestigate(m.World(Vector3.forward * .9f), radius);
        }

        void Refund(Machine m)
        {
            m.Slot = -1;
            Set(m, Phase.Returning);
        }

        /// <summary>Change printed by this button (or the lever), and the chance of a breakdown in percent.</summary>
        internal (int change, int risk) Odds(Machine m, int action)
        {
            bool bought = action != Return;
            int change = m.Credit - (bought ? m.Prices[action] : 0);
            return (change, Rules.Risk(change, bought, State.Risk));
        }

        bool Fails(Machine m)
        {
            var (change, risk) = Odds(m, m.Phase == Phase.Falling ? m.Slot : Return);
            if (change <= 0 || !m.ForceBreak && Random.Range(0, 100) >= risk) return false;
            m.ForceBreak = false;
            return true;
        }

        // The credit stays on the machine until Deliver has made both the product and the torn ticket.
        void Choke(Machine m, int index)
        {
            Set(m, Phase.Choking);
            Sound(Cue.Cough, m.Pos, index);
            Alert(m);
        }

        void Deliver(Machine m)
        {
            bool broken = m.Phase == Phase.Choking, sale = m.Phase == Phase.Falling || broken && m.Slot >= 0;
            int price = sale ? m.Prices[m.Slot] : 0;
            Vector3 Tray(Product p, int lane) => m.World(new Vector3(Cabinet.X(lane), .275f + Model.Size(p).y / 2, .26f));
            int lost = broken ? Rules.Lost(m.Credit - price, State.Loss) : 0;
            bool printing = m.Credit - lost > price;
            bool paid = Rules.Pay(ref m.Credit, price, change =>
            {
                Goods item = null;
                if (sale)
                {
                    var p = (Product)m.Stock[m.Slot];
                    item = Prefabs.Spawn(p, Tray(p, m.Slot), m.Rotation, price);
                    if (!item) return false;
                }
                change -= lost;
                if (change <= 0) return true;
                var ticket = Prefabs.Spawn(Product.Change, Tray(Product.Change, sale && m.Slot >= 2 ? 0 : 4), m.Rotation, change, broken);
                if (ticket) return true;
                if (item) Prefabs.Rollback(item.gameObject);
                return false;
            });
            if (!paid) { Set(m, Phase.Fault); Sound(Cue.Buzz, m.Pos); return; }
            if (sale)
            {
                m.Stock[m.Slot] = -1;
                State.Purchases++;
            }
            Set(m, broken ? Phase.Broken : Phase.Ready);
            if (broken) Plugin.Log.LogInfo($"A vending machine broke down and kept ${lost}.");
            if ((sale || broken) && printing) Sound(Cue.Printer, m.Pos);
            Sound(Cue.Clunk, m.Pos);
        }
    }
}
