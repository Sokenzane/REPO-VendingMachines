using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace VendingMachines
{
    internal sealed class Cabinet : MonoBehaviour
    {
        internal int Index;
        internal BoxCollider Mouth;
        BoxCollider shell;
        readonly Transform[] coils = new Transform[5], keys = new Transform[5], stock = new Transform[5];
        readonly Material[] lights = new Material[5];
        readonly List<Material> owned = new List<Material>();
        Transform rig, flap, lever;
        Light lamp;
        Material header;
        AudioSource hum;
        ParticleSystem exhaust;
        TextMeshPro display;
        float shakeUntil;
        internal static float X(int i) => (2 - i) * .172f;
        static Vector3 Key(int i) => new Vector3(X(i), 1.254f, .444f);
        static readonly Vector3 Handle = new Vector3(-.306f, .78f, .469f);

        internal static Cabinet Create(int index, Machine m)
        {
            var c = new GameObject("CHOMP-O!").AddComponent<Cabinet>();
            c.Index = index;
            c.transform.SetPositionAndRotation(m.Pos, m.Rotation);
            try { c.Build(); }
            catch { Destroy(c.gameObject); throw; }
            return c;
        }

        internal static TextMeshPro Label(Transform parent, Vector3 position, float width, float height, Color ink)
        {
            var go = new GameObject("Print", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * .01f;
            var text = go.AddComponent<TextMeshPro>();
            if (!text.font)
            {
                var sample = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(f => f && f.material);
                if (sample) text.font = sample;
            }
            text.rectTransform.sizeDelta = new Vector2(width, height) * 100;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 6;
            text.fontSizeMax = 44;
            text.color = ink;
            text.fontStyle = FontStyles.Bold;
            text.text = "";
            return text;
        }

        Material Own(Transform t)
        {
            var mat = t.GetComponent<Renderer>().material;
            owned.Add(mat);
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap", mat.mainTexture);
            return mat;
        }

        BoxCollider Box(Vector3 center, Vector3 size)
        {
            var c = gameObject.AddComponent<BoxCollider>();
            c.center = center;
            c.size = size;
            return c;
        }

        void Build()
        {
            rig = Model.Node("Rig", transform, Vector3.zero);
            Model.Node("Body", rig, Vector3.zero);
            var glass = Own(Model.Node("Glass", rig, new Vector3(0, 1.49f, .395f)));
            glass.SetFloat("_Mode", 2);
            glass.SetInt("_SrcBlend", 5);
            glass.SetInt("_DstBlend", 10);
            glass.SetInt("_ZWrite", 0);
            glass.EnableKeyword("_ALPHABLEND_ON");
            glass.renderQueue = 3000;
            glass.color = new Color(.65f, .85f, 1, .14f);
            header = Own(Model.Node("Header", rig, new Vector3(0, 1.79f, .418f)));
            var face = Own(Model.Node("Screen", rig, new Vector3(-.297f, 1.049f, .422f)));
            face.color = Color.black;
            face.SetColor("_EmissionColor", new Color(.02f, .08f, .1f));
            display = Label(rig, new Vector3(-.297f, 1.049f, .427f), .206f, .136f, new Color(.55f, 1, .84f));
            flap = Model.Node("Flap", rig, new Vector3(.157f, 1.126f, .37f));
            lever = Model.Node("Lever", rig, Handle);
            for (int i = 0; i < 5; i++)
            {
                coils[i] = Model.Node("Coil" + i, rig, new Vector3(X(i), 1.407f, -.115f));
                keys[i] = Model.Node("Button" + i, rig, Key(i));
                lights[i] = Own(keys[i]);
                Box(Key(i), new Vector3(.13f, .095f, .035f));
            }
            Box(Handle, new Vector3(.17f, .13f, .12f));
            shell = Box(new Vector3(0, 1.223f, 0), new Vector3(1, 1.354f, .8f));
            Box(new Vector3(0, .13f, 0), new Vector3(1, .26f, .8f));
            Box(new Vector3(0, .405f, -.14f), new Vector3(1, .29f, .52f));
            foreach (int side in new[] { -1, 1 }) Box(new Vector3(.46f * side, .405f, .26f), new Vector3(.08f, .29f, .28f));
            Box(new Vector3(0, .283f, .389f), new Vector3(.84f, .046f, .022f));
            Mouth = Box(new Vector3(.157f, 1.026f, .468f), new Vector3(.46f, .12f, .18f));
            Mouth.isTrigger = true;
            var carve = gameObject.AddComponent<NavMeshObstacle>();
            carve.shape = NavMeshObstacleShape.Box;
            carve.center = Vector3.up * .95f;
            carve.size = new Vector3(1.03f, 1.9f, .89f);
            carve.carving = true;
            lamp = Model.Node("Glow", rig, new Vector3(0, 1.32f, .64f)).gameObject.AddComponent<Light>();
            lamp.color = new Color(.41f, .84f, 1);
            lamp.range = 2.4f;
            hum = Sfx.Loop(gameObject, Cue.Hum, .12f);
        }

        void OnDestroy() { foreach (var m in owned) if (m) Destroy(m); }
        void OnCollisionEnter(Collision hit)
        {
            if (!Manager.Instance || !Manager.Host || !hit.rigidbody) return;
            var body = hit.rigidbody.GetComponent<PhysGrabObject>();
            if (!body || body.isEnemy || body.isCart) return;
            bool hard = hit.relativeVelocity.sqrMagnitude >= 9 || hit.impulse.magnitude >= 5;
            if (hard && (!body.grabbed || body.isPlayer || body.GetComponent<ItemMelee>()))
                Manager.Instance.Thump(Index);
        }

        internal int Aim(Vector3 point)
        {
            var m = Manager.Instance.State.Machines[Index];
            if (m.Phase == Phase.Jammed) return Manager.Knock;
            if (m.Phase != Phase.Ready) return -1;
            var p = transform.InverseTransformPoint(point);
            if (p.z < .39f) return -1;
            if ((p - Handle).sqrMagnitude < .012f) return Manager.Return;
            for (int i = 0; i < 5; i++) if (Mathf.Abs(p.x - X(i)) < .079f && Mathf.Abs(p.y - 1.254f) < .068f) return i;
            return -1;
        }

        internal bool Reachable(Vector3 eye, int action)
        {
            var target = transform.TransformPoint(action < 5 ? Key(action) : action == Manager.Return ? Handle :
                new Vector3(0, 1.1f, 0));
            if (action == Manager.Knock) target = shell.ClosestPoint(eye);
            else if (transform.InverseTransformPoint(eye).z < .4f) return false;
            return Vector3.Distance(eye, target) <= 2.06f &&
                (!Physics.Linecast(eye, target, out var hit, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore) ||
                 hit.collider.gameObject == gameObject);
        }

        internal void Shake() => shakeUntil = Time.time + .28f;
        internal void Gulp(PhysGrabObject body) => StartCoroutine(Swallow(body));

        IEnumerator Swallow(PhysGrabObject body)
        {
            var copy = new GameObject("Intake visual").transform;
            copy.SetParent(transform, false);
            copy.position = body.centerPoint;
            foreach (var r in body.GetComponentsInChildren<MeshRenderer>())
            {
                var mesh = r.GetComponent<MeshFilter>();
                if (!r.enabled || !mesh || !mesh.sharedMesh) continue;
                var t = new GameObject("Piece").transform;
                t.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                t.localScale = r.transform.lossyScale;
                t.SetParent(copy, true);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
            }
            var start = copy.localPosition;
            var lip = new Vector3(.157f, 1.026f, .55f);
            float scale = Mathf.Min(.55f, .09f / Mathf.Max(.1f, body.boundingBox.magnitude));
            for (float t = 0; t < 1; t += Time.deltaTime / .55f)
            {
                float a = Mathf.SmoothStep(0, 1, t / .62f), b = Mathf.SmoothStep(0, 1, (t - .62f) / .38f);
                copy.localScale = Vector3.one * Mathf.Lerp(1, scale, a) * (1 - b);
                copy.localPosition = Vector3.Lerp(start, lip, a) - Vector3.forward * (.35f * b);
                yield return null;
            }
            Destroy(copy.gameObject);
        }

        internal static string Offer(Machine m, int i) => m.Stock[i] < 0 ? Lang.Sold : Lang.Name((Product)m.Stock[i]) + " $" + m.Prices[i];

        internal void Draw(Machine m, int hover)
        {
            float t = m.Age;
            bool jam = m.Phase == Phase.Jammed, choking = m.Phase == Phase.Choking, dead = m.Phase == Phase.Broken;
            float cough = choking ? .02f * Mathf.Exp(-6 * (t % .42f)) : 0; // in time with Cue.Cough
            rig.localPosition = Vector3.right * ((Mathf.Max(0, shakeUntil - Time.time) * .064f + cough) * Mathf.Sin(Time.time * 92));
            lamp.intensity = dead ? Mathf.PerlinNoise(Time.time * 4, Index * 7.3f) > .74f ? .22f : 0 :
                (jam || choking) && Mathf.Sin(Time.time * 23) < 0 ? .08f : .85f;
            header.SetColor("_EmissionColor", new Color(.5f, .77f, 1) * Mathf.Clamp01(dead || choking ? lamp.intensity : 1));
            hum.mute = dead;
            if (choking || dead)
            {
                if (!exhaust) exhaust = Clouds.Exhaust(transform, new Vector3(.157f, 1.06f, .5f));
                var emission = exhaust.emission;
                emission.rateOverTime = choking ? 34 : 5;
            }
            else if (exhaust) { Destroy(exhaust.gameObject); exhaust = null; }
            float open = m.Phase == Phase.Eating ? Mathf.Clamp01(Mathf.Min(t, .76f - t) * 6) : 0;
            flap.localRotation = Quaternion.Euler(82 * open, 0, 0);
            lever.localRotation = Quaternion.Euler(m.Phase == Phase.Returning ? -30 * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .66f)) : 0, 0, 0);
            for (int i = 0; i < 5; i++)
            {
                bool active = m.Slot == i;
                float turn = !active ? 0 : m.Phase switch
                {
                    Phase.Turning => .5f * Mathf.Clamp01(t / .46f),
                    Phase.Jammed => .5f,
                    Phase.Falling => .5f + .5f * Mathf.Clamp01(t / .25f),
                    Phase.Choking => 1,
                    _ => 0
                };
                coils[i].localRotation = Quaternion.Euler(0, 0, -360 * turn);
                keys[i].localPosition = Key(i) - Vector3.forward * (turn > 0 && turn < .18f ? .001f : 0);
                lights[i].SetColor("_EmissionColor", dead ? Color.black : hover == i ? Color.yellow * 2 : m.Stock[i] < 0 ? Color.red * .45f : Color.cyan * .32f);
                string name = m.Stock[i] < 0 ? null : ((Product)m.Stock[i]).ToString();
                if (stock[i] && stock[i].name != name) { Destroy(stock[i].gameObject); stock[i] = null; }
                if (name == null) continue;
                if (!stock[i]) stock[i] = Model.Node(name, rig, Vector3.zero);
                float fall = active && m.Phase == Phase.Falling ? Mathf.Clamp01((t - .25f) / .48f) : active && choking ? 1 : 0;
                stock[i].localPosition = new Vector3(X(i), Mathf.Lerp(1.333f, .275f, fall * fall) + Model.Size((Product)m.Stock[i]).y / 2, .126f + .134f * turn);
            }
            string text = m.Phase switch
            {
                Phase.Jammed => Lang.T("JAMMED", "BLOQUÉ"),
                Phase.Refused => Lang.T("KEEP IT. THE TAXMAN NEEDS IT.", "GARDE ÇA. LE FISC EN A BESOIN."),
                Phase.Short => Lang.T("MORE LOOT", "CRÉDIT INSUFFISANT"),
                Phase.Fault => Lang.T("ERROR. CREDIT RESTORED", "ERREUR. CRÉDIT RESTITUÉ"),
                Phase.Choking => Lang.T("KOFF! KOFF!", "KOF ! KOF !"),
                Phase.Broken => Lang.T("OUT OF ORDER", "EN PANNE"),
                Phase.Returning => Lang.T("PRINTING", "IMPRESSION"),
                _ => hover >= 0 && hover < 5 ? Offer(m, hover) : hover == Manager.Return ? Lang.Refund :
                    m.Empty ? Lang.Sold : Lang.T("CREDIT", "CRÉDIT")
            };
            if (m.Phase != Phase.Refused && !dead) text += "\n$" + m.Credit;
            if (m.Phase == Phase.Ready && (hover == Manager.Return || hover >= 0 && hover < 5 && m.Stock[hover] >= 0))
            {
                int risk = Manager.Instance.Odds(m, hover).risk;
                if (risk > 0) text += "\n" + Lang.T($"RISK {risk}%", $"RISQUE {risk} %");
            }
            if (display.text != text) display.text = text;
        }
    }
}
