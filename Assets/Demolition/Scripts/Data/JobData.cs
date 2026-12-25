using System;
using System.Collections.Generic;
using UnityEngine;

namespace Demolition
{
    public enum StructureKind { Tower, Chimney, WaterTower, Bridge, GasTank, WreckingBall }

    [Serializable]
    public class StructureSpec
    {
        public StructureKind kind = StructureKind.Tower;
        [Tooltip("Centre x in design pixels (0..720).")]
        public float x = 360;
        [Tooltip("Tower floors / chimney blocks.")]
        public int floors = 6;
        [Tooltip("Tower width in design pixels.")]
        public float width = 200;
        public MaterialKind material = MaterialKind.Concrete;
        [Tooltip("Legs per floor (towers).")]
        public int columns = 2;
        public bool roof = true;
        [Tooltip("Wide towers: build each floor from one beam per bay instead of one long slab.")]
        public bool splitSlabs;
        [Tooltip("Build on top of the previous structure instead of on the ground.")]
        public bool stackOnPrevious;
        [Tooltip("Leg column that is steel on every floor (-1 = none).")]
        public int steelColumn = -1;
        [Tooltip("Floors (0 = bottom) whose legs are all steel.")]
        public List<int> steelFloors = new List<int>();
        [Tooltip("Chimney block size in pixels.")]
        public float blockSize = 46;
        [Tooltip("Bridge: left and right x. Its height is the top of the previous structure.")]
        public float bridgeX1, bridgeX2;
        [Tooltip("Floors (0 = bottom) whose legs are all glass.")]
        public List<int> glassFloors = new List<int>();
        [Tooltip("Leg column that is glass on every floor (-1 = none).")]
        public int glassColumn = -1;
        [Tooltip("Gas tanks inside the tower: floor * 10 + bay (bay 0 = between the first two legs).")]
        public List<int> gasTanks = new List<int>();
        [Tooltip("Wrecking ball: x is where the crane holds the cable, ballX where the ball waits, hookY the height of the hook.")]
        public float ballX, hookY = 330, cable = 520;
    }

    [Serializable]
    public struct HouseSpec
    {
        public float x;
        public float width;
        public HouseSpec(float x, float width) { this.x = x; this.width = width; }
    }

    /// <summary>
    /// Points at one block by its place in the design: structure index, floor (0 = bottom; chimney block index)
    /// and leg column (0 = left). Stable when blocks are added elsewhere, unlike a raw block index.
    /// </summary>
    [Serializable]
    public struct ChargeRef
    {
        public int structure;
        public int floor;
        public int column;
        public ChargeRef(int structure, int floor, int column) { this.structure = structure; this.floor = floor; this.column = column; }
        public override string ToString() => $"s{structure} f{floor} c{column}";
    }

    /// <summary>One demolition job. All positions are in design pixels: 720 wide, y down, ground at y = 1150.</summary>
    [CreateAssetMenu(menuName = "Demolition/Job", fileName = "Job")]
    public class JobData : ScriptableObject
    {
        public int number = 1;
        public string title = "First job";
        [TextArea] public string hint = "";
        [Tooltip("Target line y in design pixels. Everything must end below it.")]
        public float line = 960;
        public int maxCharges = 3;
        [Tooltip("3 stars with this many charges or fewer.")]
        public int par = 1;
        public List<HouseSpec> houses = new List<HouseSpec>();
        public List<float> cars = new List<float>();
        public List<StructureSpec> structures = new List<StructureSpec>();
        [Tooltip("Documented 3-star solution. The harness checks it gives 3 stars and that one charge fewer always fails.")]
        public List<ChargeRef> solution = new List<ChargeRef>();
        [Tooltip("Set by the harness: has this job been verified in Unity physics?")]
        public bool verified;
        [TextArea] public string harnessNote;

        public int LayoutSeed => 9173 * number;
        public bool HasProtected => houses.Count > 0 || cars.Count > 0;
    }
}
