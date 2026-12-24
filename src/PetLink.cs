using System;
using BepInEx.Bootstrap;
using UnityEngine;

namespace VendingMachines
{
    /// <summary>
    /// Optional link to the Company Pet mod, through its public CompanyPetApi class. Machines sell kibble while the crew
    /// has a dog. Without that mod nothing changes.
    /// </summary>
    internal static class PetLink
    {
        internal const string Guid = "Sokenzane.CompanyPet";
        static bool resolved;
        static Func<bool> hasPet;
        static Func<int> food, bag;
        static Func<string> name;
        static Func<Vector3, int, bool> feed;
        static Action<Transform> build;

        static bool Present { get { Resolve(); return build != null; } }
        /// <summary>A dog that can eat, even one that starved and switched off.</summary>
        internal static bool HasPet { get { try { return Present && hasPet(); } catch { return false; } } }
        /// <summary>0 to 100, -1 without a dog.</summary>
        internal static int Food { get { try { return Present ? food() : -1; } catch { return -1; } } }
        internal static string Name { get { try { return Present ? Hud.Plain(name()) : ""; } catch { return ""; } } }

        /// <summary>Host: false when the dog is too far away or full.</summary>
        internal static bool Feed(Vector3 at) { try { return Present && feed(at, bag()); } catch { return false; } }

        /// <summary>The bag, 30 cm high, its foot at the origin.</summary>
        internal static bool Build(Transform parent)
        {
            if (!Present) return false;
            try { build(parent); return true; } catch (Exception e) { Plugin.Log.LogWarning(e.Message); return false; }
        }

        static void Resolve()
        {
            if (resolved) return;
            resolved = true;
            try
            {
                if (!Chainloader.PluginInfos.TryGetValue(Guid, out var info) || !info.Instance) return;
                var api = info.Instance.GetType().Assembly.GetType("CompanyPet.CompanyPetApi");
                if (api == null) return;
                T Get<T>(string property) where T : Delegate => (T)Delegate.CreateDelegate(typeof(T), api.GetProperty(property).GetGetMethod());
                T Call<T>(string method) where T : Delegate => (T)Delegate.CreateDelegate(typeof(T), api.GetMethod(method));
                hasPet = Get<Func<bool>>("CanEat");
                food = Get<Func<int>>("Food");
                bag = Get<Func<int>>("BagFood");
                name = Get<Func<string>>("Name");
                feed = Call<Func<Vector3, int, bool>>("FeedAt");
                build = Call<Action<Transform>>("BuildBag");
                Plugin.Log.LogInfo("Company Pet found: machines sell kibble while the crew has a dog.");
            }
            catch (Exception e)
            {
                build = null;
                Plugin.Log.LogWarning("Could not link to Company Pet, no kibble in the machines: " + e.Message);
            }
        }
    }
}
