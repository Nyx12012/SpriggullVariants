using MelonLoader;

namespace SpriggullVariants
{
    internal sealed class VariantSettings
    {
        internal MelonPreferences_Entry<bool> Enabled;
        internal MelonPreferences_Entry<float> Weight;
        internal MelonPreferences_Entry<int> FeatherRolls;
        internal MelonPreferences_Entry<float> BodyFeatherChance;
        internal MelonPreferences_Entry<float> PatchFeatherChance;
        internal MelonPreferences_Entry<int> DrumstickRolls;
    }

    internal sealed class PlumeLook
    {
        internal MelonPreferences_Entry<float> Hue;
        internal MelonPreferences_Entry<float> Saturation;
        internal MelonPreferences_Entry<float> Brightness;
    }

    internal static class Settings
    {
        internal static MelonPreferences_Entry<bool> Enabled;
        internal static MelonPreferences_Entry<string> Mode;
        internal static MelonPreferences_Entry<float> SpawnShare;
        internal static MelonPreferences_Entry<bool> Log;
        internal static readonly VariantSettings[] Of = new VariantSettings[Variants.All.Length];
        internal static MelonPreferences_Entry<bool> Recolour;
        internal static MelonPreferences_Entry<int> TextureSize;
        internal static readonly PlumeLook[] Look = new PlumeLook[Variants.PlumeCount];
        static MelonPreferences_Category main;
#if QUEST
        const int DefaultTextureSize = 512;
#else
        const int DefaultTextureSize = 1024;
#endif

        static readonly float[] DefaultHue = { 215f, 355f, 90f, 260f };
        static readonly float[] DefaultSaturation = { 1f, 1f, 0.95f, 0.85f };
        static readonly float[] DefaultBrightness = { 1f, 1f, 1f, 0.8f };

        internal static void Load()
        {
            main = MelonPreferences.CreateCategory("SpriggullVariants", "Spriggull Variants");
            Enabled = main.CreateEntry("Enabled", true, "Enabled", "Server: turn variant spawning on or off. The birds stay registered either way, so saved ones keep loading.");
            Mode = main.CreateEntry("Mode", "count", "Mode", "Server: count = leave natural spawns alone and only count how many would have been variants. live = a share of natural spriggulls hatch as variants. off = nothing.");
            SpawnShare = main.CreateEntry("SpawnShare", 0.15f, "Spawn share", "Server: share of natural spriggull spawns that become a variant, from 0 to 1 (0.15 = about one in seven).");
            Log = main.CreateEntry("Log", false, "Log", "Server: one log line per variant spawn and per count roll.");

            for (int i = 0; i < Variants.All.Length; i++)
            {
                Variant v = Variants.All[i];
                MelonPreferences_Category c = MelonPreferences.CreateCategory("SpriggullVariants_" + v.Key, v.Title);
                VariantSettings s = new VariantSettings();
                s.Enabled = c.CreateEntry("Enabled", v.OnByDefault, "Enabled", "Server: " + v.Title + " (" + v.Body + " body, " + v.Patch + " patches) can hatch from natural spawns.");
                s.Weight = c.CreateEntry("Weight", 1f, "Weight", "Server: this variant's share among the enabled variants (2 = twice as common as a variant at 1).");
                s.FeatherRolls = c.CreateEntry("FeatherRolls", 2, "Feather rolls", "Server: feathers rolled when it dies (the native bird rolls 2).");
                s.BodyFeatherChance = c.CreateEntry("BodyFeatherChance", 0.7f, "Body feather chance", "Server: weight of a " + v.Body + " feather on each roll.");
                s.PatchFeatherChance = c.CreateEntry("PatchFeatherChance", 0.3f, "Patch feather chance", "Server: weight of a " + v.Patch + " feather on each roll.");
                s.DrumstickRolls = c.CreateEntry("DrumstickRolls", 2, "Drumstick rolls", "Server: drumsticks rolled when it dies (the native bird rolls 2, each 90 percent).");
                Of[i] = s;
            }

            MelonPreferences_Category look = MelonPreferences.CreateCategory("SpriggullVariants_Look", "Spriggull Variants look");
            Recolour = look.CreateEntry("Recolour", true, "Recolour", "Client: paint the variant birds. Off = they look like the native bird. Look only, never gameplay.");
            TextureSize = look.CreateEntry("TextureSize", DefaultTextureSize, "Texture size", "Client: size of each painted bird texture (512, 1024 or 2048; PC starts at 1024, Quest at 512). Bigger is sharper and takes longer at game start.");
            for (int p = 0; p < Variants.PlumeCount; p++)
            {
                string name = ((Plume)p).ToString();
                PlumeLook l = new PlumeLook();
                l.Hue = look.CreateEntry(name + "Hue", DefaultHue[p], name + " hue", "Client: colour wheel angle for " + name + " plumage, 0 to 360 (0 red, 120 green, 240 blue).");
                l.Saturation = look.CreateEntry(name + "Saturation", DefaultSaturation[p], name + " saturation", "Client: multiplies the plumage's colour strength (1 = as painted).");
                l.Brightness = look.CreateEntry(name + "Brightness", DefaultBrightness[p], name + " brightness", "Client: multiplies the plumage's brightness (1 = as painted).");
                Look[p] = l;
            }
        }

        internal static void Save()
        {
            main.SaveToFile(false);
        }

        internal static string ModeNow()
        {
            string m = Mode.Value == null ? "" : Mode.Value.Trim().ToLowerInvariant();
            return m == "live" || m == "off" ? m : "count";
        }
    }
}
