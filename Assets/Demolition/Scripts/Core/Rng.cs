namespace Demolition
{
    /// <summary>
    /// Seeded RNG, a straight port of the prototype's mulberry32 (<c>rng()</c> / <c>srnd()</c> / <c>seed()</c>).
    /// Use it ONLY for anything that affects physics or level layout, so the same plan always gives the same result.
    /// Cosmetic randomness (dust, sparks, lit windows) uses UnityEngine.Random instead.
    /// </summary>
    public sealed class Rng
    {
        int s = 1;

        public Rng(int seed) { Seed(seed); }

        public void Seed(int seed)
        {
            s = seed;
            for (int i = 0; i < 5; i++) Next();
        }

        /// <summary>Uniform double in [0,1).</summary>
        public double Next()
        {
            unchecked
            {
                s = s + 0x6D2B79F5;
                int t = (s ^ (int)((uint)s >> 15)) * (1 | s);
                t = (t + (t ^ (int)((uint)t >> 7)) * (61 | t)) ^ t;
                return (uint)(t ^ (int)((uint)t >> 14)) / 4294967296.0;
            }
        }

        /// <summary>Uniform float in [a,b).</summary>
        public float Range(float a, float b) => (float)(a + Next() * (b - a));
    }
}
