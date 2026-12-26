using System.Collections.Generic;
using UnityEngine;

namespace VendingMachines
{
    internal enum Cue { Hum, Gulp, Button, Whir, Clunk, Printer, Buzz, Bang, Squeak, Spray, Fizz, Pop, Cough }

    internal static class Sfx
    {
        static readonly Dictionary<Cue, AudioClip> clips = new Dictionary<Cue, AudioClip>();
        static readonly float[] durations = { 1, .53f, .12f, .46f, .65f, .73f, .45f, .85f, .28f, .6f, 1, .25f, 1.5f };
        static readonly System.Random random = new System.Random(166);
        static float Wave(float phase) => Mathf.Sin(2 * Mathf.PI * phase);

        // One cough: a bark of air over a dropping, rattling motor.
        static float Hack(float t, float noise) => t < 0 ? 0 : Mathf.Min(1, t * 90) * Mathf.Exp(-t * 11) *
            (.5f * noise + .5f * Wave(118 * t - 95 * t * t) + .3f * Mathf.Sign(Wave(43 * t)));

        // The game's sliders start at 75%, which takes 3 dB off twice (effects, then master). This gives them back. The rest is in Level.
        const float Boost = 1.55f, Level = 1.28f;

        /// <summary>Louder samples. Peaks above 0.7 are rounded off instead of clipped.</summary>
        static float[] Loud(float[] samples, float boost)
        {
            var louder = new float[samples.Length];
            for (int i = 0; i < louder.Length; i++)
            {
                float x = samples[i] * boost, size = System.Math.Abs(x);
                louder[i] = size <= .7f ? x : System.Math.Sign(x) * (.7f + .3f * (float)System.Math.Tanh((size - .7f) / .3f));
            }
            return louder;
        }

        static AudioClip Clip(Cue cue)
        {
            if (clips.TryGetValue(cue, out var clip) && clip) return clip;
            const int rate = 22050;
            var data = new float[(int)(rate * durations[(int)cue])];
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate, u = (float)i / data.Length, noise = (float)random.NextDouble() * 2 - 1;
                float env = Mathf.Min(1, Mathf.Min(u, 1 - u) * 18);
                float strike = Mathf.Exp(-t * 40) * noise;
                data[i] = Mathf.Clamp(cue switch
                {
                    Cue.Hum => .32f * Wave(60 * t) + .18f * Wave(120 * t) + .04f * Wave(182 * t),
                    Cue.Gulp => env * Wave(340 * t - 260 * t * t) * (.44f + .3f * Wave(t * 6)),
                    Cue.Button => (.55f * Wave(1550 * t) + .3f * noise) * Mathf.Exp(-t * 33),
                    Cue.Whir => env * (.3f * Wave(165 * t + 28 * t * t) + .18f * noise * Mathf.Abs(Wave(13 * t))),
                    Cue.Clunk => strike + .72f * Wave(103 * t) * Mathf.Exp(-t * 9) + .34f * Wave(682 * t) * Mathf.Exp(-t * 7),
                    Cue.Printer => env * (.22f * Wave(510 * t) + .25f * noise) * (.65f + .35f * Wave(36 * t)),
                    Cue.Buzz => .42f * env * Mathf.Sign(Wave(97 * t)),
                    Cue.Bang => strike + (.85f * Wave(68 * t) + .4f * Wave(373 * t) + .22f * Wave(1179 * t)) * Mathf.Exp(-t * 5),
                    Cue.Squeak => .57f * env * Wave(1210 * t + 1700 * t * t - 5600 * t * t * t),
                    Cue.Spray => .52f * noise * env * (1 - u),
                    Cue.Fizz => noise * (.18f + (noise > .97f ? .38f : 0)),
                    Cue.Cough => Hack(t, noise) + Hack(t - .42f, noise) + Hack(t - .84f, noise) * 1.2f + .2f * env * u * Wave(150 * t - 38 * t * t),
                    _ => .78f * Wave(640 * t - 1050 * t * t) * Mathf.Exp(-t * 19)
                }, -1, 1);
            }
            clip = AudioClip.Create("CHOMP." + cue, data.Length, 1, rate, false);
            clip.SetData(Loud(data, Boost), 0);
            clips[cue] = clip;
            return clip;
        }

        internal static AudioSource Loop(GameObject go, Cue cue, float volume)
        {
            var source = Source(go, cue, volume);
            source.playOnAwake = true; // starts again if the machine is switched off and on
            source.loop = true;
            source.maxDistance = 9;
            source.Play();
            return source;
        }

        static AudioSource Source(GameObject go, Cue cue, float volume)
        {
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = Clip(cue);
            source.spatialBlend = 1;
            source.volume = volume * Level;
            if (AudioManager.instance && AudioManager.instance.SoundMasterGroup) source.outputAudioMixerGroup = AudioManager.instance.SoundMasterGroup; // follows the game's volume settings
            return source;
        }

        // Not PlayClipAtPoint: its source has no mixer group, so the game's volume settings would not apply.
        internal static void Play(Cue cue, Vector3 position)
        {
            var go = new GameObject("CHOMP " + cue);
            go.transform.position = position;
            var source = Source(go, cue, .78f);
            source.Play();
            Object.Destroy(go, source.clip.length + .1f);
        }
    }
}
