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
                new Hlp.R(-28.0f, 43.0f, -17.0f, 52.0f), // Void3F atrium
                new Hlp.R(-17.0f, 21.5f, -13.5f, 54.5f), // Main E-W corridor + NE terrace alcove
                new Hlp.R(-24.5f,  3.5f,  -8.2f, 21.5f), // 319..322, WC-E-W, WC-E-M, East corridor (-17.2..-14.8)
                new Hlp.R(-13.5f, 23.5f,  19.0f, 28.0f), // East Lobby N-S corridor, EastLift, EastStair
                new Hlp.R( -8.2f, 13.5f,   3.5f, 23.5f), // 323-N annex
                new Hlp.R(  3.5f,  5.5f,  19.0f, 23.5f), // 323 + EastLift/EastStair/SE lobby
                new Hlp.R(-13.5f, 28.0f,  -8.0f, 49.0f), // 301..305 flush with OpenStair v=49.0
                new Hlp.R(-20.0f, 54.5f, -17.0f, 58.0f), // NW Terrace Exit alcove
                new Hlp.R(-23.5f, 54.5f,  14.0f, 66.0f), // 314..316, 313, WestStair, WestLift, WC-W-M, WC-W-W + West N-S corridor
                new Hlp.R(-11.0f, 49.0f,  14.0f, 54.5f), // Open2F3FStair + 306..312 + recessed landing v=53..54.5
            };

            var floorHoles = new[]
            {
                new Hlp.R(-28.0f, 43.0f, -17.0f, 52.0f), // 3F Void atrium
                new Hlp.R(-10.5f, 49.0f,  -6.5f, 53.0f), // Open2F3FStair vertical opening
                new Hlp.R( 13.0f, 18.4f,  17.0f, 25.5f), // EastStair shaft
                new Hlp.R(  0.0f, 59.4f,   3.6f, 66.0f), // WestStair shaft
            };
            var void3F = floorHoles[0];

            var uBreaks = new[] { -29f, -28f, -24.5f, -23.5f, -20f, -17.2f, -17f, -14.8f, -13.5f, -11f, -10.5f, -8.2f, -8f, -7f, -6.5f, 0f, 3.5f, 3.6f, 8.4f, 11.2f, 13f, 14f, 17f, 19f };
            var vBreaks = new[] { 3.5f, 5.5f, 11f, 13.5f, 17.5f, 18.4f, 21.5f, 23.5f, 24.5f, 25.5f, 28f, 43f, 49f, 50.5f, 52f, 53f, 54.5f, 56.5f, 58f, 59.4f, 66f };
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
                new Hlp.R(-20.0f, 54.5f,  14.0f, 58.0f), // West N-S corridor + NW Terrace alcove + WC-W approach
                new Hlp.R(-17.0f, 52.0f, -13.5f, 54.5f), // West main junction beside Void3F
                new Hlp.R(-13.5f, 49.0f, -10.5f, 54.5f), // OpenStair north open corridor
                new Hlp.R(-11.0f, 49.0f,  -6.5f, 54.5f), // Open2F3FStair enclosed ceiling & recessed landing
                new Hlp.R(-17.2f,  3.5f, -14.8f, 21.5f), // East 319..322 corridor
                new Hlp.R(-17.0f, 21.5f, -13.5f, 24.5f), // Brick Portal approach
                new Hlp.R(  0.0f, 58.0f,   8.4f, 59.4f), // Open lobby outside WestStair & WestLift
                new Hlp.R(  3.6f, 59.4f,   8.4f, 66.0f), // Top cap over WestLift block
                new Hlp.R( -8.2f, 23.5f,   3.5f, 28.0f), // East lobby north of EastLift
                new Hlp.R(  3.5f, 23.5f,  19.0f, 28.0f), // East lobby beside EastLift/EastStair/323
                new Hlp.R( 17.0f, 18.4f,  19.0f, 23.5f), // SE corner beside EastStair
            };
            foreach (var r in whiteCeilings)
                Hlp.Rect(roofs, "WhiteCorridorCeiling", r, Hlp.H + .05f, .10f, Hlp.white);

            Hlp.Slats(roofs, new Hlp.R(-17.0f, 24.5f, -13.5f, 52.0f), Hlp.H, "3F_MainLobby");
            Hlp.Slats(roofs, new Hlp.R(-13.5f, 23.5f,  -8.2f, 28.0f), Hlp.H, "3F_EastLobbyHead");

            // Exterior facades & closures
            Hlp.LockedExitFacade(architecture, "NorthWestTerraceExit", Hlp.At(-20.0f, 56.25f), 180, 3.5f, "3F", "테라스");
            Hlp.Wall(architecture, "NWTerraceEastWall", Hlp.At(-18.5f, 54.5f), -90, 3.0f, "3F");
            Hlp.Wall(architecture, "VoidWestCornerWall", Hlp.At(-17.0f, 53.25f), 180, 2.5f, "3F");
            Hlp.LockedExitFacade(architecture, "VoidTerraceGlazing", Hlp.At(-17.0f, 47.5f), 180, 9.0f, "3F", "테라스");
            Hlp.Wall(architecture, "VoidEastSideWall", Hlp.At(-22.5f, 52.0f), 90, 11.0f, "3F", glazed: true);
            Hlp.Wall(architecture, "VoidNorthGlazingWall", Hlp.At(-28.0f, 47.5f), 180, 9.0f, "3F", glazed: true);
            Hlp.Wall(architecture, "NorthVoidEastStep", Hlp.At(-28.5f, 43.0f), 90, 1.0f, "3F");
            Hlp.LockedExitFacade(architecture, "EastMainCorridorExit", Hlp.At(-17.0f, 23.0f), 180, 3.0f, "3F", "테라스");
            Hlp.Wall(architecture, "EastBranchNorthStep", Hlp.At(-17.1f, 21.5f), -90, 0.2f, "3F");
            Hlp.Wall(architecture, "EastBranchSouthStep", Hlp.At(-14.15f, 21.5f), -90, 1.3f, "3F");
            Hlp.LockedExitFacade(architecture, "EastWingEndExit", Hlp.At(-16.0f, 3.5f), -90, 2.4f, "3F", "비상구");
            Hlp.LockedExitFacade(architecture, "EastTerraceCourtyardWall", Hlp.At(5.5f, 28.0f), 90, 27.0f, "3F", "옥상정원");
            Hlp.LockedExitFacade(architecture, "EastLiftSouthExit", Hlp.At(19.0f, 23.75f), 0, 8.5f, "3F", "비상구");
            Hlp.Wall(architecture, "SouthEastStairFill", Hlp.At(18.0f, 18.4f), -90, 2.0f, "3F");
            Hlp.Wall(architecture, "SECornerCloseV", Hlp.At(19.0f, 18.95f), 0, 1.1f, "3F");
            Hlp.LockedExitFacade(architecture, "SouthWestCorridorExit", Hlp.At(14.0f, 56.25f), 0, 3.5f, "3F", "테라스");
            Hlp.Wall(architecture, "SouthWestStep312", Hlp.At(14.0f, 54.5f), 0, 0.01f, "3F");
            Hlp.Wall(architecture, "OpenStairEastWall", Hlp.At(-7.25f, 49.0f), -90, 1.5f, "3F");
            Hlp.Wall(architecture, "OpenStair306SouthCorner", Hlp.At(-6.5f, 49.75f), 0, 1.5f, "3F");
            Hlp.Wall(architecture, "EastLobbyNorthGap", Hlp.At(-10.85f, 23.5f), -90, 5.3f, "3F");
            Hlp.Wall(architecture, "EastLobby323NSideGap", Hlp.At(-8.2f, 22.5f), 0, 2.0f, "3F");

            // Brick portal framing at 319-322 corridor entrance (v=21.5)
            Hlp.Box(architecture, "BrickPortalNorth", Hlp.At(-20.85f, 21.52f, Hlp.H / 2), new Vector3(.12f, Hlp.H, 7.3f), Hlp.brick, true);
            Hlp.Box(architecture, "BrickPortalSouth", Hlp.At(-11.5f, 21.52f, Hlp.H / 2), new Vector3(.12f, Hlp.H, 6.6f), Hlp.brick, true);
            Hlp.Box(architecture, "BrickPortalHeader", Hlp.At(-16.0f, 21.52f, Hlp.H - .20f), new Vector3(.12f, .40f, 2.4f), Hlp.brick, true);

            Hlp.VoidGuard(details, new Hlp.R(-28.0f, 43.0f, -17.0f, 52.0f), skipU1: true, skipV1: true);
            Hlp.VoidGuard(details, new Hlp.R(-10.5f, 49.0f,  -6.5f, 53.0f), skipV1: true);
        }

        static void Rooms(GameObject basement)
        {
            // East wing (319..322, WC-E, 323-N annex, 323) — aligned to 2F & EastLift/EastStair!
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "320", new Hlp.R(-24.5f, 3.5f, -17.2f, 11.0f), "u1", "첨단강의실", "SW Lecture Room");
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "319", new Hlp.R(-24.5f, 11.0f, -17.2f, 17.5f), "u1", "첨단강의실", "SW Lecture Room");
            Hlp.Room(architecture, roofs, "3F", "WC-E-W", new Hlp.R(-24.5f, 17.5f, -17.2f, 21.5f), "u1", "여자 화장실", "Women");
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "322", new Hlp.R(-14.8f, 3.5f, -8.2f, 11.0f), "u0", "첨단강의실", "SW Lecture Room");
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "321", new Hlp.R(-14.8f, 11.0f, -8.2f, 17.5f), "u0", "첨단강의실", "SW Lecture Room");
            Hlp.Room(architecture, roofs, "3F", "WC-E-M", new Hlp.R(-14.8f, 17.5f, -8.2f, 21.5f), "u0", "남자 화장실", "Men");
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", "323-N", new Hlp.R(-8.2f, 13.5f, 3.5f, 23.5f), "v1", "세미나실", "Seminar Annex", glaze: true, tableCount: 2);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "323", new Hlp.R(3.5f, 5.5f, 19.0f, 18.4f), "v1", "첨단강의실", "SW Lecture Room", doubleDoor: true);

            // Grand lecture hall 318 (12m deep! -29..-17, v=24.5..43.0) & 301..305 (-13.5..-8.0)
            Split318(architecture, roofs, details);
            Hlp.UtilityOrServerRoom(architecture, roofs, "3F", "301", new Hlp.R(-13.5f, 28.0f, -8.0f, 29.8f), "u0", "창고", "Storage", racks: false);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "302", new Hlp.R(-13.5f, 29.8f, -8.0f, 36.5f), "u0", "첨단강의실", "SW Lecture Room", glazed: true, sideEntry: true);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", "303", new Hlp.R(-13.5f, 36.5f, -8.0f, 41.5f), "u0", "SW Help Desk", "SW Help Desk", glaze: true);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", "304", new Hlp.R(-13.5f, 41.5f, -8.0f, 45.5f), "u0", "워크샵실", "Workshop Room", glaze: true);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", "305", new Hlp.R(-13.5f, 45.5f, -8.0f, 49.0f), "u0", "프로젝트실", "SW Project Room", glaze: true);

            // West wing (PC labs 314..316 along West wall, 313 directly north of WestStair so WestStair & WestLift remain open!)
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "316", new Hlp.R(-23.5f, 58.0f, -17.0f, 66.0f), "v0", "PC실습실", "PC Lab", glazed: true, computers: true);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "315", new Hlp.R(-17.0f, 58.0f, -11.0f, 66.0f), "v0", "PC실습실", "PC Lab", glazed: true, computers: true);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "314", new Hlp.R(-11.0f, 58.0f,  -3.5f, 66.0f), "v0", "PC실습실", "PC Lab", glazed: true, computers: true);
            Hlp.UtilityOrServerRoom(architecture, roofs, "3F", "313", new Hlp.R(-3.5f, 58.0f, 0.0f, 66.0f), "v0", "창고", "Storage", racks: false);
            Hlp.Room(architecture, roofs, "3F", "WC-W-M", new Hlp.R(8.4f, 58.0f, 11.2f, 66.0f), "v0", "남자 화장실", "Men");
            Hlp.Room(architecture, roofs, "3F", "WC-W-W", new Hlp.R(11.2f, 58.0f, 14.0f, 66.0f), "v0", "여자 화장실", "Women");

            // 7 Project rooms 306..312 along West corridor (v=50.5..54.5, u=-6.5..14.0)
            for (int i = 0; i < 7; i++)
            {
                string code = (306 + i).ToString();
                float u0 = -6.5f + i * 2.93f, u1 = u0 + 2.93f;
                Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", code, new Hlp.R(u0, 50.5f, u1, 54.5f), "v1", "프로젝트실", "SW Project Room", glaze: true);
            }

            Hlp.MatchBasementRestrooms(basement, architecture, "3F",
                new[] { "WC-E-W", "WC-E-M", "WC-W-M", "WC-W-W" },
                new[]
                {
                    new Hlp.R(-24.5f, 17.5f, -17.2f, 21.5f),
                    new Hlp.R(-14.8f, 17.5f,  -8.2f, 21.5f),
                    new Hlp.R(  8.4f, 58.0f,  11.2f, 66.0f),
                    new Hlp.R( 11.2f, 58.0f,  14.0f, 66.0f),
                },
                new[] { "U1", "U0", "V0", "V0" });

            // East & West Elevators + Stairwells (aligned vertically with B1, 1F, 2F)
            Hlp.CopyNorthElevatorHall(basement, architecture, roofs, details, "3F", "3");
            Hlp.BuildNorthStairwellShell(details, "3F", new Hlp.R(13, 18.4f, 17, 25.5f), withCeiling: true);
            Hlp.CopySouthElevatorAndStairwell(basement, architecture, details, "3F", "3", buildCeiling: true);
        }

        static void Fixtures(GameObject basement)
        {
            Hlp.AddVendingAndRecycling(basement, details, Hlp.At(-11.5f, 22.0f), 90, includeVending: true);

            foreach (float v in new[] { 29.0f, 38.5f })
            {
                var desk = Hlp.Face(details, "LobbyBenchDesk_" + v, Hlp.At(-14.1f, v, 0f), 0);
                Hlp.Box(desk, "Top", new Vector3(0, .73f, 0), new Vector3(1.4f, .05f, .65f), Hlp.white, true);
                Hlp.Box(desk, "LegL", new Vector3(-.64f, .365f, 0), new Vector3(.05f, .73f, .62f), Hlp.contGray);
                Hlp.Box(desk, "LegR", new Vector3(.64f, .365f, 0), new Vector3(.05f, .73f, .62f), Hlp.contGray);
            }

            for (float v = 26f; v <= 50f; v += 3.5f) Hlp.Downlight(details, -15.25f, v, onNavy: true);
            for (float v = 5f; v <= 20f; v += 3.5f) Hlp.Downlight(details, -16.0f, v);
            for (float u = -18f; u <= 13f; u += 4.0f) Hlp.Downlight(details, u, 55.8f);
            Hlp.FireExtinguisher(details, -14.0f, 42.5f);
            Hlp.FireExtinguisher(details, 4.0f, 25.7f);
            Hlp.FireExtinguisher(details, 9.0f, 57.5f);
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
