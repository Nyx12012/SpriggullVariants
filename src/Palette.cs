using UnityEngine;

namespace SpriggullVariants
{
    internal sealed class PlumeSource
    {
        internal int W, H;
        internal Color32[] Pixels;
        internal byte[] Band;
        internal float[] Hue, Sat, Val;
    }

    internal static class Palette
    {
        internal const byte BlueBand = 1, RedBand = 2;
        internal static readonly string[] ColourSlots = { "_MainTex", "_Albedo", "_BaseMap", "_BaseColorMap" };

        internal static bool Changes(Variant v)
        {
            return v.Body != Plume.Blue || v.Patch != Plume.Red;
        }

        internal static PlumeSource Classify(Color32[] px, int w, int h)
        {
            PlumeSource src = new PlumeSource();
            src.W = w;
            src.H = h;
            src.Pixels = px;
            int n = px.Length;
            src.Band = new byte[n];
            src.Hue = new float[n];
            src.Sat = new float[n];
            src.Val = new float[n];
            for (int i = 0; i < n; i++)
            {
                float hh, ss, vv;
                ToHsv(px[i].r, px[i].g, px[i].b, out hh, out ss, out vv);
                src.Hue[i] = hh;
                src.Sat[i] = ss;
                src.Val[i] = vv;
                if (ss < 0.35f || vv < 0.12f) continue;
                if (hh >= 185f && hh <= 250f) src.Band[i] = BlueBand;
                else if (hh >= 335f || hh <= 15f) src.Band[i] = RedBand;
            }
            return src;
        }

        internal static Color32[] Repaint(PlumeSource src, Variant v)
        {
            Color32[] px = (Color32[])src.Pixels.Clone();
            PlumeLook body = Settings.Look[(int)v.Body];
            PlumeLook patch = Settings.Look[(int)v.Patch];
            bool doBody = v.Body != Plume.Blue, doPatch = v.Patch != Plume.Red;
            float bh = body.Hue.Value, bs = body.Saturation.Value, bv = body.Brightness.Value;
            float ph = patch.Hue.Value, ps = patch.Saturation.Value, pv = patch.Brightness.Value;
            for (int i = 0; i < px.Length; i++)
            {
                byte b = src.Band[i];
                if (b == 0) continue;
                float hue, sat, val, centre;
                if (b == BlueBand) { if (!doBody) continue; hue = bh; sat = bs; val = bv; centre = 217.5f; }
                else { if (!doPatch) continue; hue = ph; sat = ps; val = pv; centre = 355f; }
                float d = src.Hue[i] - centre;
                if (d > 180f) d -= 360f;
                if (d < -180f) d += 360f;
                float nh = (hue + d) % 360f;
                if (nh < 0f) nh += 360f;
                float r, g, bl;
                ToRgb(nh, Mathf.Clamp01(src.Sat[i] * sat), Mathf.Clamp01(src.Val[i] * val), out r, out g, out bl);
                px[i] = new Color32(Byte(r), Byte(g), Byte(bl), px[i].a);
            }
            return px;
        }

        static byte Byte(float f)
        {
            int i = (int)(f * 255f + 0.5f);
            return (byte)(i < 0 ? 0 : i > 255 ? 255 : i);
        }

        static void ToHsv(byte rb, byte gb, byte bb, out float h, out float s, out float v)
        {
            float r = rb / 255f, g = gb / 255f, b = bb / 255f;
            float max = Mathf.Max(r, Mathf.Max(g, b)), min = Mathf.Min(r, Mathf.Min(g, b));
            float d = max - min;
            v = max;
            s = max <= 0f ? 0f : d / max;
            if (d <= 0f) { h = 0f; return; }
            if (max == r) h = 60f * (((g - b) / d) % 6f);
            else if (max == g) h = 60f * ((b - r) / d + 2f);
            else h = 60f * ((r - g) / d + 4f);
            if (h < 0f) h += 360f;
        }

        static void ToRgb(float h, float s, float v, out float r, out float g, out float b)
        {
            float c = v * s;
            float hp = h / 60f;
            float x = c * (1f - Mathf.Abs(hp % 2f - 1f));
            float m = v - c;
            if (hp < 1f) { r = c; g = x; b = 0f; }
            else if (hp < 2f) { r = x; g = c; b = 0f; }
            else if (hp < 3f) { r = 0f; g = c; b = x; }
            else if (hp < 4f) { r = 0f; g = x; b = c; }
            else if (hp < 5f) { r = x; g = 0f; b = c; }
            else { r = c; g = 0f; b = x; }
            r += m;
            g += m;
            b += m;
        }

        internal static void LinearToGamma(Color32[] px)
        {
            byte[] lut = new byte[256];
            for (int i = 0; i < 256; i++)
            {
                float l = i / 255f;
                float s = l <= 0.0031308f ? l * 12.92f : 1.055f * Mathf.Pow(l, 1f / 2.4f) - 0.055f;
                lut[i] = Byte(s);
            }
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(lut[px[i].r], lut[px[i].g], lut[px[i].b], px[i].a);
        }
    }
}
