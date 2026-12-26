using System.Collections.Generic;
using UnityEngine;

namespace VendingMachines
{
    /// <summary>
    /// The host's snapshot as plain arrays. Do not use JsonUtility for it: Unity's serializer only knows custom
    /// types from the game's own assemblies, so a List of our classes is silently left out and the other
    /// players get a level without machines.
    /// </summary>
    internal static class Wire
    {
        const int Head = 5, MachineInts = 15, EffectInts = 3;

        internal static object[] Pack(Snapshot s)
        {
            int n = s.Machines.Count, k = s.Effects.Count;
            var ints = new int[Head + n * MachineInts + k * EffectInts];
            var floats = new float[n * 4 + k * 3];
            var times = new double[n + k];
            int i = 0, f = 0, t = 0;
            ints[i++] = s.Purchases; ints[i++] = n; ints[i++] = k; ints[i++] = s.Risk; ints[i++] = s.Loss;
            foreach (var m in s.Machines)
            {
                ints[i++] = m.Credit; ints[i++] = m.Revision; ints[i++] = m.Slot; ints[i++] = m.Hits; ints[i++] = (int)m.Phase;
                foreach (int x in m.Stock) ints[i++] = x;
                foreach (int x in m.Prices) ints[i++] = x;
                floats[f++] = m.Pos.x; floats[f++] = m.Pos.y; floats[f++] = m.Pos.z; floats[f++] = m.Yaw;
                times[t++] = m.Started;
            }
            foreach (var e in s.Effects)
            {
                ints[i++] = (int)e.Kind; ints[i++] = e.Id; ints[i++] = e.Target;
                floats[f++] = e.Pos.x; floats[f++] = e.Pos.y; floats[f++] = e.Pos.z;
                times[t++] = e.End;
            }
            return new object[] { ints, floats, times };
        }

        /// <summary>Null when the arrays do not fit together or hold values out of range.</summary>
        internal static Snapshot Unpack(int level, int[] ints, float[] floats, double[] times)
        {
            if (ints.Length < Head) return null;
            int n = ints[1], k = ints[2];
            if (n < 0 || k < 0 || n > 64 || k > 1024 || ints.Length != Head + n * MachineInts + k * EffectInts ||
                floats.Length != n * 4 + k * 3 || times.Length != n + k) return null;
            if (ints[3] < 0 || ints[3] > 200 || ints[4] < 0 || ints[4] > 100) return null;
            foreach (float x in floats) if (float.IsNaN(x) || float.IsInfinity(x)) return null;
            var s = new Snapshot { Level = level, Purchases = ints[0], Risk = ints[3], Loss = ints[4], Machines = new List<Machine>(n), Effects = new List<Effect>(k) };
            int i = Head, f = 0, t = 0;
            for (int a = 0; a < n; a++)
            {
                var m = new Machine { Credit = ints[i++], Revision = ints[i++], Slot = ints[i++], Hits = ints[i++], Phase = (Phase)ints[i++] };
                for (int j = 0; j < 5; j++) m.Stock[j] = ints[i++];
                for (int j = 0; j < 5; j++) m.Prices[j] = ints[i++];
                if (m.Slot < -1 || m.Slot > 4 || m.Phase < Phase.Ready || m.Phase > Phase.Broken) return null;
                foreach (int x in m.Stock) if (x < -1 || x > (int)Product.Mystery && x != (int)Product.Kibble) return null;
                m.Pos = new Vector3(floats[f++], floats[f++], floats[f++]);
                m.Yaw = floats[f++];
                m.Started = times[t++];
                s.Machines.Add(m);
            }
            for (int a = 0; a < k; a++)
                s.Effects.Add(new Effect
                {
                    Kind = (Product)ints[i++], Id = ints[i++], Target = ints[i++],
                    Pos = new Vector3(floats[f++], floats[f++], floats[f++]), End = times[t++]
                });
            return s;
        }
    }
}
