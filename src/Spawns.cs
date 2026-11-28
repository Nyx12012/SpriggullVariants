using System;
using System.Collections.Generic;
using System.Reflection;
using Alta;
using Alta.Caves;
using Alta.Networking;
using Alta.Populations;
using HarmonyLib;
using UnityEngine;

namespace SpriggullVariants
{
    internal static class Spawns
    {
        const BindingFlags Inst = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        internal static string Report = "not applied";
        internal static float ShareMultiplier = 1f;
        internal static int SeenNative, CountRolls, Natural;
        internal static bool Simulating;
        static readonly List<PopulationDefinition> defs = new List<PopulationDefinition>();
        static readonly List<string> sources = new List<string>();
        static bool scanned;
        static readonly System.Random Rng = new System.Random();

        internal static float Share()
        {
            return Mathf.Clamp01(Settings.SpawnShare.Value * ShareMultiplier);
        }

        static void Scan()
        {
            if (scanned) return;
            scanned = true;
            FieldInfo dist = typeof(PopulationDefinition).GetField("distribution", Inst);
            FieldInfo hashes = typeof(PopulationDefinition).GetField("prefabHashes", Inst);
            FieldInfo fest = typeof(PopulationDefinition).GetField("festiveGroups", Inst);
            foreach (PopulationDefinition d in HashedGeneralValue<PopulationDefinition>.All)
            {
                if (d == null) continue;
                List<string> how = new List<string>();
                uint[] hs = hashes != null ? hashes.GetValue(d) as uint[] : null;
                if (hs != null && Array.IndexOf(hs, Variants.Native) >= 0) how.Add("prefabs " + Join(hs));
                Array groups = fest != null ? fest.GetValue(d) as Array : null;
                if (groups != null)
                    foreach (object g in groups)
                    {
                        if (g == null) continue;
                        FieldInfo gh = g.GetType().GetField("prefabHashes", Inst);
                        uint[] ghs = gh != null ? gh.GetValue(g) as uint[] : null;
                        if (ghs != null && Array.IndexOf(ghs, Variants.Native) >= 0) how.Add("festive prefabs " + Join(ghs));
                    }
                Distribution table = dist != null ? dist.GetValue(d) as Distribution : null;
                if (table != null && Holds(table, 0)) how.Add("table " + table.name);
                if (how.Count == 0) continue;
                defs.Add(d);
                sources.Add(d.name + " " + d.Hash + " (" + string.Join(", ", how.ToArray()) + ")");
            }
        }

        static string Join(uint[] hs)
        {
            string[] s = new string[hs.Length];
            for (int i = 0; i < hs.Length; i++) s[i] = hs[i].ToString();
            return "[" + string.Join(" ", s) + "]";
        }

        static bool Holds(Distribution d, int depth)
        {
            if (depth > 6 || !Tables.Ready()) return false;
            foreach (Distribution.Item i in Tables.Items(d))
            {
                UnityEngine.Object t = Tables.Topic(i);
                NetworkPrefab np = t as NetworkPrefab;
                if (np != null && np.Hash == Variants.Native) return true;
                Distribution inner = t as Distribution;
                if (inner != null && Holds(inner, depth + 1)) return true;
            }
            return false;
        }

        internal static void Apply()
        {
            Scan();
            List<string> on = new List<string>();
            for (int i = 0; i < Variants.All.Length; i++)
                if (Variants.All[i].Registered && Settings.Of[i].Enabled.Value && Settings.Of[i].Weight.Value > 0f) on.Add(Variants.All[i].Key);
            string mode = Settings.ModeNow();
            Report = "mode " + mode + (Settings.Enabled.Value ? "" : " (disabled)") + ", share " + Share().ToString("0.###") + ", variants on: " + (on.Count > 0 ? string.Join(" ", on.ToArray()) : "none") + "; " + defs.Count + " spriggull populations: " + (sources.Count > 0 ? string.Join("; ", sources.ToArray()) : "none found, so no natural variants");
            Mod.Log.Msg("spawns: " + Report);
        }

        static uint Pick()
        {
            if (!Settings.Enabled.Value || Rng.NextDouble() >= Share()) return 0;
            float total = 0f;
            for (int i = 0; i < Variants.All.Length; i++)
                if (Variants.All[i].Registered && Settings.Of[i].Enabled.Value && Settings.Of[i].Weight.Value > 0f) total += Settings.Of[i].Weight.Value;
            if (total <= 0f) return 0;
            double r = Rng.NextDouble() * total;
            uint last = 0;
            for (int i = 0; i < Variants.All.Length; i++)
            {
                if (!Variants.All[i].Registered || !Settings.Of[i].Enabled.Value || Settings.Of[i].Weight.Value <= 0f) continue;
                last = Variants.All[i].Number;
                r -= Settings.Of[i].Weight.Value;
                if (r < 0) return last;
            }
            return last;
        }

        internal static void Rolled(PopulationDefinition def, ref uint result)
        {
            if (result != Variants.Native) return;
            string mode = Settings.ModeNow();
            if (mode == "off")
            {
                if (!Simulating) SeenNative++;
                return;
            }
            uint pick = Pick();
            Variant v = Variants.ByNumber(pick);
            if (mode == "live")
            {
                if (v == null) { if (!Simulating) SeenNative++; return; }
                result = pick;
                if (Simulating) return;
                Natural++;
                v.Natural++;
                if (Settings.Log.Value) Mod.Log.Msg("population " + (def != null ? def.name : "?") + " hatches " + v.Title);
                return;
            }
            if (Simulating) return;
            SeenNative++;
            CountRolls++;
            if (v == null) return;
            v.WouldBe++;
            if (Settings.Log.Value) Mod.Log.Msg("count: population " + (def != null ? def.name : "?") + " would have hatched " + v.Title + " (Mode = count, nothing changed)");
        }

        internal static string Describe()
        {
            Scan();
            return defs.Count + " spriggull populations:\n" + string.Join("\n", sources.ToArray());
        }

        internal static string Roll(int n)
        {
            Scan();
            if (defs.Count == 0) return "no spriggull populations found";
            if (n <= 0) n = 1000;
            List<string> rows = new List<string>();
            Simulating = true;
            try
            {
                foreach (PopulationDefinition d in defs)
                {
                    Dictionary<uint, int> got = new Dictionary<uint, int>();
                    for (int k = 0; k < n; k++)
                    {
                        uint h;
                        try { h = d.GetRandom(SpawnData.Default); }
                        catch (Exception) { h = 0; }
                        int c;
                        got.TryGetValue(h, out c);
                        got[h] = c + 1;
                    }
                    List<string> parts = new List<string>();
                    foreach (KeyValuePair<uint, int> kv in got)
                    {
                        NetworkPrefab np = kv.Key != 0 ? PrefabManager.GetPrefab(kv.Key) : null;
                        parts.Add((np != null ? np.name : "nothing") + " " + kv.Key + " " + kv.Value);
                    }
                    parts.Sort();
                    rows.Add(n + " rolls of " + d.name + ": " + string.Join(", ", parts.ToArray()));
                }
            }
            finally
            {
                Simulating = false;
            }
            return string.Join("\n", rows.ToArray());
        }

        internal static void Spawned(uint prefabHash, NetworkEntity made)
        {
            if (made == null) return;
            Variant v = Variants.ByNumber(prefabHash);
            if (v == null) return;
            v.Spawned++;
            if (Settings.Log.Value) Mod.Log.Msg("spawned " + v.Title + " " + made.Identifier);
        }
    }

    [HarmonyPatch(typeof(PopulationDefinition), "GetRandom", new Type[] { typeof(SpawnData) })]
    static class PopulationSeam
    {
        static void Postfix(PopulationDefinition __instance, ref uint __result)
        {
            if (!Mod.IsServer || !Prefabs.Done) return;
            try { Spawns.Rolled(__instance, ref __result); }
            catch (Exception e) { Mod.Once("population roll: " + e.Message); }
        }
    }

    [HarmonyPatch(typeof(SpawnManager), "SpawnLocal")]
    static class SpawnSeam
    {
        static void Postfix(uint prefabHash, NetworkEntity __result)
        {
            if (!Mod.IsServer || !NetworkSceneManager.IsServer) return;
            try { Spawns.Spawned(prefabHash, __result); }
            catch (Exception e) { Mod.Once("spawn count: " + e.Message); }
        }
    }

    public static class SpriggullVariantsApi
    {
        public static float ShareMultiplier { get { return Spawns.ShareMultiplier; } }

        public static void SetShareMultiplier(float multiplier)
        {
            Spawns.ShareMultiplier = Mathf.Max(0f, multiplier);
            if (Mod.IsServer && Prefabs.Done) Spawns.Apply();
        }
    }
}
