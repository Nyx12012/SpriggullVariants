using System;
using System.Collections.Generic;
using Alta.Console;
using Alta.Networking;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SpriggullVariants.Mod), "SpriggullVariants", SpriggullVariants.Mod.Version, "Shadow")]
[assembly: MelonGame("Alta", "A Township Tale")]

namespace SpriggullVariants
{
    public class Mod : MelonMod
    {
        public const string Version = "0.1.1";
        internal static MelonLogger.Instance Log;
        internal static bool IsServer;
        static readonly HashSet<string> said = new HashSet<string>();

        public override void OnInitializeMelon()
        {
            Log = LoggerInstance;
            IsServer = ApplicationManager.IsHeadless || CommandLineArguments.Contains(CommandLineArguments.StartServerArgument);
            Settings.Load();
            Log.Msg("SpriggullVariants " + Version + " loaded on the " + (IsServer ? "server" : "client") + ".");
        }

        internal static void ServerReady()
        {
            CommandService.CommandCollection.Collect(typeof(Mod).Assembly);
            Spawns.Apply();
            Log.Msg("server ready: " + Prefabs.Report + "; mode " + Settings.ModeNow() + ", share " + Spawns.Share().ToString("0.###") + ".");
        }

        internal static void Once(string line)
        {
            if (said.Add(line)) Log.Error(line);
        }
    }

    [Module("spriggullvariants", "SpriggullVariants")]
    public static class Commands
    {
        [Command("status", "What SpriggullVariants is doing")]
        public static string Status()
        {
            List<string> counts = new List<string>();
            foreach (Variant v in Variants.All) counts.Add(v.Key + " " + v.Spawned + " (natural " + v.Natural + (v.WouldBe > 0 ? ", would be " + v.WouldBe : "") + ")");
            return "SpriggullVariants " + Mod.Version + ": " + Prefabs.Report + "; " + Spawns.Report + "; natural native spriggulls " + Spawns.SeenNative + ", natural variants " + Spawns.Natural + ", count rolls " + Spawns.CountRolls + "; spawned " + string.Join(", ", counts.ToArray()) + "; drops " + Drops.Report;
        }

        [Command("list", "Every variant with its number, switch, weight and drops")]
        public static string List()
        {
            List<string> rows = new List<string>();
            for (int i = 0; i < Variants.All.Length; i++)
            {
                Variant v = Variants.All[i];
                VariantSettings s = Settings.Of[i];
                rows.Add(v.Number + " " + v.Title + (v.Registered ? "" : " (NOT registered)") + ": " + (s.Enabled.Value ? "on" : "off") + ", weight " + s.Weight.Value + ", drops " + s.FeatherRolls.Value + "x " + v.Body + " " + s.BodyFeatherChance.Value + " / " + v.Patch + " " + s.PatchFeatherChance.Value);
            }
            return string.Join("\n", rows.ToArray());
        }

        [Command("mode", "Set the mode: count, live or off")]
        public static string Mode(string mode)
        {
            string m = (mode ?? "").Trim().ToLowerInvariant();
            if (m != "count" && m != "live" && m != "off") return "mode must be count, live or off";
            Settings.Mode.Value = m;
            Settings.Save();
            Spawns.Apply();
            return "mode " + m + ": " + Spawns.Report;
        }

        [Command("share", "Set the share of natural spriggulls that hatch as variants, 0 to 1")]
        public static string Share(float share)
        {
            Settings.SpawnShare.Value = Mathf.Clamp01(share);
            Settings.Save();
            Spawns.Apply();
            return "share " + Spawns.Share().ToString("0.###") + ": " + Spawns.Report;
        }

        [Command("table", "The populations that hatch spriggulls")]
        public static string Table()
        {
            return Spawns.Describe();
        }

        [Command("kill", "Kill one spriggull, native or variant, by entity id; it drops as if hunted")]
        public static string Kill(int id)
        {
            foreach (HealthObject h in UnityEngine.Object.FindObjectsOfType<HealthObject>())
            {
                NetworkEntity root = h.Entity != null ? h.Entity.PrefabRoot : null;
                if (root == null || root.Prefab == null || root.Identifier.ToString() != id.ToString()) continue;
                uint hash = root.Prefab.Hash;
                if (hash != Variants.Native && Variants.ByNumber(hash) == null) return id + " is " + root.Prefab.name + ", not a spriggull";
                if (h.Health <= 0f) return id + " is already dead";
                h.ReceiveDamage(Mathf.Max(h.Health, h.MaxHealth) * 10f + 100f, 0f, null);
                return "killed " + root.Prefab.name + " " + id + " (health now " + h.Health + ")";
            }
            return "no spriggull with id " + id;
        }

        [Command("roll", "Roll each spriggull population this many times and count what hatches")]
        public static string Roll(int times)
        {
            return Spawns.Roll(Math.Min(times, 100000));
        }
    }
}
