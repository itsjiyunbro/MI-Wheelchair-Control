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
                new Hlp.R(-22.0f, 17.0f,  -6.5f, 52.0f), // 318-1, 318-2, Void3F, main corridor, 301..305, OpenStair
                new Hlp.R(-19.5f,  0.0f,  -5.0f, 17.0f), // 319..322, WC-E-W, WC-E-M, East corridor
                new Hlp.R(-20.0f, 56.5f,  16.0f, 66.0f), // 314..316, 313, WestStair, WestLift, WC-W-M, WC-W-W
                new Hlp.R(-20.0f, 52.0f,  16.0f, 56.5f), // Continuous West N-S corridor + 306..312 approach
                new Hlp.R(-14.5f,  0.0f,  18.5f, 29.0f), // East lobby, EastLift, EastStair, 323
            };

            // Stairwell and void cutouts in 3F FLOOR slab only; Roof covers everything except Void3F skylight!
            var floorHoles = new[]
            {
                new Hlp.R(-22.0f, 39.5f, -14.0f, 48.5f), // 3F Void atrium
                new Hlp.R(-10.25f, 46.8f, -6.75f, 51.5f), // Open2F3FStair vertical opening
                new Hlp.R( 13.0f, 18.4f,  17.0f, 25.5f), // EastStair shaft
                new Hlp.R(  0.0f, 59.4f,   3.6f, 66.0f), // WestStair shaft
            };
            var void3F = floorHoles[0];

            var uBreaks = new[] { -22f, -20f, -19.5f, -15f, -14.5f, -14f, -11f, -10.5f, -10.25f, -6.75f, -6.5f, -5f, 0f, 3.5f, 3.6f, 8.4f, 13f, 16f, 17f, 18.5f };
            var vBreaks = new[] { 0f, 17f, 18.4f, 20f, 25.5f, 29f, 39.5f, 46.8f, 48.5f, 51.5f, 52f, 56.5f, 59.4f, 66f };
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

            // Skylight canopy & mullions over Void3F (prevents open sky hole on 3F roof)
            Hlp.Rect(roofs, "Void3FSkylightGlass", void3F, Hlp.H + .05f, .04f, Hlp.glass);
            for (float v = 40.5f; v <= 48f; v += 2.0f)
                Hlp.Box(roofs, "Void3FSkylightMullion", Hlp.At(-18.0f, v, Hlp.H + .06f), new Vector3(.06f, .08f, 8.0f), Hlp.silver);

            // White corridor ceilings across 3F hallways (covers Open2F3FStair ceiling cleanly too!)
            var whiteCeilings = new[]
            {
                new Hlp.R(-20f, 52.0f, 16.0f, 56.5f),   // West corridor + 316..313 + WC-W approach
                new Hlp.R(-14f, 48.5f, -10.5f, 52.0f),  // West corridor junction
                new Hlp.R(-10.5f, 46.8f, -6.5f, 52.0f), // Open2F3FStair enclosed ceiling
                new Hlp.R(-14f,  0.0f, -11.0f, 17.0f),  // East 319..322 corridor
                new Hlp.R(-14f, 17.0f, -10.5f, 20.0f),  // North-East Brick Portal approach
                new Hlp.R( 0f,  56.5f,   8.4f, 59.4f),  // Outside WestStair/WestLift
                new Hlp.R( 3.6f, 59.4f,  8.4f, 66.0f),  // Top cap over WestLift block
                new Hlp.R( 8.4f, 56.5f, 16.0f, 59.4f),  // Outside WC-W-M / WC-W-W
                new Hlp.R(-6.5f, 17.0f, 18.5f, 29.0f),  // East lobby past EastLift/EastStair to 323
            };
            foreach (var r in whiteCeilings)
                Hlp.Rect(roofs, "WhiteCorridorCeiling", r, Hlp.H + .05f, .10f, Hlp.white);

            // Navy slatted atrium ceiling along main 318 / 301..305 corridor (inset so zero sawtooth wall clipping!)
            Hlp.Slats(roofs, new Hlp.R(-14.0f, 20.0f, -10.5f, 48.5f), Hlp.H, "3F_MainLobby");
            Hlp.Slats(roofs, new Hlp.R(-10.5f, 17.0f, -6.5f, 25.0f), Hlp.H, "3F_EastLobbyHead");
            Hlp.Slats(roofs, new Hlp.R(-10.5f, 25.0f, -6.5f, 29.0f), Hlp.H, "3F_TerraceGallery");

            // Sealed exterior facades & perimeter walls around 3F roof terraces & corridors
            Hlp.LockedExitFacade(architecture, "NorthWestTerraceExit", Hlp.At(-20.0f, 54.25f), 180, 4.5f, "3F", "테라스");
            Hlp.Wall(architecture, "VoidWestCornerWall", Hlp.At(-17.0f, 52.0f), 90, 6.0f, "3F");
            Hlp.Wall(architecture, "VoidApproachNorthWall", Hlp.At(-14.0f, 50.25f), 180, 3.5f, "3F");
            Hlp.LockedExitFacade(architecture, "VoidTerraceGlazing", Hlp.At(-14.0f, 44.0f), 180, 9.0f, "3F", "테라스");
            Hlp.Wall(architecture, "VoidEastSideWall", Hlp.At(-18.0f, 48.5f), 90, 8.0f, "3F", glazed: true);
            Hlp.Wall(architecture, "VoidNorthGlazingWall", Hlp.At(-22.0f, 44.0f), 180, 8.0f, "3F", glazed: true);
            Hlp.Wall(architecture, "NorthVoidEastStep", Hlp.At(-14.75f, 39.5f), 90, 1.5f, "3F");
            Hlp.Wall(architecture, "318EastWallNorthGap", Hlp.At(-20.75f, 20.0f), -90, 2.5f, "3F");
            Hlp.Wall(architecture, "318EastStep", Hlp.At(-19.5f, 18.5f), 180, 3.0f, "3F");
            Hlp.LockedExitFacade(architecture, "EastMainCorridorExit", Hlp.At(-14.0f, 18.5f), 180, 3.0f, "3F", "테라스");
            Hlp.LockedExitFacade(architecture, "EastWingEndExit", Hlp.At(-12.5f, 0.0f), -90, 3.0f, "3F", "비상구");
            Hlp.LockedExitFacade(architecture, "EastTerraceCourtyardWall", Hlp.At(6.0f, 29.0f), 90, 25.0f, "3F", "옥상정원");
            Hlp.LockedExitFacade(architecture, "EastLiftSouthExit", Hlp.At(18.5f, 23.7f), 0, 10.6f, "3F", "비상구");
            Hlp.Wall(architecture, "SouthEastStairFill", Hlp.At(17.75f, 18.4f), -90, 1.5f, "3F");
            Hlp.LockedExitFacade(architecture, "SouthWestCorridorExit", Hlp.At(16.0f, 55.7f), 0, 7.4f, "3F", "테라스");
            Hlp.Wall(architecture, "OpenStair306Step", Hlp.At(-6.5f, 47.4f), 0, 1.2f, "3F");
            Hlp.Wall(architecture, "EastLobbyNorthGap", Hlp.At(-5.75f, 17.0f), 90, 1.5f, "3F");

            // Brick portal framing at 319-322 corridor entrance (v=17.0 flush against WC-E-W & WC-E-M)
            Hlp.Box(architecture, "BrickPortalNorth", Hlp.At(-16.75f, 17.02f, Hlp.H / 2), new Vector3(.12f, Hlp.H, 5.5f), Hlp.brick, true);
            Hlp.Box(architecture, "BrickPortalSouth", Hlp.At(-8.0f, 17.02f, Hlp.H / 2), new Vector3(.12f, Hlp.H, 6.0f), Hlp.brick, true);
            Hlp.Box(architecture, "BrickPortalHeader", Hlp.At(-12.5f, 17.02f, Hlp.H - .20f), new Vector3(.12f, .40f, 3.0f), Hlp.brick, true);

            // Safety balustrade around Void3F & Open2F3FStair landing opening
            Hlp.VoidGuard(details, new Hlp.R(-22.0f, 39.5f, -14.0f, 48.5f), skipU1: true, skipV1: true);
            Hlp.VoidGuard(details, new Hlp.R(-10.25f, 46.8f, -6.75f, 51.5f), skipV0: true);
        }

        static void Rooms(GameObject basement)
        {
            // East wing (319..322, WC-E, 323)
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "320", new Hlp.R(-19.5f, 0.0f, -14.0f, 5.8f), "u1", "강의실", "Lecture Room");
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "319", new Hlp.R(-19.5f, 5.8f, -14.0f, 11.6f), "u1", "강의실", "Lecture Room");
            Hlp.Room(architecture, roofs, "3F", "WC-E-W", new Hlp.R(-19.5f, 11.6f, -14.0f, 17.0f), "u1", "여자 화장실", "Women");
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "322", new Hlp.R(-11.0f, 0.0f, -5.0f, 5.8f), "u0", "강의실", "Lecture Room");
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "321", new Hlp.R(-11.0f, 5.8f, -5.0f, 11.6f), "u0", "강의실", "Lecture Room");
            Hlp.Room(architecture, roofs, "3F", "WC-E-M", new Hlp.R(-11.0f, 11.6f, -5.0f, 17.0f), "u0", "남자 화장실", "Men");
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "323", new Hlp.R(3.5f, 0.0f, 18.5f, 18.4f), "v1", "강의실", "Lecture Room", doubleDoor: true);

            // Split 318 lecture halls & 301..305 across main corridor
            Split318(architecture, roofs, details);
            Hlp.Room(architecture, roofs, "3F", "301", new Hlp.R(-10.5f, 25.0f, -6.5f, 28.5f), "u0", "창고", "Storage", glaze: false);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "302", new Hlp.R(-10.5f, 28.5f, -6.5f, 34.0f), "u0", "강의실", "Lecture Room", glazed: true);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "303", new Hlp.R(-10.5f, 34.0f, -6.5f, 38.5f), "u0", "SW Help Desk", "SW Help Desk", glazed: true);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "304", new Hlp.R(-10.5f, 38.5f, -6.5f, 43.0f), "u0", "워크샵실", "Workshop Room", glazed: true);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "305", new Hlp.R(-10.5f, 43.0f, -6.5f, 46.8f), "u0", "프로젝트실", "SW Project Room", glazed: true);

            // West wing (PC labs 314..316, Storage 313, WC-W)
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "316", new Hlp.R(-20.0f, 56.5f, -15.0f, 66.0f), "v0", "PC실습실", "PC Lab", glazed: true, computers: true);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "315", new Hlp.R(-15.0f, 56.5f, -10.0f, 66.0f), "v0", "PC실습실", "PC Lab", glazed: true, computers: true);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "314", new Hlp.R(-10.0f, 56.5f,  -4.0f, 66.0f), "v0", "PC실습실", "PC Lab", glazed: true, computers: true);
            Hlp.Room(architecture, roofs, "3F", "313", new Hlp.R(-4.0f, 56.5f, 0.0f, 66.0f), "v0", "창고", "Storage");
            Hlp.Room(architecture, roofs, "3F", "WC-W-M", new Hlp.R(8.4f, 59.4f, 12.2f, 66.0f), "v0", "남자 화장실", "Men");
            Hlp.Room(architecture, roofs, "3F", "WC-W-W", new Hlp.R(12.2f, 59.4f, 16.0f, 66.0f), "v0", "여자 화장실", "Women");

            // 7 Project rooms 306..312 along West corridor
            for (int i = 0; i < 7; i++)
            {
                string code = (306 + i).ToString();
                float u0 = -6.4f + i * 3.2f, u1 = u0 + 3.2f;
                Hlp.Room(architecture, roofs, "3F", code, new Hlp.R(u0, 48.0f, u1, 52.0f), "v1", "프로젝트실", "SW Project Room", glaze: true);
            }

            Hlp.MatchBasementRestrooms(basement, architecture, "3F",
                new[] { "WC-E-W", "WC-E-M", "WC-W-M", "WC-W-W" },
                new[]
                {
                    new Hlp.R(-19.5f, 11.6f, -14.0f, 17.0f),
                    new Hlp.R(-11.0f, 11.6f,  -5.0f, 17.0f),
                    new Hlp.R(  8.4f, 59.4f,  12.2f, 66.0f),
                    new Hlp.R( 12.2f, 59.4f,  16.0f, 66.0f),
                },
                new[] { "U1", "U0", "V0", "V0" });

            // East & West Elevators + Stairwells (aligned vertically with B1, 1F, 2F)
            Hlp.CopyNorthElevatorHall(basement, architecture, roofs, details, "3F", "3");
            Hlp.BuildNorthStairwellShell(details, "3F", new Hlp.R(13, 18.4f, 17, 25.5f), withCeiling: true);
            Hlp.CopySouthElevatorAndStairwell(basement, architecture, details, "3F", "3", buildCeiling: true);
        }

        static void Fixtures(GameObject basement)
        {
            // 2 Vending machines + Recycling station flush against BrickPortalSouth (v=17.5, u=-8.0) facing West into East Lobby
            Hlp.AddVendingAndRecycling(basement, details, Hlp.At(-8.0f, 17.5f), 90, includeVending: true);

            // Desks along 318 lobby wall & 313/314 corridor
            foreach (float v in new[] { 25.0f, 34.5f })
            {
                var desk = Hlp.Face(details, "LobbyBenchDesk_" + v, Hlp.At(-11.1f, v, 0f), 0);
                Hlp.Box(desk, "Top", new Vector3(0, .73f, 0), new Vector3(1.4f, .05f, .65f), Hlp.white, true);
                Hlp.Box(desk, "LegL", new Vector3(-.64f, .365f, 0), new Vector3(.05f, .73f, .62f), Hlp.contGray);
                Hlp.Box(desk, "LegR", new Vector3(.64f, .365f, 0), new Vector3(.05f, .73f, .62f), Hlp.contGray);
            }

            for (float v = 22f; v <= 46f; v += 3.5f) Hlp.Downlight(details, -12.25f, v, onNavy: true);
            for (float v = 2f; v <= 16f; v += 3.5f) Hlp.Downlight(details, -12.5f, v);
            for (float u = -18f; u <= 14f; u += 4.0f) Hlp.Downlight(details, u, 54.25f);
            Hlp.FireExtinguisher(details, -11.0f, 39.2f);
            Hlp.FireExtinguisher(details, 4.0f, 25.7f);
            Hlp.FireExtinguisher(details, 9.0f, 58.8f);
        }

        static void Split318(Transform architecture, Transform roofs, Transform details)
        {
            var r = new Hlp.R(-22.0f, 20.0f, -14.0f, 39.5f);
            float midV = 29.75f;
            foreach (var (code, v0, v1) in new[] { ("318-1", midV, r.v1), ("318-2", r.v0, midV) })
            {
                Hlp.TeachingRoom(architecture, roofs, details, "3F", code, new Hlp.R(r.u0, v0, r.u1, v1), "u1", "첨단강의실", "SW Lecture Room");
                var frontWall = architecture.Find("Room" + code + "/U1");
                if (frontWall) Object.DestroyImmediate(frontWall.gameObject);
            }

            // Single clean lobby wall at u=-14 with 4 real non-overlapping doorways (2 per room: 318-1 & 318-2)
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
