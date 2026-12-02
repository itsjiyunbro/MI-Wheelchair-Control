using System.Linq;
using UnityEditor;
using UnityEngine;
using P = EEGWheelchairSimulator.Editor.ConvergenceHallClassroomProps;
using Hlp = EEGWheelchairSimulator.Editor.ConvergenceHallUpperFloorHelpers;

namespace EEGWheelchairSimulator.Editor
{
    public static class ConvergenceHallThirdFloor
    {
        public const string Prefab = "Assets/Art/Prefabs/Environment/ConvergenceHall/ConvergenceHall3F.prefab";

        static Transform root, architecture, roofs, details;

        public static GameObject BuildPrefab(GameObject basement)
        {
            Hlp.LoadMaterials();
            var go = new GameObject("ConvergenceHall3F");
            root = go.transform;
            architecture = P.Group(root, "RoomsAndCores");
            roofs = P.Group(root, "Ceilings");
            details = P.Group(root, "Details");

            FloorAndRoof();
            Rooms(basement);
            Fixtures(basement);

            foreach (var section in new[] { root.Find("Floors"), roofs })
                P.Combine(section, "3F_" + section.name);

            var asset = PrefabUtility.SaveAsPrefabAsset(go, Prefab);
            UnityEngine.Object.DestroyImmediate(go);
            return asset;
        }

        static void FloorAndRoof()
        {
            var domains = new[]
            {
                new Hlp.R(-29.0f, 24.5f, -17.0f, 43.0f), // 318-1, 318-2 grand lecture hall
                new Hlp.R(-28.0f, 43.0f, -17.0f, 50.5f), // Void3F atrium
                new Hlp.R(-24.5f, 21.5f, -17.0f, 24.5f), // North-East terrace corridor pocket beside 318
                new Hlp.R(-17.0f, 21.5f, -11.0f, 54.5f), // Main E-W corridor + NE terrace alcove (widened to u=-11.0!)
                new Hlp.R(-13.5f, 21.5f,  -7.2f, 23.5f), // Pocket south of WC-E-M / vending bay
                new Hlp.R(-24.5f,  3.5f,  -7.2f, 21.5f), // 319..322, WC-E-W, WC-E-M, East corridor (-17.2..-14.8)
                new Hlp.R(-13.5f, 23.5f,  19.0f, 28.0f), // East Lobby N-S corridor, EastLift, EastStair
                new Hlp.R( -7.2f,  5.5f,   3.5f, 18.4f), // 323-N aligned flush behind v=18.4 with 323
                new Hlp.R( -7.2f, 18.4f,   3.5f, 23.5f), // Open East Lobby alcove in front of 323-N & vending
                new Hlp.R(  3.5f,  5.5f,  19.0f, 23.5f), // 323 + EastLift/EastStair/SE lobby
                new Hlp.R(-11.0f, 28.0f,  -6.0f, 46.5f), // 301..305 pushed back (u0=-11.0, v1=46.5)
                new Hlp.R(-11.0f, 46.5f,  -6.5f, 49.0f), // Open2F3FStair 3F landing foyer
                new Hlp.R(-18.5f, 50.5f, -16.5f, 60.0f), // NW Terrace Exit inline lobby to 315/316 pillar
                new Hlp.R(-23.5f, 60.0f, -16.5f, 66.0f), // Room 316 wing pushed flush to v0=60.0
                new Hlp.R(-16.5f, 54.5f,  14.0f, 66.0f), // 315/314/313, WestStair, WestLift, WC-W + West N-S corridor
                new Hlp.R(-11.0f, 49.0f,  14.0f, 54.5f), // Open2F3FStair + 306..312 + recessed landing
            };

            var floorHoles = new[]
            {
                new Hlp.R(-28.0f, 43.0f, -17.0f, 50.5f), // 3F Void atrium flush to VoidTerraceStepWall
                new Hlp.R(-11.0f, 49.0f,  -6.5f, 54.0f), // Open2F3FStair vertical opening (4.5m x 5.0m)
                new Hlp.R( -6.0f, 24.5f,  -1.0f, 26.5f), // EastServiceStair vertical opening from 2F
                new Hlp.R( 13.0f, 18.4f,  17.0f, 25.5f), // EastStair shaft
                new Hlp.R(  0.0f, 59.4f,   3.6f, 66.0f), // WestStair shaft
            };
            var void3F = floorHoles[0];

            var uBreaks = new[] { -29f, -28f, -24.5f, -23.5f, -22.5f, -20f, -18.5f, -17.2f, -17f, -16.5f, -14.8f, -13.5f, -11f, -9.5f, -8.2f, -7.2f, -6.5f, -6f, -1f, 0f, 3.5f, 3.6f, 8.4f, 11.2f, 13f, 14f, 17f, 19f };
            var vBreaks = new[] { 3.5f, 5.5f, 11f, 13.5f, 17.5f, 18.4f, 21.5f, 23.5f, 24.5f, 25.5f, 26.5f, 28f, 32f, 36f, 39.5f, 43f, 46.5f, 49f, 50.5f, 52f, 54f, 54.5f, 57f, 59.4f, 60f, 66f };
            var floors = P.Group(root, "Floors");

            for (int i = 0; i < uBreaks.Length - 1; i++)
            {
                for (int j = 0; j < vBreaks.Length - 1; j++)
                {
                    float u0 = uBreaks[i], u1 = uBreaks[i + 1], v0 = vBreaks[j], v1 = vBreaks[j + 1];
                    float u = (u0 + u1) / 2f, v = (v0 + v1) / 2f;
                    if (!domains.Any(r => r.Contains(u, v))) continue;

                    var patch = new Hlp.R(u0, v0, u1, v1);
                    if (!floorHoles.Any(r => r.Contains(u, v)))
                    {
                        var slab = Hlp.Rect(floors, $"Floor_{i}_{j}", patch, -.09f, .18f, Hlp.tile);
                        slab.gameObject.AddComponent<BoxCollider>();
                    }

                    if (!void3F.Contains(u, v))
                        Hlp.Rect(roofs, $"Roof_{i}_{j}", patch, Hlp.StoreyRise - .05f, .10f, Hlp.white);
                }
            }

            Hlp.Rect(roofs, "Void3FSkylightGlass", void3F, Hlp.H + .05f, .04f, Hlp.glass);
            for (float v = 44.0f; v <= 51.0f; v += 2.0f)
                Hlp.Box(roofs, "Void3FSkylightMullion", Hlp.At(-22.5f, v, Hlp.H + .06f), new Vector3(.06f, .08f, 11.0f), Hlp.silver);

            var whiteCeilings = new[]
            {
                new Hlp.R(-18.5f, 50.5f, -16.5f, 60.0f), // NW Terrace Exit inline ceiling
                new Hlp.R(-16.5f, 54.5f,  14.0f, 59.4f), // West N-S corridor + 313/314 + WC-W approach
                new Hlp.R(-16.5f, 59.4f,  -9.5f, 60.0f), // 315/316 recessed soffit
                new Hlp.R(-11.0f, 46.5f,  -6.5f, 49.0f), // Open2F3FStair 3F landing ceiling
                new Hlp.R(-17.2f,  3.5f, -14.8f, 21.5f), // East 319..322 corridor
                new Hlp.R(-17.0f, 21.5f, -11.0f, 24.5f), // Main E corridor transition
                new Hlp.R( -7.2f, 18.4f,   8.0f, 23.5f), // Open East Lobby in front of 323-N & 323
                new Hlp.R( -7.2f, 23.5f,   3.5f, 28.0f), // East lobby north of EastLift
                new Hlp.R(  3.5f, 18.4f,   8.0f, 23.5f), // 323 entrance corridor north of EastLift
                new Hlp.R(  3.5f, 23.5f,  19.0f, 28.0f), // East lobby beside EastLift/EastStair/323
                new Hlp.R( 17.0f, 18.4f,  19.0f, 23.5f), // SE corner beside EastStair
            };
            foreach (var r in whiteCeilings)
                Hlp.Rect(roofs, "WhiteCorridorCeiling", r, Hlp.H + .05f, .10f, Hlp.white);

            Hlp.Slats(roofs, new Hlp.R(-17.0f, 24.5f, -11.0f, 54.5f), Hlp.H, "3F_MainLobby");
            Hlp.Slats(roofs, new Hlp.R(-24.5f, 21.5f, -17.0f, 24.5f), Hlp.H, "3F_NorthAlcoveSlats");
            Hlp.Slats(roofs, new Hlp.R(-11.0f, 49.0f,  -6.5f, 54.5f), Hlp.H, "3F_OpenStairSlats");
            Hlp.Slats(roofs, new Hlp.R(-11.0f, 21.5f,  -7.2f, 28.0f), Hlp.H, "3F_EastLobbyHead");

            // NW Terrace Exit inline with 315/316 NW Pillar (u=-18.5), with 2 clear glass bays left & 2 clear glass bays right of double door!
            Hlp.Box(architecture, "NWCornerPillar", Hlp.At(-18.50f, 59.72f, Hlp.H / 2f), new Vector3(.56f, Hlp.H, .56f), Hlp.white, true);
            Hlp.LockedExitFacade(architecture, "NorthWestTerraceExit", Hlp.At(-18.50f, 55.00f), 180, 9.0f, "3F", "테라스");
            Hlp.Wall(architecture, "VoidTerraceStepWall", Hlp.At(-17.75f, 50.5f), 90, 1.5f, "3F", glazed: true, frosted: true);

            // VoidTerraceGlazing: 4-bay long FROSTED glass curtain wall (NO exit door!) + Pillar + Recycling bins per real 3F photo
            Hlp.Box(architecture, "VoidTerracePillar", Hlp.At(-17.0f, 50.5f, Hlp.H / 2f), new Vector3(.56f, Hlp.H, .56f), Hlp.white, true);
            Hlp.Wall(architecture, "VoidTerraceGlazing", Hlp.At(-17.0f, 46.75f), 180, 7.5f, "3F", glazed: true, frosted: true);
            Hlp.Wall(architecture, "VoidEastSideWall", Hlp.At(-22.5f, 50.5f), 90, 11.0f, "3F", glazed: true, frosted: true);
            Hlp.Wall(architecture, "VoidNorthGlazingWall", Hlp.At(-28.0f, 46.75f), 180, 7.5f, "3F", glazed: true, frosted: true);
            Hlp.Wall(architecture, "NorthVoidEastStep", Hlp.At(-28.5f, 43.0f), 90, 1.0f, "3F");
            Hlp.LockedExitFacade(architecture, "EastMainCorridorExit", Hlp.At(-24.5f, 23.0f), 180, 3.0f, "3F", "테라스");
            Hlp.Wall(architecture, "EastAlcove318Side", Hlp.At(-20.75f, 24.5f), 90, 7.5f, "3F");
            Hlp.Wall(architecture, "EastBranchNorthStep", Hlp.At(-17.10f, 21.5f), -90, 0.20f, "3F", solid: Hlp.brick);
            Hlp.Wall(architecture, "EastWingEndWall", Hlp.At(-16.0f, 3.5f), -90, 2.4f, "3F", solid: Hlp.white);
            Hlp.Wall(architecture, "EastTerraceCourtyardWall", Hlp.At(5.5f, 28.0f), 90, 27.0f, "3F");
            Hlp.LockedExitFacade(architecture, "EastLiftSouthExit", Hlp.At(19.0f, 23.75f), 0, 8.5f, "3F", "비상구");
            Hlp.Wall(architecture, "SouthEastStairFill", Hlp.At(18.0f, 18.4f), -90, 2.0f, "3F");
            Hlp.Wall(architecture, "SECornerCloseV", Hlp.At(19.0f, 18.95f), 0, 1.1f, "3F");
            Hlp.LockedExitFacade(architecture, "SouthWestCorridorExit", Hlp.At(14.0f, 56.95f), 0, 4.9f, "3F", "테라스");
            Hlp.Wall(architecture, "SouthWestStep312", Hlp.At(14.0f, 54.5f), 0, 0.01f, "3F");
            Hlp.Wall(architecture, "OpenStair306SouthCorner", Hlp.At(-6.5f, 48.5f), 0, 4.0f, "3F");
            Hlp.Wall(architecture, "OpenStair305ReturnStub", Hlp.At(-6.25f, 46.5f), -90, 0.50f, "3F");
            Hlp.Box(architecture, "OpenStairEastHeaderApron", Hlp.At(-6.5f, 48.5f, (Hlp.H + Hlp.StoreyRise) / 2f), new Vector3(4.1f, Hlp.StoreyRise - Hlp.H, .13f), Hlp.white, true);
            Hlp.Box(architecture, "OpenStairFoyerRoofCover", Hlp.At(-8.75f, 47.75f, Hlp.H + .05f), new Vector3(2.5f, .10f, 4.5f), Hlp.white);
            Hlp.Wall(architecture, "EastLobbyBrickReturn", Hlp.At(-7.2f, 19.95f), 0, 3.1f, "3F", solid: Hlp.brick);
            Hlp.Wall(architecture, "EastLobbyBrickTail", Hlp.At(-7.2f, 21.5f), -90, 0.01f, "3F", solid: Hlp.brick);

            Hlp.VoidGuard(details, new Hlp.R(-28.0f, 43.0f, -17.0f, 50.5f), skipU1: true, skipV1: true);

            // Open black horizontal-bar steel railing around Open2F3FStair 3F shaft (U0, V1, U1, V0_Drop; V0 left half open for TopTactilePad!) & EastServiceStair 3F hole
            void AddSteelBarRailing(string n, Vector3 a, Vector3 b)
            {
                var rg = P.Group(details, n);
                Vector3 diff = b - a;
                float len = diff.magnitude;
                rg.localPosition = (a + b) / 2f;
                rg.localRotation = Quaternion.LookRotation(diff.normalized);
                foreach (float barY in new[] { .26f, .52f, .78f, 1.04f })
                    Hlp.Box(rg, "Bar_" + barY, new Vector3(0, barY, 0), new Vector3(.032f, .028f, len), Hlp.black);
                int posts = Mathf.Max(2, Mathf.CeilToInt(len / 1.0f));
                for (int k = 0; k <= posts; k++)
                    Hlp.Box(rg, "Post_" + k, new Vector3(0, .52f, Mathf.Lerp(-len / 2f, len / 2f, k / (float)posts)), new Vector3(.038f, 1.04f, .038f), Hlp.black);
                var col = rg.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0, .55f, 0);
                col.size = new Vector3(.13f, 1.10f, len);
                rg.gameObject.layer = Hlp.obstacle;
            }
            AddSteelBarRailing("OpenStairRailU0",      Hlp.At(-11.0f, 49.0f), Hlp.At(-11.0f, 54.0f));
            AddSteelBarRailing("OpenStairRailV1",      Hlp.At(-11.0f, 54.0f), Hlp.At( -6.5f, 54.0f));
            AddSteelBarRailing("OpenStairRailU1",      Hlp.At( -6.5f, 49.0f), Hlp.At( -6.5f, 54.0f));
            AddSteelBarRailing("OpenStairRailV0_Drop", Hlp.At(-8.75f, 49.0f), Hlp.At( -6.5f, 49.0f));
            AddSteelBarRailing("EastServiceRailV0",    Hlp.At( -6.0f, 24.5f), Hlp.At( -1.0f, 24.5f));
            AddSteelBarRailing("EastServiceRailV1",    Hlp.At( -6.0f, 26.5f), Hlp.At( -1.0f, 26.5f));
            AddSteelBarRailing("EastServiceRailU1",    Hlp.At( -1.0f, 24.5f), Hlp.At( -1.0f, 26.5f));
        }

        static void Rooms(GameObject basement)
        {
            // East wing (319..322 dual doors + long frosted glass curtain wall per photo; 323-N aligned flush behind v=18.4!)
            void DualDoorFrostedFront(string code, float midV, float halfLen, float wallU, string faceName, float yaw)
            {
                var r = architecture.Find("Room" + code);
                var oldF = r.Find(faceName);
                if (oldF) Object.DestroyImmediate(oldF.gameObject);
                var f = Hlp.Face(r, faceName, Hlp.At(wallU, midV), yaw);
                Hlp.Panel(f, "EndA", -halfLen, -halfLen + .25f, glazed: false);
                var d1 = P.Group(f, "Door_" + code + "_Front");
                d1.localPosition = new Vector3(-halfLen + .75f, 0, 0);
                Hlp.Door(d1, "3F", code, "첨단강의실", "SW Lecture Room", 1.0f, false, glazedWall: false, addPlaque: true);
                Hlp.Panel(f, "GlassMid", -halfLen + 1.25f, halfLen - 1.25f, glazed: true, frosted: true);
                var d2 = P.Group(f, "Door_" + code + "_Back");
                d2.localPosition = new Vector3(halfLen - .75f, 0, 0);
                Hlp.Door(d2, "3F", code, "첨단강의실", "SW Lecture Room", 1.0f, false, glazedWall: false, addPlaque: false);
                Hlp.Panel(f, "EndB", halfLen - .25f, halfLen, glazed: false);
            }
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "320", new Hlp.R(-24.5f, 3.5f, -17.2f, 11.0f), "u1", "첨단강의실", "SW Lecture Room");
            DualDoorFrostedFront("320", 7.25f, 3.75f, -17.2f, "U1", 0);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "319", new Hlp.R(-24.5f, 11.0f, -17.2f, 17.5f), "u1", "첨단강의실", "SW Lecture Room");
            DualDoorFrostedFront("319", 14.25f, 3.25f, -17.2f, "U1", 0);
            Hlp.Room(architecture, roofs, "3F", "WC-E-W", new Hlp.R(-24.5f, 17.5f, -17.2f, 21.5f), "u1", "여자 화장실", "Women");
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "322", new Hlp.R(-14.8f, 3.5f, -8.2f, 11.0f), "u0", "첨단강의실", "SW Lecture Room");
            DualDoorFrostedFront("322", 7.25f, 3.75f, -14.8f, "U0", 180);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "321", new Hlp.R(-14.8f, 11.0f, -8.2f, 17.5f), "u0", "첨단강의실", "SW Lecture Room");
            DualDoorFrostedFront("321", 14.25f, 3.25f, -14.8f, "U0", 180);
            Hlp.Room(architecture, roofs, "3F", "WC-E-M", new Hlp.R(-14.8f, 17.5f, -7.2f, 21.5f), "v1", "남자 화장실", "Men", doorOffset: -2.9f);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", "323-N", new Hlp.R(-7.2f, 5.5f, 3.5f, 18.4f), "v1", "세미나실", "Seminar Annex", glaze: true, frosted: true, tableCount: 2);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "323", new Hlp.R(3.5f, 5.5f, 19.0f, 18.4f), "v1", "첨단강의실", "SW Lecture Room", doubleDoor: true);
            var r323V1 = architecture.Find("Room323/V1");
            if (r323V1) Object.DestroyImmediate(r323V1.gameObject);
            Hlp.Wall(architecture.Find("Room323"), "V1", Hlp.At(11.25f, 18.4f), 90, 15.5f, "3F", "323", "첨단강의실", "SW Lecture Room", doorOffset: -5.5f, doubleDoor: true);

            // Grand lecture hall 318 (12m deep! -29..-17, v=24.5..43.0) & 301..305 pushed back (-11.0..-6.0)
            Split318(architecture, roofs, details);
            // 301..305 pushed back (u0=-11.0f, v1=46.5f) to widen the main 3F corridor cleanly in line with Open2F3FStair!
            Hlp.UtilityOrServerRoom(architecture, roofs, "3F", "301", new Hlp.R(-11.0f, 28.0f, -6.0f, 32.0f), "u0", "창고", "Storage", racks: false, locked: true);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "302", new Hlp.R(-11.0f, 32.0f, -6.0f, 36.0f), "u0", "첨단강의실", "SW Lecture Room", glazed: true, sideEntry: true);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", "303", new Hlp.R(-11.0f, 36.0f, -6.0f, 39.5f), "u0", "SW Help Desk", "SW Help Desk", glaze: true);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", "304", new Hlp.R(-11.0f, 39.5f, -6.0f, 43.0f), "u0", "워크샵실", "Workshop Room", glaze: true);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", "305", new Hlp.R(-11.0f, 43.0f, -6.0f, 46.5f), "u0", "프로젝트실", "SW Project Room", glaze: true);

            // West wing: 313 & 314 FLUSH at v0=59.4f (aligning with WestLift core), 315 & 316 recessed at v0=60.0f inline to NW Pillar (u=-18.5f)!
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", "316", new Hlp.R(-23.5f, 60.0f, -16.5f, 66.0f), "v0", "PC실습실", "PC Lab", glaze: true, frosted: true, doorOffset: 2.9f);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "315", new Hlp.R(-16.5f, 60.0f,  -9.5f, 66.0f), "v0", "프로그래밍실습실", "Programming Lab", glazed: true, computers: true);
            var r315 = architecture.Find("Room315");
            var old315V0 = r315.Find("V0");
            if (old315V0) Object.DestroyImmediate(old315V0.gameObject);
            var v0_315 = Hlp.Face(r315, "V0", Hlp.At(-13.0f, 60.0f), -90);
            Hlp.Panel(v0_315, "PierLeft", -3.50f, -2.95f, glazed: false);
            Hlp.Panel(v0_315, "FrostedBay5", -2.95f, 1.85f, glazed: true, frosted: true);
            var d315 = P.Group(v0_315, "Door_315");
            d315.localPosition = new Vector3(2.35f, 0, 0);
            Hlp.Door(d315, "3F", "315", "프로그래밍실습실", "Programming Lab", 1.0f, false, glazedWall: false, addPlaque: true);
            Hlp.Panel(v0_315, "RightGapGlass", 2.85f, 3.50f, glazed: true, frosted: true);
            var r316 = architecture.Find("Room316");
            var old316V0 = r316.Find("V0");
            if (old316V0) Object.DestroyImmediate(old316V0.gameObject);
            var v0_316 = Hlp.Face(r316, "V0", Hlp.At(-20.0f, 60.0f), -90);
            var d316 = P.Group(v0_316, "Door_316");
            d316.localPosition = new Vector3(-2.90f, 0, 0);
            Hlp.Door(d316, "3F", "316", "PC실습실", "PC Lab", 1.0f, false, glazedWall: false, addPlaque: true);
            Hlp.Panel(v0_316, "SolidExtWall", -2.40f, 3.50f, glazed: false);

            Hlp.TeachingRoom(architecture, roofs, details, "3F", "314", new Hlp.R( -9.5f, 59.4f,  -3.5f, 66.0f), "v0", "PC실습실", "PC Lab", glazed: true, computers: true);
            var r314 = architecture.Find("Room314");
            var old314V0 = r314.Find("V0");
            if (old314V0) Object.DestroyImmediate(old314V0.gameObject);
            var v0_314 = Hlp.Face(r314, "V0", Hlp.At(-6.5f, 59.4f), -90);
            Hlp.Panel(v0_314, "SolidLeftHalf", -3.00f, -.20f, glazed: false);
            var d314 = P.Group(v0_314, "Door_314");
            d314.localPosition = new Vector3(.30f, 0, 0);
            Hlp.Door(d314, "3F", "314", "PC실습실", "PC Lab", 1.0f, false, glazedWall: false, addPlaque: true);
            Hlp.Panel(v0_314, "FrostedRightHalf", .80f, 3.00f, glazed: true, frosted: true);

            Hlp.UtilityOrServerRoom(architecture, roofs, "3F", "313", new Hlp.R(-3.5f, 59.4f, 0.0f, 66.0f), "v0", "창고", "Storage", racks: false, locked: true);
            Hlp.Room(architecture, roofs, "3F", "WC-W-M", new Hlp.R(8.4f, 59.4f, 11.2f, 66.0f), "v0", "남자 화장실", "Men");
            Hlp.Room(architecture, roofs, "3F", "WC-W-W", new Hlp.R(11.2f, 59.4f, 14.0f, 66.0f), "v0", "여자 화장실", "Women");

            // 7 Project rooms 306..312 along West corridor (v=50.5..54.5, u=-6.5..14.0) with frosted glazing per 3F corridor photo
            for (int i = 0; i < 7; i++)
            {
                string code = (306 + i).ToString();
                float u0 = -6.5f + i * 2.93f, u1 = u0 + 2.93f;
                Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", code, new Hlp.R(u0, 50.5f, u1, 54.5f), "v1", "프로젝트실", "SW Project Room", glaze: true, frosted: true);
            }

            Hlp.MatchBasementRestrooms(basement, architecture, "3F",
                new[] { "WC-E-W", "WC-E-M", "WC-W-M", "WC-W-W" },
                new[]
                {
                    new Hlp.R(-24.5f, 17.5f, -17.2f, 21.5f),
                    new Hlp.R(-14.8f, 17.5f,  -7.2f, 21.5f),
                    new Hlp.R(  8.4f, 59.4f,  11.2f, 66.0f),
                    new Hlp.R( 11.2f, 59.4f,  14.0f, 66.0f),
                },
                new[] { "U1", "V1", "V0", "V0" });

            // Crisp white corridor inside 319..322 + red brick portal & vending backdrop at v=21.5 per 3F lobby photo (no overlapping corner cubes)
            foreach (var (roomName, wallName, trimAt) in new[] { ("RoomWC-E-W", "U1", -17.2f), ("RoomWC-E-M", "U0", -14.8f) })
            {
                var room = architecture.Find(roomName);
                var oldW = room.Find(wallName);
                if (oldW) Object.DestroyImmediate(oldW.gameObject);
                Hlp.Wall(room, wallName, Hlp.At(trimAt, 19.435f), wallName == "U1" ? 0 : 180, 3.87f, "3F", solid: Hlp.white);
            }
            var wcEMU1Wall = architecture.Find("RoomWC-E-M/U1/Wall");
            if (wcEMU1Wall) wcEMU1Wall.GetComponent<Renderer>().sharedMaterial = Hlp.white;
            var wcEWV1 = architecture.Find("RoomWC-E-W/V1");
            if (wcEWV1)
            {
                var roomEW = wcEWV1.parent;
                Object.DestroyImmediate(wcEWV1.gameObject);
                var splitEW = Hlp.Face(roomEW, "V1", Hlp.At(-20.85f, 21.5f), 90);
                Hlp.Panel(splitEW, "AlcoveWhite", -3.65f, 0.85f, glazed: false, solid: Hlp.white);
                Hlp.Panel(splitEW, "PortalBrickPier", 0.85f, 3.65f, glazed: false, solid: Hlp.brick);
            }
            var wcEMV1 = architecture.Find("RoomWC-E-M/V1");
            if (wcEMV1)
            {
                foreach (string bName in new[] { "Left", "Right", "Door_WC-E-M/OpaqueTransom" })
                {
                    var bt = wcEMV1.Find(bName);
                    if (bt) bt.GetComponent<Renderer>().sharedMaterial = Hlp.brick;
                }
                foreach (string wName in new[] { "RestroomReveal-1", "RestroomReveal1", "RestroomTransom" })
                {
                    var wt = wcEMV1.Find(wName);
                    if (wt) wt.GetComponent<Renderer>().sharedMaterial = Hlp.white;
                }
            }

            // East & West Elevators + Stairwells (aligned vertically with B1, 1F, 2F)
            Hlp.CopyNorthElevatorHall(basement, architecture, roofs, details, "3F", "3");
            Hlp.BuildNorthStairwellShell(details, "3F", new Hlp.R(13, 18.4f, 17, 25.5f), withCeiling: true);
            Hlp.CopySouthElevatorAndStairwell(basement, architecture, details, "3F", "3", buildCeiling: true);

            // Per 3F real photo & floorplan: SouthStairwell (계단실) opens INSIDE WestLift hall facing LeftWallElevator (+u), while v=59.4 outer face is a continuous solid wall!
            var southHall3F = architecture.Find("SouthElevatorHall");
            var coreLeft3F = southHall3F ? southHall3F.Find("CoreLeftWall") : null;
            if (coreLeft3F) Object.DestroyImmediate(coreLeft3F.gameObject);
            if (southHall3F)
            {
                const float lx = -4.32f / 2f + .06f, sw3 = 3.528f;
                Hlp.Box(southHall3F, "CoreLeftFront", new Vector3(lx, Hlp.H / 2f, .57f), new Vector3(.12f, Hlp.H, 1.14f), Hlp.white, true);
                Hlp.Box(southHall3F, "CoreLeftBack",  new Vector3(lx, Hlp.H / 2f, 5.32f), new Vector3(.12f, Hlp.H, 1.32f), Hlp.white, true);
                Hlp.Box(southHall3F, "CoreLeftLintel",new Vector3(lx, (2.60f + Hlp.H) / 2f, 2.90f), new Vector3(.12f, Hlp.H - 2.60f, sw3), Hlp.white, true);
            }
            foreach (string rm in new[] { "WestStairOuterFill", "WestStairInnerFill", "WestCoreDivider" })
            {
                var old = architecture.Find(rm);
                if (old) Object.DestroyImmediate(old.gameObject);
            }
            Hlp.Wall(architecture, "WestStairCloseV0", Hlp.At(1.92f, 59.40f), -90, 3.84f, "3F", solid: Hlp.white);
            var stair3F = details.Find("SouthStairwell");
            if (stair3F)
            {
                stair3F.localPosition = Hlp.At(3.96f, 62.30f);
                stair3F.localRotation = Quaternion.identity;
                var sdGroup = stair3F.Find("StairDoor");
                if (sdGroup) sdGroup.localPosition = Vector3.zero;
                const float sd3 = 3.84f, sh3 = 4.46f, sw3 = 3.528f;
                foreach (string wName in new[] { "LeftWall", "RightWall", "BackWall", "StairwellCeiling" })
                {
                    var w = stair3F.Find(wName);
                    if (w) Object.DestroyImmediate(w.gameObject);
                }
                Hlp.Box(stair3F, "LeftWall",  new Vector3(-sw3 / 2f + .06f, sh3 / 2f, (sd3 + .12f) / 2f), new Vector3(.12f, sh3, sd3 - .12f), Hlp.white, true);
                Hlp.Box(stair3F, "RightWall", new Vector3( sw3 / 2f - .06f, sh3 / 2f, (sd3 + .12f) / 2f), new Vector3(.12f, sh3, sd3 - .12f), Hlp.white, true);
                Hlp.Box(stair3F, "BackWall",  new Vector3(0, sh3 / 2f, sd3 - .06f), new Vector3(sw3 - .24f, sh3, .12f), Hlp.white, true);
                Hlp.Box(stair3F, "StairwellCeiling", new Vector3(0, sh3 + .05f, sd3 / 2f), new Vector3(sw3, .1f, sd3), Hlp.white);
            }
        }

        static void Fixtures(GameObject basement)
        {
            // East Lobby brick wall fixtures left-to-right matching 3F photo: Water Purifier, DirectoryBoard3F over WoodRecyclingStation, White + Green Vending, Yellow Stand Banner
            var purifier = Hlp.Face(details, "WaterPurifier3F", Hlp.At(-12.55f, 21.74f, 0f), 90);
            Hlp.Box(purifier, "Body", new Vector3(0, .58f, 0), new Vector3(.34f, 1.16f, .36f), Hlp.white, true);
            Hlp.Box(purifier, "NozzleBay", new Vector3(0, .78f, -.18f), new Vector3(.26f, .24f, .02f), Hlp.silver);
            Hlp.Box(purifier, "TopAccent", new Vector3(0, 1.08f, -.185f), new Vector3(.34f, .10f, .01f), Hlp.navy);

            var dir3 = Hlp.Face(details, "DirectoryBoard3F", Hlp.At(-11.00f, 21.56f, 0f), 90);
            Hlp.Box(dir3, "Frame", new Vector3(0, 1.66f, -.012f), new Vector3(1.78f, .92f, .024f), Hlp.white);
            Hlp.Box(dir3, "Header", new Vector3(0, 2.04f, -.026f), new Vector3(1.72f, .14f, .008f), Hlp.navy);
            Hlp.Label(dir3, "Title", "컨버전스홀  3F  층별 안내", new Vector3(-.42f, 2.04f, -.034f), new Vector2(.84f, .10f), Color.white, 64, TextAnchor.MiddleLeft);
            Hlp.Label(dir3, "Rooms", "318 첨단강의실 / 301-312 프로젝트실 / 314-316 실습실 / 319-323 강의실", new Vector3(0, 1.56f, -.030f), new Vector2(1.62f, .64f), new Color(.14f, .16f, .20f), 44, TextAnchor.UpperLeft);

            var src = basement.transform.Find("Landmarks/BluebellAmenities");
            if (src)
            {
                var amen = P.Group(details, "EastLobbyAmenities3F");
                var bins = UnityEngine.Object.Instantiate(src.Find("WoodRecyclingStation").gameObject, amen);
                bins.name = "WoodRecyclingStation";
                bins.transform.localPosition = Hlp.At(-11.00f, 21.84f, 0f);
                bins.transform.localRotation = Quaternion.Euler(0, 90, 0);

                var whiteVm = UnityEngine.Object.Instantiate(src.Find("WhiteVendingMachine").gameObject, amen);
                whiteVm.name = "WhiteVendingMachine";
                whiteVm.transform.localPosition = Hlp.At(-9.35f, 21.92f, 0f);
                whiteVm.transform.localRotation = Quaternion.Euler(0, 90, 0);

                var greenVm = UnityEngine.Object.Instantiate(src.Find("GreenVendingMachine").gameObject, amen);
                greenVm.name = "GreenVendingMachine";
                greenVm.transform.localPosition = Hlp.At(-8.20f, 21.92f, 0f);
                greenVm.transform.localRotation = Quaternion.Euler(0, 90, 0);

                var voidBins = UnityEngine.Object.Instantiate(src.Find("WoodRecyclingStation").gameObject, details);
                voidBins.name = "VoidTerraceRecycling";
                voidBins.transform.localPosition = Hlp.At(-16.55f, 49.0f, 0f);
                voidBins.transform.localRotation = Quaternion.identity;
            }

            var rdStand = Hlp.Face(details, "EastLobbyStandBanner3F", Hlp.At(-7.32f, 22.45f, 0f), 110);
            Hlp.Box(rdStand, "Base", new Vector3(0, .02f, 0), new Vector3(.52f, .04f, .30f), Hlp.black);
            Hlp.Box(rdStand, "Board", new Vector3(0, .88f, 0), new Vector3(.52f, 1.62f, .025f), Hlp.yellow, true);
            Hlp.Label(rdStand, "Title", "R&D 공고 안내\nOPEN", new Vector3(0, 1.15f, -.02f), new Vector2(.46f, .60f), new Color(.10f, .12f, .16f), 36);

            Hlp.AddEscapePlanSign(details, "EscapePlan3F_WestLift", Hlp.At(2.85f, 59.32f), -90, "3F");
            Hlp.AddEscapePlanSign(details, "EscapePlan3F_EastLift", Hlp.At(12.32f, 25.56f), 90, "3F");
            Hlp.Box(details, "EastServiceTopTactile", Hlp.At(-6.20f, 25.5f, .004f), new Vector3(1.94f, .008f, .34f), Hlp.yellow);
            Hlp.StairMouthGuard(details, "EastService3FMouthGuard", Hlp.At(-6.0f, 25.5f), 0f, 2.0f);

            // Open 318..EastLift slatted corridor & NW Wing downlights (no temporary REGISTRATION booth per user)
            for (float v = 26f; v <= 50f; v += 3.5f) Hlp.Downlight(details, -14.0f, v, onNavy: true);
            for (float v = 5f; v <= 20f; v += 3.5f) Hlp.Downlight(details, -16.0f, v);
            for (float u = -18f; u <= 13f; u += 4.0f) Hlp.Downlight(details, u, 55.8f);
        }

        static void Split318(Transform architecture, Transform roofs, Transform details)
        {
            var r = new Hlp.R(-29.0f, 24.5f, -17.0f, 43.0f);
            float midV = 33.75f;
            foreach (var (code, v0, v1) in new[] { ("318-1", midV, r.v1), ("318-2", r.v0, midV) })
            {
                Hlp.TeachingRoom(architecture, roofs, details, "3F", code, new Hlp.R(r.u0, v0, r.u1, v1), "u1", "첨단강의실", "SW Lecture Room");
                var frontWall = architecture.Find("Room" + code + "/U1");
                if (frontWall) Object.DestroyImmediate(frontWall.gameObject);
                var divider = architecture.Find("Room" + code + (code == "318-1" ? "/V0" : "/V1"));
                if (divider) Object.DestroyImmediate(divider.gameObject);
            }

            // Accordion folding-partition stubs at ends (leaving open 8m walkthrough in the center matching dotted line on plan)
            Hlp.Wall(architecture, "318DividerNorthNib", Hlp.At(-28.0f, midV), 90, 2.0f, "3F");
            Hlp.Wall(architecture, "318DividerSouthNib", Hlp.At(-18.0f, midV), 90, 2.0f, "3F");

            float totalW = r.v1 - r.v0;
            var lobbyFace = Hlp.Face(architecture, "318CorridorFront", Hlp.At(r.u1, (r.v0 + r.v1) / 2f), 0);
            float[] doorOffsets = { -totalW * .38f, -totalW * .12f, totalW * .12f, totalW * .38f };
            string[] doorCodes = { "318-1", "318-1", "318-2", "318-2" };
            float cursor = -totalW / 2f;
            for (int i = 0; i < doorOffsets.Length; i++)
            {
                float half = .55f;
                Hlp.Panel(lobbyFace, "Seg" + i, cursor, doorOffsets[i] - half, false);
                var d = P.Group(lobbyFace, "Door_" + doorCodes[i] + "_" + i);
                d.localPosition = new Vector3(doorOffsets[i], 0, 0);
                Hlp.Door(d, "3F", doorCodes[i], "첨단강의실", "SW Lecture Room", 1.0f);
                cursor = doorOffsets[i] + half;
            }
            Hlp.Panel(lobbyFace, "SegEnd", cursor, totalW / 2f, false);
        }
    }
}
