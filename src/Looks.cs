using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace SpriggullVariants
{
    internal static class Looks
    {
        internal static string Report = "not run";
        static readonly Dictionary<int, PlumeSource> sources = new Dictionary<int, PlumeSource>();
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly List<string> notes = new List<string>();
        static readonly Stopwatch watch = new Stopwatch();
        static int painted, renderers;

        internal static void Apply(GameObject copy, Variant v)
        {
            if (!Settings.Recolour.Value) { Report = "off (Recolour = false)"; return; }
            if (!Palette.Changes(v)) return;
            watch.Start();
            try
            {
                foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        Material m = mats[i];
                        if (m == null) continue;
                        Material nm = Paint(m, v, r);
                        if (nm == null) continue;
                        mats[i] = nm;
                        changed = true;
                    }
                    if (!changed) continue;
                    r.sharedMaterials = mats;
                    renderers++;
                }
            }
            catch (System.Exception e)
            {
                notes.Add(v.Key + " threw " + e.Message);
                Mod.Log.Error("looks " + v.Title + ": " + e);
            }
            watch.Stop();
            Report = painted + " textures painted on " + renderers + " renderers in " + watch.ElapsedMilliseconds + " ms, colour space " + QualitySettings.activeColorSpace + (notes.Count > 0 ? "; " + string.Join("; ", notes.ToArray()) : "");
        }

        static Material Paint(Material m, Variant v, Renderer r)
        {
            string key = m.GetInstanceID() + "/" + v.Key;
            Material done;
            if (made.TryGetValue(key, out done)) return done;
            Material nm = null;
            for (int s = 0; s < Palette.ColourSlots.Length; s++)
            {
                string slot = Palette.ColourSlots[s];
                if (!m.HasProperty(slot)) continue;
                Texture t = m.GetTexture(slot);
                if (t == null || t.width < 16 || t.height < 16) continue;
                PlumeSource src = Read(t);
                Texture2D tex = new Texture2D(src.W, src.H, TextureFormat.RGBA32, true, false);
                tex.name = t.name + " " + v.Key;
                tex.wrapMode = t.wrapMode;
                tex.filterMode = t.filterMode;
                tex.anisoLevel = t.anisoLevel;
                tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
                tex.SetPixels32(Palette.Repaint(src, v));
                tex.Apply(true, true);
                if (nm == null)
                {
                    nm = new Material(m);
                    nm.name = m.name + " " + v.Key;
                    nm.hideFlags = HideFlags.DontUnloadUnusedAsset;
                }
                nm.SetTexture(slot, tex);
                painted++;
                if (sources.Count <= 2 && notes.Count < 4) notes.Add(r.GetType().Name + " " + r.gameObject.name + ": " + m.shader.name + " " + slot + " " + t.name + " " + t.width + "x" + t.height);
            }
            made[key] = nm;
            return nm;
        }

        static PlumeSource Read(Texture t)
        {
            PlumeSource src;
            if (sources.TryGetValue(t.GetInstanceID(), out src)) return src;
            int size = Mathf.Clamp(Settings.TextureSize.Value, 64, 4096);
            int w = t.width, h = t.height;
            if (w > size || h > size)
            {
                float k = (float)size / Mathf.Max(w, h);
                w = Mathf.Max(1, Mathf.RoundToInt(w * k));
                h = Mathf.Max(1, Mathf.RoundToInt(h * k));
            }
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture prev = RenderTexture.active;
            Graphics.Blit(t, rt);
            RenderTexture.active = rt;
            Texture2D read = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
            read.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            read.Apply(false, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            src = Palette.Classify(read.GetPixels32(), w, h);
            Object.Destroy(read);
            sources[t.GetInstanceID()] = src;
            return src;
        }

        internal static void Forget()
        {
            sources.Clear();
        }
    }
}
