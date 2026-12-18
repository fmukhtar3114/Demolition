using System.Collections.Generic;
using UnityEngine;

namespace Demolition
{
    /// <summary>
    /// The 20 jobs from Docs/demolition-levels.md as code. Used once by the editor setup to create the JobData
    /// assets (the assets are the source of truth after that, the harness tunes them), and as a runtime fallback.
    /// </summary>
    public static class JobLibrary
    {
        static StructureSpec Tower(float x, int floors, float w, MaterialKind m, int cols = 2, bool roof = true,
            bool stack = false, int steelCol = -1, params int[] steelFloors) => new StructureSpec
        {
            kind = StructureKind.Tower, x = x, floors = floors, width = w, material = m, columns = cols, roof = roof,
            stackOnPrevious = stack, steelColumn = steelCol, steelFloors = new List<int>(steelFloors)
        };

        static StructureSpec Chimney(float x, int n) => new StructureSpec
        { kind = StructureKind.Chimney, x = x, floors = n, material = MaterialKind.Brick, blockSize = 46 };

        static StructureSpec WaterTower(float x) => new StructureSpec
        { kind = StructureKind.WaterTower, x = x, floors = 3, width = 110, material = MaterialKind.Wood };

        static StructureSpec Bridge(float x1, float x2) => new StructureSpec
        { kind = StructureKind.Bridge, bridgeX1 = x1, bridgeX2 = x2, material = MaterialKind.Concrete };

        static StructureSpec Split(StructureSpec s) { s.splitSlabs = true; return s; }

        static ChargeRef C(int s, int f, int c = 0) => new ChargeRef(s, f, c);

        const MaterialKind Co = MaterialKind.Concrete, Br = MaterialKind.Brick, Wo = MaterialKind.Wood;

        static JobData J(int n, string title, string hint, float line, int max, int par, StructureSpec[] st,
            ChargeRef[] sol, HouseSpec[] houses = null, float[] cars = null)
        {
            var j = ScriptableObject.CreateInstance<JobData>();
            j.name = $"Job{n:00}";
            j.number = n; j.title = title; j.hint = hint; j.line = line; j.maxCharges = max; j.par = par;
            j.structures = new List<StructureSpec>(st);
            j.solution = new List<ChargeRef>(sol);
            if (houses != null) j.houses = new List<HouseSpec>(houses);
            if (cars != null) j.cars = new List<float>(cars);
            return j;
        }

        static HouseSpec H(float x, float w) => new HouseSpec(x, w);

        public static List<JobData> CreateAll() => new List<JobData>
        {
            J(1, "First job", "Charges near the bottom do the most.", 960, 3, 1,
                new[] { Tower(360, 6, 200, Co) }, new[] { C(0, 0, 0) }),
            J(2, "Low and wide", "Wide buildings stand on more legs. Knock out enough of them.", 1030, 3, 2,
                new[] { Split(Tower(360, 3, 440, Co, 3)) }, new[] { C(0, 0, 0), C(0, 0, 1) }), // Unity: was "2nd-floor middle leg" in the prototype
            J(3, "Mind the house", "Buildings fall toward the side you blow. Blast the side away from the house!", 950, 3, 1,
                new[] { Tower(250, 7, 190, Co) }, new[] { C(0, 0, 0) }, new[] { H(650, 90) }),
            J(4, "Wood shop", "Wood is light. One good charge brings a lot down.", 1020, 3, 2,
                new[] { Tower(220, 3, 150, Wo), Tower(500, 4, 150, Wo) }, new[] { C(0, 0, 0), C(1, 0, 0) }),
            J(5, "The chimney", "Tall and thin falls like a tree. Make it fall away from the house.", 1050, 3, 1,
                new[] { Chimney(330, 11) }, new[] { C(0, 1, 0) }, new[] { H(640, 80) }),
            J(6, "Old warehouse", "Wood is light. Brick is heavy.", 1005, 3, 2,
                new[] { Tower(250, 4, 170, Wo), Tower(490, 5, 170, Br) }, new[] { C(0, 0, 0), C(1, 0, 0) }),
            J(7, "Wide office", "Three legs per floor. One of them holds it all up. Find it.", 990, 3, 1,
                new[] { Tower(360, 5, 400, Co, 3) }, new[] { C(0, 0, 0) }),
            J(8, "Parking lot", "Cars count too. Keep the rubble off them.", 985, 3, 2,
                new[] { Tower(360, 6, 190, Co) }, new[] { C(0, 0, 0), C(0, 1, 1) }, null, new[] { 52f, 668f }),
            J(9, "Wedding cake", "A wide base holds up a narrow top. Find the one leg that matters.", 1000, 3, 1,
                new[] { Tower(360, 3, 380, Co, 3, roof: false), Tower(360, 3, 230, Co, 2, stack: true) }, new[] { C(0, 0, 0) }),
            J(10, "Water tower", "The heavy tank on top does the work for you.", 1030, 2, 1,
                new[] { WaterTower(300) }, new[] { C(0, 0, 0) }, new[] { H(640, 80) }),
            J(11, "Skybridge", "Two towers joined at the top fall together.", 1000, 3, 2,
                new[] { Tower(210, 5, 150, Co), Tower(510, 5, 150, Co), Bridge(210, 510) }, new[] { C(0, 0, 0), C(1, 0, 0) }),
            J(12, "Steel spine", "Steel is too strong for charges. Find the concrete.", 1010, 3, 1,
                new[] { Tower(360, 6, 280, Co, 3, steelCol: 1) }, new[] { C(0, 1, 0) }),
            J(13, "Chimney row", "Knock one chimney into the others.", 1045, 3, 1,
                new[] { Chimney(170, 8), Chimney(360, 9), Chimney(550, 8) }, new[] { C(1, 1, 0) }),
            J(14, "Tall and thin", "The taller it is, the harder it hits the ground.", 985, 3, 2,
                new[] { Tower(360, 9, 150, Co) }, new[] { C(0, 1, 1), C(0, 2, 1) }),
            J(15, "Tight squeeze", "Houses on both sides. Blast both sides evenly so it drops straight down.", 950, 4, 2,
                new[] { Tower(360, 8, 170, Co) }, new[] { C(0, 1, 1), C(0, 2, 0) }, new[] { H(42, 56), H(678, 56) }),
            J(16, "Brick block", "Four legs per floor. Plan which ones go.", 995, 4, 2,
                new[] { Tower(360, 4, 460, Br, 4) }, new[] { C(0, 0, 2), C(0, 0, 3) }),
            J(17, "Glass giant", "Some floors have steel legs. Blast the other floors.", 960, 4, 2,
                new[] { Tower(360, 8, 230, Co, 2, steelFloors: new[] { 0, 3 }) }, new[] { C(0, 2, 0), C(0, 2, 1) }),
            J(18, "Neighbours", "A house on one side, a car on the other.", 955, 3, 2,
                new[] { Tower(350, 7, 180, Co) }, new[] { C(0, 0, 0), C(0, 0, 1) }, new[] { H(670, 60) }, new[] { 52f }),
            J(19, "Downtown", "Three buildings, three materials.", 960, 5, 3,
                new[] { Tower(140, 5, 140, Br), Tower(360, 7, 150, Co), Tower(580, 4, 140, Wo) },
                new[] { C(0, 0, 0), C(1, 0, 1), C(1, 1, 0) }),
            J(20, "Grand finale", "Steel, a bridge and a house. Topple it all away from the house!", 945, 4, 2,
                new[] { Tower(200, 6, 120, Co, 2, steelFloors: new[] { 2 }), Tower(400, 6, 120, Co, 2, steelFloors: new[] { 2 }), Bridge(200, 400) },
                new[] { C(0, 1, 0), C(1, 0, 0) }, new[] { H(668, 64) }),
        };
    }
}
