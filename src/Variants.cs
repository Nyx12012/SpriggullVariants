namespace SpriggullVariants
{
    internal enum Plume { Blue, Red, Green, Purple }

    internal sealed class Variant
    {
        internal readonly string Key;
        internal readonly string Title;
        internal readonly uint Number;
        internal readonly Plume Body;
        internal readonly Plume Patch;
        internal readonly bool OnByDefault;
        internal bool Registered;
        internal int Spawned = 0;
        internal int Natural = 0;
        internal int WouldBe = 0;

        internal Variant(uint number, Plume body, Plume patch, bool on)
        {
            Number = number;
            Body = body;
            Patch = patch;
            OnByDefault = on;
            Key = body.ToString() + patch.ToString();
            Title = "Spriggull " + body + " " + patch;
        }
    }

    internal static class Variants
    {
        internal const uint Native = 62050;
        internal const string NativeName = "Spriggull";
        internal const uint FeatherTable = 24402;
        internal const uint DrumstickTable = 24364;
        internal const uint SpawnTable = 18552;
        internal const int PlumeCount = 4;

        internal static readonly Variant[] All =
        {
            new Variant(46380, Plume.Purple, Plume.Green, true),
            new Variant(46381, Plume.Green, Plume.Red, true),
            new Variant(46382, Plume.Blue, Plume.Purple, true),
            new Variant(46383, Plume.Green, Plume.Purple, false),
            new Variant(46384, Plume.Red, Plume.Blue, false),
        };

        internal static uint FeatherOf(Plume p)
        {
            switch (p)
            {
                case Plume.Blue: return 7918;
                case Plume.Red: return 18734;
                case Plume.Green: return 25446;
                default: return 36248;
            }
        }

        internal static Variant ByNumber(uint number)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Number == number) return All[i];
            return null;
        }

        internal static int IndexOf(Variant v)
        {
            for (int i = 0; i < All.Length; i++) if (ReferenceEquals(All[i], v)) return i;
            return -1;
        }
    }
}
