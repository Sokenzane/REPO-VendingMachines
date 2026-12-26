using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;
using Random = UnityEngine.Random;

namespace VendingMachines
{
    [Serializable]
    internal sealed class Effect
    {
        public Product Kind;
        public int Id, Target;
        public Vector3 Pos;
        public double End;
        [NonSerialized] internal ValuableObject Valuable;
    }

    internal sealed partial class Manager
    {
        int serial;
        readonly Dictionary<int, GameObject> visuals = new Dictionary<int, GameObject>();

        void Consume(int actor, PlayerAvatar player, Transform eye, int id)
        {
            var grab = player.physGrabber;
            var body = grab.grabbedPhysGrabObject;
            if (!grab.grabbed || !body || !body.playerGrabbing.Contains(grab) || Prefabs.Id(body) != id ||
                Vector3.Distance(eye.position, body.centerPoint) > 8) return;
            var g = body.GetComponent<Goods>();
            if (!g || g.Used || g.Armed || !Rules.Usable(g.Kind)) return;
            var pos = body.centerPoint;
            switch (g.Kind)
            {
                case Product.Can:
                    var hp = player.playerHealth;
                    if (!hp || hp.health <= 0 || hp.health >= hp.maxHealth) return;
                    hp.HealOther(Math.Min(25, hp.maxHealth - hp.health), true);
                    break;
                case Product.Bar:
                    State.Effects.RemoveAll(e => e.Kind == Product.Bar && e.Target == actor);
                    AddEffect(Product.Bar, pos, 15, actor);
                    break;
                case Product.Foam:
                    var v = AimLoot(eye, body);
                    if (!v || State.Effects.Any(e => e.Kind == Product.Foam && e.Valuable == v)) return;
                    AddEffect(Product.Foam, v.transform.position, 0, Prefabs.Id(v), v);
                    break;
                case Product.Kibble:
                    if (PetLink.Feed(pos)) break;
                    Sound(Cue.Buzz, pos);
                    return;
                case Product.Mystery:
                    int a = ModConfig.ItemWeight.Value, b = ModConfig.CashWeight.Value, c = ModConfig.DuckWeight.Value;
                    var prize = Rules.Prize(a, b, c, Random.Range(0, Math.Max(1, a + b + c)), Random.Range(0, 5));
                    int value = prize == Product.Change ? Random.Range(1, 2 * g.Amount + 1) : prize == Product.Duck ? 0 : Price(prize);
                    if (!Prefabs.Spawn(prize, pos, body.transform.rotation, value)) return;
                    break;
                case Product.Smoke:
                case Product.Flare:
                    g.Armed = true;
                    bool drop = g.Kind == Product.Flare && eye.forward.y < -.65f;
                    g.FireAt = Time.time + (g.Kind == Product.Smoke ? 1.15f : drop ? .55f : .85f);
                    foreach (var holder in body.playerGrabbing.ToArray())
                        if (holder && holder.grabbedPhysGrabObject == body) holder.OverrideGrabRelease(SemiFunc.IsMultiplayer() ? id : -1, .25f);
                    body.rb.linearVelocity = drop ? Vector3.down : eye.forward * (g.Kind == Product.Flare ? 5 : 8) + Vector3.up * 1.35f;
                    Sound(Cue.Button, pos);
                    return;
                default: return;
            }
            g.Used = true;
            var sound = g.Kind == Product.Foam ? Cue.Spray : Cue.Pop;
            Prefabs.Remove(body);
            Sound(sound, pos);
        }

        ValuableObject AimLoot(Transform eye, PhysGrabObject held)
        {
            var hits = Physics.RaycastAll(eye.position, eye.forward, 4,
                LayerMask.GetMask("Default", "PhysGrabObject") | SemiFunc.LayerMaskGetPhysGrabObject().value, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits.OrderBy(h => h.distance))
            {
                if (hit.rigidbody == held.rb) continue;
                var v = hit.collider.GetComponentInParent<ValuableObject>();
                return Loose(v) ? v : null;
            }
            return null;
        }

        internal void Ignite(Goods g)
        {
            g.Used = true;
            var at = g.transform.position;
            if (g.Kind == Product.Flare && Physics.Raycast(at + Vector3.up * .08f, Vector3.down, out var ground, 4,
                LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore)) at = ground.point + Vector3.up * .05f;
            AddEffect(g.Kind, at, g.Kind == Product.Smoke ? 8 : 30);
            Sound(Cue.Spray, g.transform.position);
            Prefabs.Remove(g.GetComponent<PhysGrabObject>());
        }

        void AddEffect(Product kind, Vector3 pos, int duration, int target = 0, ValuableObject v = null)
        {
            State.Effects.Add(new Effect
            {
                Id = ++serial,
                Kind = kind,
                Pos = pos,
                Target = target,
                Valuable = v,
                End = duration > 0 ? Clock + duration : 0
            });
            dirty = true;
        }

        [HarmonyPatch(typeof(PhysGrabObjectImpactDetector), nameof(PhysGrabObjectImpactDetector.Break))]
        static class Shield
        {
            [HarmonyPrefix]
            static bool Prefix(PhysGrabObjectImpactDetector __instance, float valueLost, bool _forceBreak)
            {
                if (!Instance || !Host || !InLevel || valueLost <= 0 || _forceBreak ||
                    __instance.isIndestructible || __instance.destroyDisable) return true;
                var v = __instance.GetComponent<ValuableObject>();
                if (!v) return true;
                var shield = Instance.State.Effects.FirstOrDefault(e => e.Kind == Product.Foam && e.Valuable == v);
                if (shield == null) return true;
                Instance.State.Effects.Remove(shield);
                Instance.dirty = true;
                Instance.Sound(Cue.Pop, v.transform.position);
                return false;
            }
        }

        static bool Hidden(PlayerAvatar p)
        {
            if (!Instance || Instance.State.Effects.Count == 0 || !p || !Host || !InLevel) return false;
            foreach (var e in Instance.State.Effects)
                if (e.Kind == Product.Smoke && Clock < e.End && (p.transform.position - e.Pos).sqrMagnitude <= 16) return true;
            return false;
        }

        [HarmonyPatch(typeof(EnemyVision), nameof(EnemyVision.VisionTrigger))]
        static class Vision
        {
            [HarmonyPrefix]
            static bool Prefix(EnemyVision __instance, int playerID, PlayerAvatar player)
            {
                if (!Hidden(player)) return true;
                __instance.VisionTriggered[playerID] = false;
                __instance.VisionsTriggered[playerID] = 0;
                return false;
            }
        }

        [HarmonyPatch(typeof(Enemy), nameof(Enemy.SetChaseTarget))]
        static class Chase
        {
            [HarmonyPrefix] static bool Prefix(PlayerAvatar playerAvatar) => !Hidden(playerAvatar);
        }

        void UpdateEffects()
        {
            for (int i = State.Effects.Count - 1; i >= 0; i--)
            {
                var e = State.Effects[i];
                bool remove = e.End > 0 && Clock >= e.End;
                if (e.Kind == Product.Bar)
                {
                    var p = Avatar(e.Target);
                    remove |= !p || p.deadSet || p.isDisabled;
                }
                if (e.Kind == Product.Foam) remove |= !e.Valuable;
                if (remove) { State.Effects.RemoveAt(i); dirty = true; }
            }
            if (!State.Effects.Any(e => e.Kind == Product.Smoke)) return;
            foreach (var parent in EnemyDirector.instance.enemiesSpawned)
            {
                var enemy = parent ? parent.Enemy : null;
                if (!enemy || !Hidden(enemy.TargetPlayerAvatar)) continue;
                if (enemy.CurrentState != EnemyState.Chase && enemy.CurrentState != EnemyState.ChaseSlow &&
                    enemy.CurrentState != EnemyState.ChaseBegin) continue;
                if (enemy.Vision)
                {
                    enemy.Vision.VisionTriggered[enemy.TargetPlayerViewID] = false;
                    enemy.Vision.VisionsTriggered[enemy.TargetPlayerViewID] = 0;
                }
                enemy.CurrentState = enemy.GetComponent<EnemyStateChaseEnd>() ? EnemyState.ChaseEnd : EnemyState.Roaming;
            }
        }

        void ClearEffects()
        {
            foreach (var obj in visuals.Values) if (obj) Destroy(obj);
            visuals.Clear();
        }

        void RenderEffects()
        {
            foreach (var e in State.Effects)
            {
                if (e.End > 0 && Clock >= e.End) continue;
                if (e.Kind == Product.Bar)
                {
                    var me = PlayerAvatar.instance;
                    if (e.Target == Local && me && !me.deadSet && !me.isDisabled && PlayerController.instance)
                        PlayerController.instance.EnergyCurrent = PlayerController.instance.EnergyStart;
                    continue;
                }
                if (!visuals.TryGetValue(e.Id, out var effect) || !effect)
                {
                    Transform parent = null;
                    if (e.Kind == Product.Foam)
                    {
                        if (e.Valuable) parent = e.Valuable.transform;
                        else if (SemiFunc.IsMultiplayer() && PhotonView.Find(e.Target) is PhotonView pv && pv && pv.GetComponent<ValuableObject>()) parent = pv.transform;
                        if (!parent) continue;
                    }
                    visuals[e.Id] = effect = Clouds.Make(e.Kind, e.Pos, parent);
                }
                if (e.Kind == Product.Flare) effect.GetComponent<Light>().intensity = 5.4f + Mathf.Sin(Time.time * 43) * .85f;
            }
            if (visuals.Count == 0) return;
            foreach (int id in visuals.Keys.ToArray())
            {
                if (State.Effects.Any(e => e.Id == id && (e.End == 0 || Clock < e.End))) continue;
                if (visuals[id]) Destroy(visuals[id]);
                visuals.Remove(id);
            }
        }
    }

    internal static class Clouds
    {
        static Material material;
        static Material Mist()
        {
            if (material) return material;
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                {
                    float a = Mathf.Clamp01(1 - new Vector2(x - 31.5f, y - 31.5f).magnitude / 32);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a * a * (3 - 2 * a)));
                }
            tex.Apply();
            material = new Material(Shader.Find("Sprites/Default") ?? Model.Lit) { mainTexture = tex };
            return material;
        }

        /// <summary>Smoke out of a broken machine's teeth. The cabinet sets how thick it is.</summary>
        internal static ParticleSystem Exhaust(Transform parent, Vector3 pos)
        {
            var obj = new GameObject("Exhaust");
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            var particles = obj.AddComponent<ParticleSystem>();
            particles.Stop();
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mist();
            var main = particles.main;
            main.startLifetime = 1.9f;
            main.startSpeed = .22f;
            main.startSize = .34f;
            main.startColor = new Color(.24f, .24f, .26f, .5f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .09f;
            var lift = particles.velocityOverLifetime;
            lift.enabled = true;
            lift.space = ParticleSystemSimulationSpace.World;
            lift.y = .5f;
            particles.Play();
            return particles;
        }

        internal static GameObject Make(Product kind, Vector3 pos, Transform parent)
        {
            var obj = new GameObject(kind + " effect");
            bool smoke = kind == Product.Smoke, foam = kind == Product.Foam;
            obj.transform.position = pos;
            float radius = 3.2f;
            if (foam)
            {
                var body = parent.GetComponent<PhysGrabObject>();
                obj.transform.SetParent(parent, false);
                obj.transform.position = body.centerPoint;
                radius = Mathf.Max(.12f, body.boundingBox.magnitude * .41f);
            }
            if (kind == Product.Flare)
            {
                var light = obj.AddComponent<Light>();
                light.color = new Color(1, .17f, .035f);
                light.range = 12;
                Model.Node("Flare", obj.transform, Vector3.zero).localRotation = Quaternion.Euler(90, 0, 0);
                Sfx.Loop(obj, Cue.Fizz, .37f);
            }
            var particles = obj.AddComponent<ParticleSystem>();
            particles.Stop();
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mist();
            var main = particles.main;
            main.startLifetime = smoke ? 2 : 1;
            main.startSpeed = smoke ? .21f : foam ? .04f : .55f;
            main.startSize = smoke ? 3.6f : foam ? radius * .46f : .45f;
            main.startColor = smoke ? new Color(.59f, .61f, .63f, .55f) : foam ? new Color(.72f, 1, 1, .48f) : new Color(1, .42f, .17f, .58f);
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = smoke || foam ? radius : .05f;
            var emission = particles.emission;
            emission.rateOverTime = smoke ? 62 : 34;
            var lift = particles.velocityOverLifetime;
            lift.enabled = true;
            lift.y = foam ? 0 : smoke ? .4f : 1;
            particles.Play();
            if (smoke) particles.Emit(95);
            return obj;
        }
    }
}
