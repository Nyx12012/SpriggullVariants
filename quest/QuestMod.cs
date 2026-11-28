using System;
using System.Collections.Generic;
using System.Diagnostics;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;
using Object = UnityEngine.Object;

[assembly: MelonInfo(typeof(SpriggullVariants.QuestMod), "SpriggullVariantsQuest", SpriggullVariants.QuestMod.Version, "Shadow")]
[assembly: MelonGame("Alta", "Att_Quest")]

namespace SpriggullVariants
{
    public class QuestMod : MelonMod
    {
        public const string Version = "0.1.0";
        static MelonLogger.Instance log;
        static GameObject holder;
        static bool done;
        static int seen = -1;
        float nextTry;

        static readonly Dictionary<IntPtr, PlumeSource> sources = new Dictionary<IntPtr, PlumeSource>();
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly List<string> notes = new List<string>();
        static int painted, renderers;
        static bool calibrated, linearRead;

        public override void OnInitializeMelon()
        {
            log = LoggerInstance;
            Settings.Load();
            log.Msg("SpriggullVariantsQuest " + Version + " loaded: variants " + Variants.All[0].Number + "-" + Variants.All[Variants.All.Length - 1].Number + ".");
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName) { RegisterVariants(); }

        public override void OnUpdate()
        {
            if (done || Time.unscaledTime < nextTry) return;
            nextTry = Time.unscaledTime + 1f;
            RegisterVariants();
        }

        static Il2CppSystem.Collections.Generic.Dictionary<uint, NetworkPrefab> Map { get { return PrefabManager.prefabMap; } }

        static void RegisterVariants()
        {
            if (done) return;
            var map = Map;
            if (map == null || map.Count == 0 || map.Count == seen) return;
            seen = map.Count;
            if (!map.ContainsKey(Variants.Native)) return;
            NetworkPrefab source = map[Variants.Native];
            if (source == null) return;
            done = true;
            try
            {
                if (source.name != Variants.NativeName)
                {
                    log.Error("prefab " + Variants.Native + " is " + source.name + " here, not " + Variants.NativeName + "; no variants registered");
                    return;
                }
                holder = new GameObject("SpriggullVariants Templates");
                holder.SetActive(false);
                Object.DontDestroyOnLoad(holder);
                Stopwatch watch = Stopwatch.StartNew();
                int ok = 0;
                foreach (Variant v in Variants.All)
                {
                    try
                    {
                        string why = Build(v, source, map);
                        if (why == null) ok++;
                        else log.Error(v.Title + " refused: " + why);
                    }
                    catch (Exception e) { log.Error(v.Title + ": " + e); }
                }
                watch.Stop();
                sources.Clear();
                log.Msg(ok + "/" + Variants.All.Length + " variants registered (" + Variants.All[0].Number + "-" + Variants.All[Variants.All.Length - 1].Number + ")");
                log.Msg("looks: " + (Settings.Recolour.Value ? painted + " textures painted on " + renderers + " renderers in " + watch.ElapsedMilliseconds + " ms, colour space " + QualitySettings.activeColorSpace + ", read " + (linearRead ? "linear, converted" : "as stored") : "off (Recolour = false)") + (notes.Count > 0 ? "; " + string.Join("; ", notes.ToArray()) : ""));
            }
            catch (Exception e) { log.Error("registration failed: " + e); }
        }

        static string Build(Variant v, NetworkPrefab source, Il2CppSystem.Collections.Generic.Dictionary<uint, NetworkPrefab> map)
        {
            if (map.ContainsKey(v.Number)) return "prefab " + v.Number + " is already " + map[v.Number].name;
            Object copy = Object.Instantiate((Object)source, holder.transform, false);
            NetworkPrefab np = copy == null ? null : copy.TryCast<NetworkPrefab>();
            if (np == null) return "could not copy the template";
            np.name = v.Title;
            np.hash = unchecked((int)v.Number);
            np.canBeSpawnedThroughCommand = true;
            if (Settings.Recolour.Value && Palette.Changes(v))
            {
                try { Paint(np, v); }
                catch (Exception e) { notes.Add(v.Key + " paint threw " + e.Message); }
            }
            map[v.Number] = np;
            v.Registered = true;
            return null;
        }

        static void Paint(NetworkPrefab np, Variant v)
        {
            foreach (Component c in np.GetComponentsInChildren(Il2CppType.Of<Renderer>(), true))
            {
                Renderer r = c == null ? null : c.TryCast<Renderer>();
                if (r == null) continue;
                Il2CppReferenceArray<Material> mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null) continue;
                    Material nm = PaintMaterial(m, v, r);
                    if (nm == null) continue;
                    mats[i] = nm;
                    changed = true;
                }
                if (!changed) continue;
                r.sharedMaterials = mats;
                renderers++;
            }
        }

        static Material PaintMaterial(Material m, Variant v, Renderer r)
        {
            string key = m.GetInstanceID() + "/" + v.Key;
            Material done;
            if (made.TryGetValue(key, out done)) return done;
            Material nm = null;
            foreach (string slot in Palette.ColourSlots)
            {
                if (!m.HasProperty(slot)) continue;
                Texture t = m.GetTexture(slot);
                if (t == null || t.width < 16 || t.height < 16) continue;
                PlumeSource src = Read(t);
                Texture2D tex = new Texture2D(src.W, src.H);
                tex.name = t.name + " " + v.Key;
                tex.wrapMode = t.wrapMode;
                tex.filterMode = t.filterMode;
                tex.hideFlags |= HideFlags.DontUnloadUnusedAsset;
                tex.SetPixels32(new Il2CppStructArray<Color32>(Palette.Repaint(src, v)));
                tex.Apply(true, true);
                if (nm == null)
                {
                    nm = new Material(m);
                    nm.name = m.name + " " + v.Key;
                    nm.hideFlags |= HideFlags.DontUnloadUnusedAsset;
                }
                nm.SetTexture(slot, tex);
                painted++;
                if (notes.Count < 4) notes.Add(r.gameObject.name + ": " + (m.shader != null ? m.shader.name : "?") + " " + slot + " " + t.name + " " + t.width + "x" + t.height);
            }
            made[key] = nm;
            return nm;
        }

        static Color32[] Grab(Texture t, int w, int h)
        {
            RenderTexture rt = RenderTexture.GetTemporary(w, h);
            RenderTexture prev = RenderTexture.active;
            Graphics.Blit(t, rt);
            RenderTexture.active = rt;
            Texture2D read = new Texture2D(w, h);
            read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            read.Apply(false, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Il2CppStructArray<Color32> got = read.GetPixels32();
            Color32[] px = new Color32[got.Length];
            for (int i = 0; i < px.Length; i++) px[i] = got[i];
            Object.Destroy(read);
            return px;
        }

        static void Calibrate()
        {
            if (calibrated) return;
            calibrated = true;
            Texture2D grey = new Texture2D(4, 4);
            Color32[] g = new Color32[16];
            for (int i = 0; i < g.Length; i++) g[i] = new Color32(128, 128, 128, 255);
            grey.SetPixels32(new Il2CppStructArray<Color32>(g));
            grey.Apply(false, false);
            Color32[] back = Grab(grey, 4, 4);
            Object.Destroy(grey);
            linearRead = back.Length > 0 && back[0].g < 90;
        }

        static PlumeSource Read(Texture t)
        {
            PlumeSource src;
            if (sources.TryGetValue(t.Pointer, out src)) return src;
            Calibrate();
            int size = Mathf.Clamp(Settings.TextureSize.Value, 64, 4096);
            int w = t.width, h = t.height;
            if (w > size || h > size)
            {
                float k = (float)size / Mathf.Max(w, h);
                w = Mathf.Max(1, Mathf.RoundToInt(w * k));
                h = Mathf.Max(1, Mathf.RoundToInt(h * k));
            }
            Color32[] px = Grab(t, w, h);
            if (linearRead) Palette.LinearToGamma(px);
            src = Palette.Classify(px, w, h);
            sources[t.Pointer] = src;
            return src;
        }
    }
}
