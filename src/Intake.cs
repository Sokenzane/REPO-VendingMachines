using System.Collections.Generic;
using UnityEngine;

namespace VendingMachines
{
    internal sealed partial class Manager
    {
        readonly Collider[] overlaps = new Collider[64];

        bool Loose(ValuableObject v)
        {
            if (!v || !v.isActiveAndEnabled || !v.dollarValueSet || v.committedToExtraction ||
                !(v.dollarValueCurrent >= 1 && v.dollarValueCurrent < int.MaxValue) ||
                Spent.Contains(v.GetInstanceID()) || RoundDirector.instance.dollarHaulList.Contains(v.gameObject)) return false;
            var body = v.physGrabObject;
            return body && !body.dead && !body.isEnemy && !body.isPlayer && !body.isCart &&
                !v.GetComponent<PlayerDeathHead>() && !v.GetComponent<PlayerAvatar>() &&
                !v.GetComponent<Enemy>() && !v.GetComponent<ItemAttributes>() &&
                (!SemiFunc.IsMultiplayer() || (body.photonView && body.photonView.ViewID > 0 && body.photonView.IsMine));
        }

        readonly HashSet<int> counted = new HashSet<int>();

        internal (long loose, long need, int haul) Quota()
        {
            var round = RoundDirector.instance;
            long loose = 0;
            counted.Clear();
            foreach (var v in ValuableDirector.instance.valuableList)
                if (Loose(v) && counted.Add(v.GetInstanceID())) loose += (int)v.dollarValueCurrent;
            // Recompute from the same lists as RoundDirector.Update. Its cached
            // currentHaul can still include a prop removed earlier in this frame.
            int haul = round.extractionPointCurrent ? round.extractionPointCurrent.HalloweenRewardCredit() : 0;
            foreach (var obj in round.dollarHaulList)
                if (obj && obj.TryGetComponent<ValuableObject>(out var v) && counted.Add(v.GetInstanceID()))
                    haul += (int)v.dollarValueCurrent;
            foreach (var box in round.valuableBoxHaulList)
                if (box) haul += (int)box.CurrentValue;
            foreach (var box in FindObjectsByType<ItemValuableBox>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (box && !round.valuableBoxHaulList.Contains(box)) loose += (int)box.CurrentValue;
            int active = round.extractionPointActive && round.extractionPointCurrent ? round.extractionPointCurrent.haulGoal : 0;
            long need = round.extractionPointsFetched ? Rules.Needed(round.haulGoal, round.extractionPoints,
                round.extractionPointsCompleted, active, haul) : long.MaxValue;
            return (loose, need, haul);
        }

        void Intake(Machine m, Cabinet view)
        {
            // Poll the trigger as a box so sleeping loot, static overlaps and
            // multiple child colliders all obey the same continuous dwell time.
            var mouth = view.Mouth;
            int count = Physics.OverlapBoxNonAlloc(mouth.transform.TransformPoint(mouth.center), mouth.size / 2,
                overlaps, m.Rotation, ~0, QueryTriggerInteraction.Ignore);
            ValuableObject next = null;
            for (int i = 0; i < count; i++)
            {
                var rb = overlaps[i].attachedRigidbody;
                if (!rb) continue;
                var v = rb.GetComponent<ValuableObject>();
                if (!Loose(v)) continue;
                next = v;
                if (v == m.Candidate) break;
            }
            if (!next || next != m.Candidate) { m.Candidate = next; m.Since = Time.time; return; }
            if (Time.time - m.Since < .4f) return;
            var q = Quota();
            int amount = (int)next.dollarValueCurrent;
            if (!Rules.Deposit(m.Credit, amount, q.loose, ModConfig.ProtectQuota.Value ? q.need : 0, out int balance))
            {
                Set(m, Phase.Refused);
                Sound(Cue.Buzz, m.Pos);
                return;
            }
            int id = next.GetInstanceID();
            if (!Spent.Add(id)) return;
            var body = next.physGrabObject;
            // Capture the renderers before the network destroy. Only the cosmetic
            // copy travels through the teeth. No Break or DestroyObject effects.
            try
            {
                Sound(Cue.Gulp, m.Pos, view.Index, body);
                Prefabs.Remove(body);
            }
            catch
            {
                Spent.Remove(id);
                throw;
            }
            m.Credit = balance;
            Set(m, Phase.Eating);
        }
    }
}
