using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Alta.Caves;
using Alta.Networking;
using UnityEngine;

namespace SpriggullVariants
{
    internal static class Tables
    {
        const BindingFlags Inst = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static FieldInfo items, nullChance, topic, baseValue, noAttributeValue, multipliers, hash;

        internal static bool Ready()
        {
            if (items != null) return true;
            Type generic = typeof(Distribution).BaseType;
            Type item = typeof(Distribution.Item).BaseType;
            if (generic == null || item == null) return false;
            items = generic.GetField("items", Inst);
            nullChance = generic.GetField("nullChance", Inst);
            topic = item.GetField("topic", Inst);
            baseValue = item.GetField("baseValue", Inst);
            noAttributeValue = item.GetField("noAttributeValue", Inst);
            multipliers = item.GetField("multipliers", Inst);
            hash = typeof(Alta.HashedGeneralValue).GetField("hash", Inst);
            if (items != null && nullChance != null && topic != null && baseValue != null && noAttributeValue != null && multipliers != null && hash != null) return true;
            items = null;
            return false;
        }

        internal static List<Distribution.Item> Items(Distribution d)
        {
            return (List<Distribution.Item>)items.GetValue(d);
        }

        internal static UnityEngine.Object Topic(Distribution.Item i) { return (UnityEngine.Object)topic.GetValue(i); }
        internal static void SetTopic(Distribution.Item i, UnityEngine.Object t) { topic.SetValue(i, t); }
        internal static float Weight(Distribution.Item i) { return (float)noAttributeValue.GetValue(i); }
        internal static float NullChance(Distribution d) { return (float)nullChance.GetValue(d); }

        internal static Distribution.Item NewItem(UnityEngine.Object t, float weight, object curves)
        {
            Distribution.Item i = new Distribution.Item();
            topic.SetValue(i, t);
            baseValue.SetValue(i, weight);
            noAttributeValue.SetValue(i, weight);
            multipliers.SetValue(i, curves ?? Array.CreateInstance(multipliers.FieldType.GetElementType(), 0));
            return i;
        }

        internal static void SetWeight(Distribution.Item i, float weight)
        {
            baseValue.SetValue(i, weight);
            noAttributeValue.SetValue(i, weight);
        }

        internal static object NoCurves()
        {
            return Array.CreateInstance(multipliers.FieldType.GetElementType(), 0);
        }

        internal static Distribution NewTable(string name, Distribution copyOf)
        {
            Distribution d = copyOf != null ? UnityEngine.Object.Instantiate(copyOf) : ScriptableObject.CreateInstance<Distribution>();
            d.name = name;
            d.hideFlags = HideFlags.DontUnloadUnusedAsset;
            hash.SetValue(d, 0);
            nullChance.SetValue(d, 0f);
            Items(d).Clear();
            return d;
        }

        internal static string NameOf(UnityEngine.Object o)
        {
            if (o == null) return "nothing";
            NetworkPrefab np = o as NetworkPrefab;
            if (np != null) return np.name + " " + np.Hash;
            return o.name;
        }
    }

    internal static class Drops
    {
        internal static string Report = "not set";
        static readonly List<string> lines = new List<string>();

        internal static void Apply(GameObject copy, Variant v, int index)
        {
            if (!Tables.Ready())
            {
                Report = "the Distribution fields moved; variants drop like the native bird";
                return;
            }
            VariantSettings s = Settings.Of[index];
            NetworkPrefab body = PrefabManager.GetPrefab(Variants.FeatherOf(v.Body));
            NetworkPrefab patch = PrefabManager.GetPrefab(Variants.FeatherOf(v.Patch));
            if (body == null || patch == null)
            {
                lines.Add(v.Key + ": feather prefab missing");
                Report = string.Join(", ", lines.ToArray());
                return;
            }
            bool feather = false, drumstick = false;
            foreach (MultiSpawner ms in copy.GetComponentsInChildren<MultiSpawner>(true))
            {
                List<Distribution> ds = ms.Distributions;
                List<int> count = ms.Count;
                int offset = ms.Prefabs.Count;
                for (int j = 0; j < ds.Count; j++)
                {
                    Distribution d = ds[j];
                    if (d == null || offset + j >= count.Count) continue;
                    if (d.Hash == Variants.FeatherTable)
                    {
                        Distribution t = Tables.NewTable(v.Title + " Feather Drop Distribution", d);
                        List<Distribution.Item> list = Tables.Items(t);
                        list.Add(Tables.NewItem(body, Mathf.Max(0f, s.BodyFeatherChance.Value), null));
                        if (patch != body) list.Add(Tables.NewItem(patch, Mathf.Max(0f, s.PatchFeatherChance.Value), null));
                        ds[j] = t;
                        count[offset + j] = Mathf.Max(0, s.FeatherRolls.Value);
                        feather = true;
                    }
                    else if (d.Hash == Variants.DrumstickTable)
                    {
                        count[offset + j] = Mathf.Max(0, s.DrumstickRolls.Value);
                        drumstick = true;
                    }
                }
            }
            lines.Add(v.Key + ": " + (feather ? s.FeatherRolls.Value + "x " + body.name + " " + s.BodyFeatherChance.Value + " / " + patch.name + " " + s.PatchFeatherChance.Value : "feather table not found") + (drumstick ? ", " + s.DrumstickRolls.Value + "x drumstick" : ", drumstick table not found"));
            Report = string.Join("; ", lines.ToArray());
        }
    }
}
