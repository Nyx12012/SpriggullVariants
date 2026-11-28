using System;
using System.Collections.Generic;
using System.Reflection;
using Alta.Networking;
using HarmonyLib;
using UnityEngine;

namespace SpriggullVariants
{
    internal static class Prefabs
    {
        const BindingFlags Inst = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const BindingFlags Stat = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

        internal static bool Done;
        internal static string Report = "not registered";
        internal static int Registered;
        static bool busy, waitLogged;
        static GameObject holder;

        internal static void Register(string seam)
        {
            if (Done || busy) return;
            busy = true;
            try
            {
                MethodInfo addToMap = typeof(PrefabManager).GetMethod("AddToPrefabMap", Stat);
                FieldInfo prefabHash = typeof(NetworkPrefab).GetField("hash", Inst);
                FieldInfo spawnable = typeof(NetworkPrefab).GetField("canBeSpawnedThroughCommand", Inst);
                if (addToMap == null || prefabHash == null)
                {
                    Done = true;
                    Report = "a game seam moved (AddToPrefabMap or NetworkPrefab.hash)";
                    Mod.Log.Error(Report + "; no variants registered");
                    return;
                }
                PrefabManager.PrepareSpawnSetups();
                NetworkPrefab source = PrefabManager.GetPrefab(Variants.Native);
                if (source == null)
                {
                    if (!waitLogged) Mod.Log.Msg("prefab " + Variants.Native + " not loaded yet (" + seam + "); retrying");
                    waitLogged = true;
                    return;
                }
                Done = true;
                if (source.name != Variants.NativeName)
                {
                    Report = "prefab " + Variants.Native + " is " + source.name + " here, not " + Variants.NativeName;
                    Mod.Log.Error(Report + "; no variants registered");
                    return;
                }

                holder = new GameObject("SpriggullVariants Templates");
                holder.SetActive(false);
                UnityEngine.Object.DontDestroyOnLoad(holder);

                List<string> refused = new List<string>();
                for (int i = 0; i < Variants.All.Length; i++)
                {
                    Variant v = Variants.All[i];
                    string why;
                    try { why = Build(v, i, source, addToMap, prefabHash, spawnable); }
                    catch (Exception e) { why = "threw " + e; }
                    if (why == null) Registered++;
                    else
                    {
                        refused.Add(v.Title + ": " + why);
                        Mod.Log.Error(v.Title + " refused: " + why);
                    }
                }
                Report = Registered + "/" + Variants.All.Length + " variants registered via " + seam + " (" + Variants.All[0].Number + "-" + Variants.All[Variants.All.Length - 1].Number + ")";
                if (refused.Count > 0) Report += "; refused " + string.Join("; ", refused.ToArray());
                Mod.Log.Msg(Report);
                Mod.Log.Msg("drops: " + Drops.Report);
                if (!Mod.IsServer) Mod.Log.Msg("looks: " + Looks.Report);
                Looks.Forget();
            }
            catch (Exception e)
            {
                Done = true;
                Report = "registration failed: " + e.Message;
                Mod.Log.Error("registration failed: " + e);
            }
            finally
            {
                busy = false;
            }
        }

        static string Build(Variant v, int index, NetworkPrefab source, MethodInfo addToMap, FieldInfo prefabHash, FieldInfo spawnable)
        {
            NetworkPrefab taken = PrefabManager.GetPrefab(v.Number);
            if (taken != null) return "prefab " + v.Number + " is already " + taken.name;

            GameObject copy = UnityEngine.Object.Instantiate(source.gameObject, holder.transform);
            copy.name = v.Title;
            NetworkPrefab np = copy.GetComponent<NetworkPrefab>();
            prefabHash.SetValue(np, (int)v.Number);
            if (spawnable != null) spawnable.SetValue(np, true);

            Drops.Apply(copy, v, index);
            if (!Mod.IsServer) Looks.Apply(copy, v);

            addToMap.Invoke(null, new object[] { new NetworkPrefab[] { np } });
            if (!ReferenceEquals(PrefabManager.GetPrefab(v.Number), np)) return "the prefab map did not take it";
            v.Registered = true;
            return null;
        }
    }

    [HarmonyPatch(typeof(PrefabManager), "PrepareSpawnSetups")]
    static class PrefabSeam
    {
        [HarmonyPriority(Priority.First)]
        static void Postfix()
        {
            try { Prefabs.Register("PrepareSpawnSetups"); }
            catch (Exception e) { Mod.Log.Error("prefab seam: " + e.Message); }
        }
    }

    [HarmonyPatch(typeof(NetworkScene), "FirstInitialize", new Type[] { typeof(bool) })]
    static class SceneSeam
    {
        static bool once;

        [HarmonyPriority(Priority.First)]
        static void Postfix(bool isServer)
        {
            try
            {
                Prefabs.Register("FirstInitialize");
                if (!isServer || once || !Mod.IsServer) return;
                once = true;
                Mod.ServerReady();
            }
            catch (Exception e) { Mod.Log.Error("scene seam: " + e); }
        }
    }
}
