using UnityEngine;

namespace Demolition
{
    public enum MaterialKind { Concrete, Brick, Wood, Steel, Tank }

    public enum BlockPart { Leg, Slab, ChimneyBlock, ChimneyCap, Tank, Bridge, Debris }

    /// <summary>Physical and placeholder-colour data per material (prototype MAT table).</summary>
    public static class Materials
    {
        /// <summary>Density in prototype units (mass = density * w * h, w/h in pixels).</summary>
        public static float Density(MaterialKind m) => m switch
        {
            MaterialKind.Concrete => 0.004f,
            MaterialKind.Brick => 0.005f,
            MaterialKind.Wood => 0.0016f,
            MaterialKind.Steel => 0.007f,
            MaterialKind.Tank => 0.0035f,
            _ => 0.004f,
        };

        public static bool CanTakeCharge(MaterialKind m) => m != MaterialKind.Steel;

        public static Color Light(MaterialKind m) => m switch
        {
            MaterialKind.Concrete => Hex(0xe4ddd0),
            MaterialKind.Brick => Hex(0xd0704a),
            MaterialKind.Wood => Hex(0xd79a5c),
            MaterialKind.Steel => Hex(0x5f86b3),
            MaterialKind.Tank => Hex(0x6fb3d9),
            _ => Color.white,
        };

        public static Color Dark(MaterialKind m) => m switch
        {
            MaterialKind.Concrete => Hex(0xa99f90),
            MaterialKind.Brick => Hex(0x8d3f25),
            MaterialKind.Wood => Hex(0x8f5a2b),
            MaterialKind.Steel => Hex(0x243a57),
            MaterialKind.Tank => Hex(0x2f6a8f),
            _ => Color.gray,
        };

        public static Color Hex(int rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
    }
}
