using System.Collections.Generic;
using UnityEngine;

namespace Demolition
{
    /// <summary>
    /// The jobs as code: 1-20 from Docs/demolition-levels.md, 21-35 with gas tanks, glass and a wrecking ball. Used once by the editor setup to create the JobData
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

        static StructureSpec Gas(StructureSpec s, params int[] floorAndBay) { s.gasTanks = new List<int>(floorAndBay); return s; }
        static StructureSpec Glass(StructureSpec s, params int[] floors) { s.glassFloors = new List<int>(floors); return s; }
        static StructureSpec GlassCol(StructureSpec s, int col) { s.glassColumn = col; return s; }

        static StructureSpec Tank(float x) => new StructureSpec { kind = StructureKind.GasTank, x = x, floors = 1, material = MaterialKind.Gas };

        static StructureSpec Ball(float hookX, float hookY, float cable, float ballX) => new StructureSpec
        { kind = StructureKind.WreckingBall, x = hookX, hookY = hookY, cable = cable, ballX = ballX, floors = 1, material = MaterialKind.Steel };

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
            J(6, "Old warehouse", "Wood is light. Brick is heavy.", 974, 3, 2,
                new[] { Tower(190, 4, 160, Wo), Tower(470, 4, 140, Br) }, new[] { C(0, 1, 1), C(1, 1, 0) }),
            J(7, "Wide office", "Three legs per floor. One of them holds it all up. Find it.", 990, 3, 1,
                new[] { Tower(360, 5, 400, Co, 3) }, new[] { C(0, 0, 0) }),
            J(8, "Parking lot", "Cars count too. Keep the rubble off them.", 1002, 3, 2,
                new[] { Tower(390, 4, 240, Co) }, new[] { C(0, 0, 0), C(0, 0, 1) }, null, new[] { 52f, 668f }),
            J(9, "Wedding cake", "A wide base holds up a narrow top. Find the one leg that matters.", 1000, 3, 1,
                new[] { Tower(360, 3, 380, Co, 3, roof: false), Tower(360, 3, 230, Co, 2, stack: true) }, new[] { C(0, 0, 0) }),
            J(10, "Water tower", "The heavy tank on top does the work for you.", 1030, 2, 1,
                new[] { WaterTower(300) }, new[] { C(0, 0, 0) }, new[] { H(640, 80) }),
            J(11, "Skybridge", "Two towers joined at the top fall together.", 1000, 3, 2,
                new[] { Tower(210, 5, 150, Co), Tower(510, 5, 150, Co), Bridge(210, 510) }, new[] { C(0, 0, 0), C(1, 0, 0) }),
            J(12, "Steel spine", "Steel is too strong for charges. Find the concrete.", 1010, 3, 1,
                new[] { Tower(360, 6, 280, Co, 3, steelCol: 1) }, new[] { C(0, 1, 0) }),
            J(13, "Chimney row", "Knock one chimney into the others.", 971, 3, 1,
                new[] { Chimney(150, 6), Chimney(290, 10), Chimney(430, 9) }, new[] { C(1, 0, 0) }),
            J(14, "Tall and thin", "The taller it is, the harder it hits the ground.", 989, 3, 2,
                new[] { Tower(330, 7, 180, Co) }, new[] { C(0, 0, 0), C(0, 1, 1) }),
            J(15, "Tight squeeze", "Houses on both sides. Blast both sides so it drops straight down.", 996, 4, 2,
                new[] { Tower(350, 4, 175, Co) }, new[] { C(0, 0, 0), C(0, 2, 1) }, new[] { H(42, 56), H(678, 56) }),
            J(16, "Brick block", "Four legs per floor. Plan which ones go.", 995, 4, 2,
                new[] { Tower(360, 4, 460, Br, 4) }, new[] { C(0, 0, 2), C(0, 0, 3) }),
            J(17, "Glass giant", "Some floors have steel legs. Blast the other floors.", 945, 4, 2,
                new[] { Tower(360, 7, 260, Co, 2, steelFloors: new[] { 0, 4 }) }, new[] { C(0, 1, 0), C(0, 1, 1) }),
            J(18, "Neighbours", "A house on one side, a car on the other.", 962, 3, 2,
                new[] { Tower(330, 4, 210, Co) }, new[] { C(0, 0, 1), C(0, 1, 0) }, new[] { H(670, 60) }, new[] { 52f }),
            J(19, "Downtown", "Three buildings, three materials.", 973, 5, 3,
                new[] { Tower(100, 3, 120, Br), Tower(360, 3, 140, Co), Tower(590, 4, 90, Wo) },
                new[] { C(0, 0, 0), C(1, 0, 0), C(2, 1, 1) }),
            J(20, "Grand finale", "Steel, a bridge and a house. Topple it all away from the house!", 939, 4, 2,
                new[] { Tower(200, 4, 130, Co, 2, steelFloors: new[] { 1 }), Tower(410, 4, 130, Co, 2, steelFloors: new[] { 1 }), Bridge(200, 410) },
                new[] { C(0, 0, 0), C(1, 0, 0) }, new[] { H(668, 64) }),

            // ---- Gas Works: a blast close to a gas tank sets it off, and one tank lights the next
            J(21, "Gas works", "A blast close to a red gas tank sets it off too.", 929, 3, 1,
                new[] { Gas(Tower(360, 6, 230, Co), 0) }, new[] { C(0, 1, 0) }),
            J(22, "Pass it on", "One tank lights the next. Start the chain!", 945, 3, 1,
                new[] { Tower(99, 3, 110, Co), Tank(186), Tower(273, 3, 110, Br), Tank(360), Tower(447, 3, 110, Co), Tank(534), Tower(621, 3, 110, Br) }, new[] { C(0, 0, 0) }),
            J(23, "Leaky pipe", "The tank breaks the legs next to it. Which way will it fall?", 905, 3, 1,
                new[] { Gas(Tower(260, 5, 300, Co, 3), 0) }, new[] { C(0, 1, 1) }, new[] { H(660, 80) }),
            J(24, "Boiler room", "Steel at the bottom, gas in the middle.", 903, 3, 1,
                new[] { Gas(Tower(360, 7, 220, Co, 2, steelFloors: new[] { 0 }), 10, 40) }, new[] { C(0, 2, 1) }),
            J(25, "Refinery", "Two buildings, two tanks, one car.", 932, 4, 2,
                new[] { WaterTower(150), Tank(248), Gas(Tower(400, 4, 200, Co), 0) }, new[] { C(0, 1, 1), C(2, 1, 1) }, null, new[] { 672f }),

            // ---- Glass Quarter: glass cannot hold a charge, but blasts and hard knocks shatter it
            J(26, "Glass house", "Glass can't hold a charge, but a blast close by shatters it.", 917, 3, 1,
                new[] { Glass(Tower(360, 6, 210, Co), 1) }, new[] { C(0, 0, 0) }),
            J(27, "Shop window", "A blast only reaches so far. Which windows matter most?", 928, 3, 2,
                new[] { Glass(Tower(360, 4, 460, Co, 4), 0) }, new[] { C(0, 1, 2), C(0, 1, 3) }),
            J(28, "Glass corner", "Glass on one side only. Make the building lean away from the house.", 946, 3, 1,
                new[] { GlassCol(Tower(350, 5, 250, Co, 3), 0) }, new[] { C(0, 0, 1) }, new[] { H(660, 70) }),
            J(29, "Twin mirrors", "Two glass towers and a house right in between.", 985, 3, 2,
                new[] { Glass(Tower(140, 5, 130, Co), 1), Glass(Tower(580, 5, 130, Co), 0, 2) }, new[] { C(0, 0, 0), C(1, 1, 1) }, new[] { H(360, 70) }),
            J(30, "Crystal palace", "Glass, steel and gas. One charge in the right place is enough.", 929, 3, 1,
                new[] { Gas(Glass(Tower(360, 3, 400, Co, 3, roof: false), 1), 0), Glass(Tower(360, 3, 230, Co, 2, stack: true, steelFloors: new[] { 0 }), 1) }, new[] { C(0, 0, 0) }),

            // ---- Crane Yard: blast the anchor and the wrecking ball swings
            J(31, "Swing time", "Every leg is steel. Blast the anchor to let the wrecking ball go!", 954, 2, 1,
                new[] { Tower(430, 5, 130, Co, 2, steelFloors: new[] { 0, 1, 2, 3, 4 }), Ball(290, 330, 560, 55) }, new[] { C(1, 0, 0) }),
            J(32, "Domino day", "One swing, two buildings.", 940, 2, 1,
                new[] { Tower(430, 4, 110, Co, 2, steelFloors: new[] { 0, 1, 2, 3 }), Tower(580, 3, 110, Wo, 2, steelFloors: new[] { 0, 1, 2 }), Ball(270, 330, 560, 50) }, new[] { C(2, 0, 0) }),
            J(33, "Swing and blast", "The ball takes one building. The other one is yours.", 955, 3, 2,
                new[] { Tower(380, 4, 120, Co, 2, steelFloors: new[] { 0, 1, 2, 3 }), Tower(610, 4, 130, Br), Ball(270, 330, 560, 50) }, new[] { C(1, 0, 1), C(2, 0, 0) }),
            J(34, "Glass and iron", "A hard knock breaks glass too, and it can set off gas.", 1014, 3, 1,
                new[] { Gas(Glass(Tower(420, 5, 190, Co), 1), 20), Ball(280, 330, 560, 55) }, new[] { C(1, 0, 0) }),
            J(35, "Last one standing", "Steel, glass, gas and a wrecking ball. Mind the house!", 946, 4, 2,
                new[] { Glass(Tower(370, 4, 110, Co, 2, steelFloors: new[] { 0, 1, 3 }), 2), Gas(Tower(520, 3, 120, Br), 10), Ball(250, 330, 560, 45) }, new[] { C(1, 1, 0), C(2, 0, 0) }, new[] { H(150, 70) }),
        };
    }
}
