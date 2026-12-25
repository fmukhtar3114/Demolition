using System.Collections.Generic;
using UnityEngine;

namespace Demolition
{
    /// <summary>Cracked weak-spot look and data, generated from the seeded RNG exactly like the prototype's mkDmg.</summary>
    public sealed class Damage
    {
        public readonly List<Crack> cracks = new List<Crack>();
        public int chipX, chipY;
        public float chipSize;
        public readonly List<Vector2> holes = new List<Vector2>();
        public Vector2 rotCentre;
        public float rotRadius;
    }

    public sealed class Crack
    {
        public Vector2[] points;   // block-local pixels, y down
        public Vector2[] branch;
        public float width;
    }

    public sealed class SimBlock
    {
        public int index;
        public GameObject go;
        public Rigidbody2D rb;
        public Collider2D col;
        public float w, h;                 // design pixels
        public MaterialKind mat;
        public BlockPart part;
        public int structure, floor, column;
        public Damage dmg;
        public float massM;                // prototype-style mass (density * w * h)
        public bool alive = true;
        public bool isDebris;
        public Vector2 prevPos;            // world units, for render interpolation
        public float prevRot;              // degrees

        public bool Chargeable => !isDebris && Materials.CanTakeCharge(mat);
        public bool IsLeg => part == BlockPart.Leg || part == BlockPart.ChimneyBlock || part == BlockPart.Anchor;
        public Vector2 lastPx;             // where the block was when it was destroyed (design pixels)

        /// <summary>Centre in design pixels (y down).</summary>
        public Vector2 PosPx => alive ? SimWorld.ToPx(rb.position) : lastPx;

        public override string ToString() => $"#{index} {mat} {part} s{structure} f{floor} c{column} ({w}x{h})";
    }

    public struct FacadeSpec
    {
        public float x, y, w, h;           // design pixels, top-left, y down
        public MaterialKind mat;
        public bool roof;
        public int structure;
    }

    public sealed class ProtectedObject
    {
        public float x, w, hh;             // centre x, width, height in design pixels
        public bool isCar;
        public BoxCollider2D col;
        public bool hit, scratched;
    }

    public struct BlastInfo
    {
        public Vector2 px;
        public bool weak, gas;
        public float radiusPx;
    }

    public struct SimResult
    {
        public bool pass;
        public int stars;
        public float topPx;                // highest point of any block at the end (design pixels, y down)
        public float line;
        public bool houseHit;
        public bool scratched;
        public int charges;
        public int steps;
        public float maxImpact;

        public override string ToString() =>
            $"{(pass ? "PASS" : "FAIL")} {stars}* top={topPx:0.0} line={line:0} hit={houseHit} scratch={scratched} steps={steps} maxImpact={maxImpact:0.0}";
    }
}
