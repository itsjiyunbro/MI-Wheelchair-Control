using System.Linq;
using UnityEditor;
using UnityEngine;
using P = EEGWheelchairSimulator.Editor.ConvergenceHallClassroomProps;
using Hlp = EEGWheelchairSimulator.Editor.ConvergenceHallUpperFloorHelpers;

namespace EEGWheelchairSimulator.Editor
{
    public static class ConvergenceHallSecondFloor
    {
        public const string Prefab = "Assets/Art/Prefabs/Environment/ConvergenceHall/ConvergenceHall2F.prefab";

        static Transform root, architecture, roofs, details;

        public static GameObject BuildPrefab(GameObject basement)
        {
            Hlp.LoadMaterials();
            var go = new GameObject("ConvergenceHall2F");
            root = go.transform;
            architecture = P.Group(root, "RoomsAndCores");
            roofs = P.Group(root, "Ceilings");
            details = P.Group(root, "Details");

            FloorAndRoof();
            Rooms(basement);
            Containers201();
            LoungeAndFixtures(basement);

            foreach (var section in new[] { root.Find("Floors"), roofs })
                P.Combine(section, "2F_" + section.name);

            var asset = PrefabUtility.SaveAsPrefabAsset(go, Prefab);
            UnityEngine.Object.DestroyImmediate(go);
            return asset;
        }

        static void FloorAndRoof()
        {
            var domains = new[]
            {
                new Hlp.R(-24.0f, 51.5f,  0.0f, 66.0f), // MDF실, 방재실, 전기실, 203-1, 205..208, West Grad corridor (v=55.8..59.0)
                new Hlp.R(-18.0f, 40.0f, -14.0f, 44.0f),// North Courtyard corridor extension past 기계실 (v=40..44)
                new Hlp.R(-14.0f, 40.0f,  0.0f, 51.5f), // Lounge204, Open2F3FStair, 204, WC-W-M, WC-W-W
                new Hlp.R(-24.0f, 26.0f,  0.0f, 40.0f), // 물탱크실, 기계실, 소화용수, 209 West
                new Hlp.R( -6.0f,  0.0f,  2.0f, 26.0f), // 210, WC-E-M, WC-E-W, ServiceStair, 209 East + Main E-W corridor
                new Hlp.R(  2.0f,  0.0f, 20.5f, 26.0f), // 211 Lounge, 212..219 RC Wing, EastLift, EastStair, 216
                new Hlp.R(  0.0f, 26.0f, 19.0f, 56.5f), // UpperBluebell, Void2F, 201 Containers, 202, 202-203 exit corridor
                new Hlp.R(  0.0f, 56.5f, 19.0f, 66.0f), // WestStair, WestLift, West Lift South Hall, 203
            };

            var floorHoles = new[]
            {
                new Hlp.R( 3.6f, 29.0f, 14.8f, 34.616f), // 1F->2F UpperBluebell stair opening
                new Hlp.R( 7.5f, 34.8f, 19.0f, 48.5f),   // 2F central VOID atrium
                new Hlp.R(13.0f, 18.4f, 17.0f, 25.5f),   // North/East stairwell shaft
                new Hlp.R( 0.0f, 59.4f,  3.6f, 66.0f),   // South/West stairwell shaft
            };

            var roofHoles = new[]
            {
                new Hlp.R(  3.6f, 29.0f,  14.8f, 34.616f), // UpperBluebell open to 1F/2F slats
                new Hlp.R(  7.5f, 34.8f,  19.0f, 48.5f),   // Void2F open atrium
                new Hlp.R(-10.25f, 46.8f, -6.75f, 51.5f),  // Open2F3FStair opening up to 3F
                new Hlp.R( 13.0f, 18.4f,  17.0f, 25.5f),   // East stairwell continuous shaft
                new Hlp.R(  0.0f, 59.4f,   3.6f, 66.0f),   // West stairwell continuous shaft
            };

            var uBreaks = new[] { -24f, -18f, -14f, -13f, -11f, -10.25f, -6.75f, -6f, -4.2f, -1f, 0f, 2f, 3.2f, 3.6f, 7.5f, 8.4f, 12f, 13f, 14.8f, 17f, 19f, 20.5f };
            var vBreaks = new[] { 0f, 11.5f, 15.5f, 18f, 18.4f, 25.5f, 26f, 29f, 33.5f, 34.616f, 34.8f, 40f, 44f, 46.8f, 48.5f, 49f, 50.5f, 51.5f, 54.2f, 55.8f, 56.5f, 59f, 59.4f, 66f };
            var floors = P.Group(root, "Floors");

            for (int i = 0; i < uBreaks.Length - 1; i++)
            {
                for (int j = 0; j < vBreaks.Length - 1; j++)
                {
                    float u0 = uBreaks[i], u1 = uBreaks[i + 1], v0 = vBreaks[j], v1 = vBreaks[j + 1];
                    float u = (u0 + u1) / 2f, v = (v0 + v1) / 2f;
                    if (!domains.Any(r => r.Contains(u, v))) continue;

                    var patch = new Hlp.R(u0, v0, u1, v1);
                    bool bluebellTopWood = u >= 2.0f && u <= 3.6f && v >= 29.0f && v <= 34.616f;
                    if (!bluebellTopWood && !floorHoles.Any(r => r.Contains(u, v)))
                    {
                        var slab = Hlp.Rect(floors, $"Floor_{i}_{j}", patch, -.09f, .18f, Hlp.tile);
                        slab.gameObject.AddComponent<BoxCollider>();
                    }
                    if (!roofHoles.Any(r => r.Contains(u, v)))
                        Hlp.Rect(roofs, $"Roof_{i}_{j}", patch, Hlp.StoreyRise - .12f, .08f, Hlp.white);
                }
            }

            // White corridor ceilings across non-slatted walkways
            var whiteCeilings = new[]
            {
                new Hlp.R(-24f, 55.8f,   0f, 59.0f),   // West graduate & mechanical corridor (MDF..203-1)
                new Hlp.R(-18f, 40.0f, -14.0f, 44.0f), // North courtyard corridor past 기계실
                new Hlp.R(-14f, 40.0f, -10.5f, 55.8f), // Lounge204 north of OpenStair
                new Hlp.R(-10.5f, 40.0f, -6.5f, 46.8f),// Open2F3FStair South approach
                new Hlp.R( -6.5f, 40.0f, -4.2f, 51.5f),// South approach past Open2F3FStair
                new Hlp.R(-13f, 26.0f, -11.0f, 40.0f), // Mechanical vestibule in front of 물탱크실
                new Hlp.R(-11f, 36.0f,   0.0f, 43.0f), // Courtyard corridor beside 소화용수 & 209
                new Hlp.R( -6f, 15.5f,  -1.0f, 18.0f), // East service stair alcove ceiling
                new Hlp.R( -1f,  0.0f,   2.0f, 29.0f), // East gallery corridor (210/WC-E/209 vs 212..214)
                new Hlp.R(  0f, 29.0f,   3.6f, 59.4f), // 201 corridor North of UpperBluebell & WestLift
                new Hlp.R(  0f, 55.8f,   8.4f, 59.4f), // West corridor beside WestStair & WestLift
                new Hlp.R(  3.6f, 59.4f, 8.4f, 66.0f), // Top cap over WestLift block
                new Hlp.R(  8.4f, 54.2f, 19.0f, 59.4f),// South-West exit corridor (between 202 and 203)
                new Hlp.R(  8.4f, 59.4f, 12.0f, 66.0f),// Hall directly south of WestLift
                new Hlp.R(  3.6f, 11.5f, 18.5f, 18.4f),// 211 central RC Lounge hall
                new Hlp.R( 14.8f, 25.5f, 19.0f, 34.8f),// South of UpperBluebell landing
                new Hlp.R(  3.6f, 25.5f,  8.0f, 29.0f),// 211 beside UpperBluebell
                new Hlp.R(  8.0f, 25.5f, 14.8f, 29.0f),// Front of EastLift/EastStair
            };
            foreach (var r in whiteCeilings)
                Hlp.Rect(roofs, "WhiteCorridorCeiling", r, Hlp.H + .05f, .10f, Hlp.white);

            // Navy slatted ceiling in 211 / East Gallery
            Hlp.Slats(roofs, new Hlp.R(2.0f, 11.5f, 7.5f, 18.4f), Hlp.H, "2F_Lobby211North");
            Hlp.Slats(roofs, new Hlp.R(13.0f, 11.5f, 18.5f, 18.4f), Hlp.H, "2F_Lobby211South");

            // Stair/corridor edge walls & exterior perimeter closures
            Hlp.Wall(architecture, "MechVestibuleEastWall", Hlp.At(-12.0f, 26.0f), -90, 2.0f, "2F");
            Hlp.Wall(architecture, "EastStairAlcoveBackWall", Hlp.At(-6.0f, 16.75f), 180, 2.5f, "2F");
            Hlp.Wall(architecture, "East210CorridorStep", Hlp.At(1.0f, 0.0f), -90, 2.0f, "2F");
            Hlp.Wall(architecture, "SouthEastStepV26", Hlp.At(19.75f, 26.0f), -90, 1.5f, "2F");
            Hlp.Wall(architecture, "SouthBluebellCap", Hlp.At(19.0f, 30.4f), 0, 8.8f, "2F");
            Hlp.Wall(architecture, "Void2FSouthExterior", Hlp.At(19.0f, 41.9f), 0, 14.2f, "2F", glazed: true);
            Hlp.Wall(architecture, "NorthWestGradCapU", Hlp.At(-13.75f, 51.5f), 90, 0.5f, "2F");
            Hlp.Wall(architecture, "WCWestCornerCap", Hlp.At(-5.75f, 51.5f), 90, 1.5f, "2F");
            Hlp.Wall(architecture, "CourtyardExtWestWall", Hlp.At(-16.0f, 44.0f), 90, 4.0f, "2F");

            // Decorative glazed East service stair alcove between WC-E-W and 209 (matching 2F plan yellow-green stair)
            var svc = P.Group(details, "EastServiceStairAlcove");
            for (int st = 0; st < 10; st++)
                Hlp.Box(svc, "Step_" + st, Hlp.At(-1.4f - st * .38f, 16.75f, .10f + st * .20f), new Vector3(2.2f, .20f, .38f), Hlp.stairTile, true);
            Hlp.VoidGuard(details, new Hlp.R(-6.0f, 15.5f, -1.0f, 18.0f), skipU0: true, skipV0: true, skipV1: true);

            // Void guards & wheelchair stair-mouth barriers around UpperBluebell & Void2F
            Hlp.VoidGuard(details, new Hlp.R(3.6f, 29.0f, 14.8f, 34.616f), skipU0: true);
            Hlp.StairMouthGuard(details, "UpperBluebell2FMouthGuard", Hlp.At(3.6f, 31.808f), 180f, 5.616f);
            Hlp.VoidGuard(details, new Hlp.R(7.5f, 34.8f, 19.0f, 48.5f));
        }

        static void Rooms(GameObject basement)
        {
            // East RC Wing (212..219) — 213/214 open SOUTH (u1) and 217/218/219 open NORTH (u0) into 215 RC hall; 212 & 215 locked at v=11.5!
            Hlp.TeachingRoom(architecture, roofs, details, "2F", "214", new Hlp.R(2.0f, 0.0f, 7.0f, 3.8f), "u1", "RC학사지도실", "RC Advising");
            Hlp.TeachingRoom(architecture, roofs, details, "2F", "213", new Hlp.R(2.0f, 3.8f, 7.0f, 7.6f), "u1", "학사지도상담실 2", "Advising 2");
            var r212 = Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "212", new Hlp.R(2.0f, 7.6f, 7.0f, 11.5f), "v1", "RC융합대학", "RC Convergence College");
            Object.DestroyImmediate(r212.Find("V1/Door_212").GetComponent<InteractiveDoor>());

            // 215 RC Lounge: glazed front wall (v=11.5) + SOLID white outer wall (v=0) + interior lounge seating & downlights
            var r215 = Hlp.Room(architecture, roofs, "2F", "215", new Hlp.R(7.0f, 0.0f, 15.2f, 11.5f), "v1", "RC라운지", "RC Lounge", glaze: true, doubles: true, clearDoor: true);
            Object.DestroyImmediate(r215.Find("V1/Door_215").GetComponent<InteractiveDoor>());
            Hlp.AddRoundTableSet(details, "Lounge215TableA", 9.6f, 5.8f);
            Hlp.AddRoundTableSet(details, "Lounge215TableB", 12.6f, 5.8f);
            Hlp.Downlight(details, 9.6f, 5.8f);
            Hlp.Downlight(details, 12.6f, 5.8f);

            Hlp.TeachingRoom(architecture, roofs, details, "2F", "219", new Hlp.R(15.2f, 0.0f, 20.5f, 3.8f), "u0", "RC융합대학장실", "RC Dean Office");
            Hlp.TeachingRoom(architecture, roofs, details, "2F", "218", new Hlp.R(15.2f, 3.8f, 20.5f, 7.6f), "u0", "RC행정실", "RC Admin");
            Hlp.TeachingRoom(architecture, roofs, details, "2F", "217", new Hlp.R(15.2f, 7.6f, 20.5f, 11.5f), "u0", "RC융합대학 행정팀", "RC Admin Team");
            Hlp.UtilityOrServerRoom(architecture, roofs, "2F", "216", new Hlp.R(17.0f, 18.4f, 20.5f, 25.5f), "v0", "서버실", "Server Room", racks: true);

            // East North Utility / Offices (u=-6..-1) facing E-W corridor (u=-1..+2)
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "210", new Hlp.R(-6.0f, 0.0f, -1.0f, 6.5f), "u1", "관리실", "Management Office");
            Hlp.Room(architecture, roofs, "2F", "WC-E-M", new Hlp.R(-6.0f, 6.5f, -1.0f, 11.0f), "u1", "남자 화장실", "Men");
            Hlp.Room(architecture, roofs, "2F", "WC-E-W", new Hlp.R(-6.0f, 11.0f, -1.0f, 15.5f), "u1", "여자 화장실", "Women");
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "209", new Hlp.R(-6.0f, 18.0f, -1.0f, 38.0f), "u1", "커리어플래닝룸", "Career Planning Room", glaze: true, tableCount: 3, doorOffset: -6.5f);

            // North Mechanical Block (기계실 opens v1 into courtyard corridor v=40..44 just like 2F plan; 물탱크실 opens u1)
            Hlp.UtilityOrServerRoom(architecture, roofs, "2F", "소화용수", new Hlp.R(-11.0f, 26.0f, -6.0f, 36.0f), "v1", "소화용수", "Fire Water Tank", racks: false);
            Hlp.UtilityOrServerRoom(architecture, roofs, "2F", "물탱크실", new Hlp.R(-24.0f, 26.0f, -13.0f, 33.5f), "u1", "물탱크실", "Water Tank Room", racks: false);
            Hlp.UtilityOrServerRoom(architecture, roofs, "2F", "기계실", new Hlp.R(-24.0f, 33.5f, -13.0f, 40.0f), "v1", "기계실", "Mechanical Room", racks: false);

            // West Mechanical & Office Spine (v=59..66 opening v0 into v=55.8..59.0 corridor)
            Hlp.UtilityOrServerRoom(architecture, roofs, "2F", "MDF실", new Hlp.R(-24.0f, 59.0f, -20.5f, 66.0f), "v0", "MDF실", "Main Distribution Frame Room", racks: true);
            Hlp.UtilityOrServerRoom(architecture, roofs, "2F", "방재실", new Hlp.R(-20.5f, 59.0f, -16.5f, 66.0f), "v0", "방재실", "Disaster Control Room", racks: true);
            Hlp.UtilityOrServerRoom(architecture, roofs, "2F", "전기실", new Hlp.R(-16.5f, 59.0f, -5.5f, 66.0f), "v0", "전기실", "Electrical Room", racks: true);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "203-1", new Hlp.R(-5.5f, 59.0f, 0.0f, 66.0f), "v0", "의료AI프로젝트실", "Medical AI Project Room", tableCount: 1);

            // Graduate Wing (205..208) + West WC stacked along u + 204
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "208", new Hlp.R(-24.0f, 51.5f, -20.5f, 55.8f), "v1", "대학원 행정팀", "Graduate School Admin");
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "207", new Hlp.R(-20.5f, 51.5f, -17.0f, 55.8f), "v1", "대학원 부원장실", "Graduate Assoc. Dean");
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "206", new Hlp.R(-17.0f, 51.5f, -13.5f, 55.8f), "v1", "미래혁신지원센터", "MIRAE Innovation Center");
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "205", new Hlp.R(-13.5f, 51.5f, -6.5f, 55.8f), "v1", "문서보존실", "Graduate Document Room");
            Hlp.Room(architecture, roofs, "2F", "WC-W-M", new Hlp.R(-5.0f, 50.5f, -2.5f, 55.8f), "v1", "남자 화장실", "Men");
            Hlp.Room(architecture, roofs, "2F", "WC-W-W", new Hlp.R(-2.5f, 50.5f,  0.0f, 55.8f), "v1", "여자 화장실", "Women");
            Hlp.TeachingRoom(architecture, roofs, details, "2F", "204", new Hlp.R(-4.2f, 43.0f, 0.0f, 50.5f), "u1", "세미나실", "Seminar Room", glazed: true);

            // South-West Rooms (202 & 203 — leaving u=8.4..12.0 open hall south of WestLift + v=54.2..57.0 exit corridor)
            Hlp.TeachingRoom(architecture, roofs, details, "2F", "202", new Hlp.R(13.8f, 49.0f, 19.0f, 54.2f), "v1", "학생창업보육실", "SW Startups Incubator", glazed: true);
            Hlp.TeachingRoom(architecture, roofs, details, "2F", "203", new Hlp.R(12.0f, 57.0f, 19.0f, 66.0f), "u0", "피지컬AI프로젝트실", "Physical AI Project Room");

            // North/East & South/West Elevators + Stairwells (aligned vertically to B1 & 1F; open overhead into 3F)
            Hlp.CopyNorthElevatorHall(basement, architecture, roofs, details, "2F", "2");
            Hlp.BuildNorthStairwellShell(details, "2F", new Hlp.R(13, 18.4f, 17, 25.5f), withCeiling: false);
            Hlp.CopySouthElevatorAndStairwell(basement, architecture, details, "2F", "2", buildCeiling: false);

            // Sealed exterior doors & glazed facades so player never exits building
            Hlp.LockedExitFacade(architecture, "CourtyardGlassExit", Hlp.At(-18.0f, 42.0f), 180, 4.0f, "2F", "중정 비상구");
            Hlp.LockedExitFacade(architecture, "CourtyardLoungeGlassWall", Hlp.At(-14.0f, 47.75f), 180, 7.5f, "2F", "중정");
            Hlp.LockedExitFacade(architecture, "NorthWest208Exit", Hlp.At(-24.0f, 57.4f), 180, 3.2f, "2F", "비상구");
            Hlp.LockedExitFacade(architecture, "East210Exit", Hlp.At(0.5f, 0.0f), -90, 3.0f, "2F", "비상구");
            Hlp.LockedExitFacade(architecture, "SouthEast216Exit", Hlp.At(20.5f, 14.95f), 0, 6.9f, "2F", "비상구");
            Hlp.LockedExitFacade(architecture, "SouthWest203Exit", Hlp.At(19.0f, 55.6f), 0, 2.8f, "2F", "비상구");
            Hlp.LockedExitFacade(architecture, "WestLiftSouthEndExit", Hlp.At(10.2f, 66.0f), 90, 3.6f, "2F", "비상구");

            // Restroom frosted glass doors inside 2F
            Hlp.MatchBasementRestrooms(basement, architecture, "2F",
                new[] { "WC-E-M", "WC-E-W", "WC-W-M", "WC-W-W" },
                new[]
                {
                    new Hlp.R(-6.0f,  6.5f, -1.0f, 11.0f),
                    new Hlp.R(-6.0f, 11.0f, -1.0f, 15.5f),
                    new Hlp.R(-5.0f, 50.5f, -2.5f, 55.8f),
                    new Hlp.R(-2.5f, 50.5f,  0.0f, 55.8f),
                },
                new[] { "U1", "U1", "V1", "V1" });

            // Glass double partition across 201 corridor
            var part = Hlp.Face(architecture, "Corridor201GlassPartition", Hlp.At(1.1f, 38.0f), 90);
            Hlp.Panel(part, "Left", -2.1f, -.95f, true);
            Hlp.Panel(part, "Right", .95f, 2.1f, true);
            var partDoor = P.Group(part, "Door_201Partition");
            Hlp.Door(partDoor, "2F", "201-P", "", "", 1.8f, clear: true, glazedWall: true, addPlaque: false, initial: 1f);
            Hlp.ExitSign(partDoor, new Vector3(0, 2.65f, -.035f));
        }

        static void Containers201()
        {
            var group = P.Group(details, "Containers201");
            // Staggered L-shaped cluster of 8 startup booths wrapping North & West of Void2F
            var specs = new[]
            {
                ("201_Gray",   3.4f, 35.0f,  6.8f, 37.2f, Hlp.contGray,  true,  "u0"),
                ("201_White",  3.0f, 37.5f,  6.4f, 39.7f, Hlp.contWhite, false, "u0"),
                ("201_Blue",   3.4f, 40.0f,  6.8f, 42.2f, Hlp.contBlue,  false, "u0"),
                ("201_Navy",   3.0f, 42.5f,  6.4f, 44.7f, Hlp.contNavy,  false, "u0"),
                ("201_White2", 3.4f, 45.0f,  6.8f, 47.2f, Hlp.contWhite, false, "u0"),
                ("201_Blue2",  3.2f, 47.5f,  6.6f, 49.5f, Hlp.contBlue,  false, "u0"),
                ("201_NavyW",  7.4f, 49.2f, 10.2f, 52.8f, Hlp.contNavy,  false, "v1"),
                ("201_BlueW", 10.6f, 49.2f, 13.4f, 52.8f, Hlp.contBlue,  false, "v1"),
            };

            foreach (var (name, u0, v0, u1, v1, mat, hasSign, winEdge) in specs)
            {
                var c = P.Group(group, name);
                float cu = (u0 + u1) / 2f, cv = (v0 + v1) / 2f;
                float du = u1 - u0, dv = v1 - v0;
                const float ch = 2.55f;
                Hlp.Box(c, "Roof", Hlp.At(cu, cv, ch), new Vector3(dv, .08f, du), mat, true);

                if (winEdge != "u0") Hlp.Box(c, "WallU0", Hlp.At(u0, cv, ch / 2), new Vector3(dv, ch, .10f), mat, true);
                if (winEdge != "u1") Hlp.Box(c, "WallU1", Hlp.At(u1, cv, ch / 2), new Vector3(dv, ch, .10f), mat, true);
                if (winEdge != "v0") Hlp.Box(c, "WallV0", Hlp.At(cu, v0, ch / 2), new Vector3(.10f, ch, du), mat, true);
                if (winEdge != "v1") Hlp.Box(c, "WallV1", Hlp.At(cu, v1, ch / 2), new Vector3(.10f, ch, du), mat, true);

                float span = winEdge == "u0" ? dv : du;
                float winW = Mathf.Min(1.3f, span - .5f);
                float side = (span - winW) / 2f;
                Vector3 faceAt = winEdge == "u0" ? Hlp.At(u0, cv) : Hlp.At(cu, v1);
                var wf = Hlp.Face(c, "WindowFace", faceAt, winEdge == "u0" ? 180f : 90f);
                Hlp.Box(wf, "FrontL", new Vector3(-span / 2f + side / 2f, ch / 2f, 0), new Vector3(side, ch, .10f), mat, true);
                Hlp.Box(wf, "FrontR", new Vector3( span / 2f - side / 2f, ch / 2f, 0), new Vector3(side, ch, .10f), mat, true);
                Hlp.Box(wf, "FrontLow", new Vector3(0, .32f, 0), new Vector3(winW, .64f, .10f), mat, true);
                Hlp.Box(wf, "FrontHigh", new Vector3(0, 2.25f, 0), new Vector3(winW, .60f, .10f), mat, true);
                Hlp.Box(wf, "WindowGlass", new Vector3(0, 1.30f, 0), new Vector3(winW, 1.30f, .025f), Hlp.glass);
                for (float rx = -span / 2f + .2f; rx <= span / 2f - .2f; rx += .35f)
                    Hlp.Box(wf, "Rib", new Vector3(rx, ch / 2f, -.045f), new Vector3(.04f, ch, .04f), mat);

                var desk = P.Instance(c, "TwoSeatFoldingDesk", "Desk", Hlp.At(cu, cv, 0f));
                desk.localRotation = Quaternion.Euler(0, winEdge == "u0" ? 0 : 90, 0);
                P.Instance(c, "BlueMeshChair", "Chair0", Hlp.At(cu + (winEdge == "u0" ? .55f : 0f), cv + (winEdge == "v1" ? -.45f : -.35f), 0f));

                if (hasSign)
                {
                    var plaqueParent = Hlp.Face(c, "PlaqueMount", Hlp.At(u0 - .06f, v1, 0f), 180);
                    Hlp.Plaque(plaqueParent, "201", "학생창업보육실", "Startup Incubator", .4f);
                }
            }

            for (float v = 35f; v <= 53f; v += 1.8f)
                Hlp.Rect(group, "MeshStripV", new Hlp.R(0.1f, v, 2.9f, v + .035f), Hlp.H - .05f, .025f, Hlp.meshCeil);
            for (float u = 0.4f; u <= 2.7f; u += 1.15f)
                Hlp.Rect(group, "MeshStripU", new Hlp.R(u, 35f, u + .035f, 53f), Hlp.H - .05f, .025f, Hlp.meshCeil);
            for (float v = 36.5f; v <= 51.5f; v += 4.2f)
            {
                var p = Hlp.At(1.5f, v, 2.38f);
                P.Tube(group, "PendantCord", p + Vector3.up * .45f, p, .012f, Hlp.black);
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.name = "PendantSphere";
                Object.DestroyImmediate(bulb.GetComponent<Collider>());
                bulb.transform.SetParent(group, false);
                bulb.transform.localPosition = p;
                bulb.transform.localScale = Vector3.one * .26f;
                bulb.GetComponent<Renderer>().sharedMaterial = Hlp.lamp;
            }
        }

        static void LoungeAndFixtures(GameObject basement)
        {
            var lobby211 = P.Group(details, "Lounge211");
            Hlp.AddRoundTableSet(lobby211, "Table211_A", 5.5f, 16.5f);
            Hlp.AddRoundTableSet(lobby211, "Table211_B", 15.2f, 16.5f);
            var sign211 = Hlp.Face(lobby211, "RCYonseiWallSign", Hlp.At(11.1f, 11.58f, 0f), 90);
            Hlp.Box(sign211, "Backing", new Vector3(0, 2.40f, 0), new Vector3(3.6f, .52f, .02f), Hlp.white);
            Hlp.Label(sign211, "RCTitle", "RC융합대학 · YONSEI", new Vector3(0, 2.40f, -.02f), new Vector2(3.4f, .46f), new Color(.032f, .052f, .10f), 72);

            var lounge = P.Group(details, "Lounge204");
            Hlp.AddRoundTableSet(lounge, "RoundTable0", -11.5f, 44.5f);
            Hlp.AddRoundTableSet(lounge, "RoundTable1", -8.0f, 44.5f);

            var hi = Hlp.Face(lounge, "HighTable", Hlp.At(-13.3f, 45.0f), 180);
            Hlp.Box(hi, "Top", new Vector3(0, 1.02f, 0), new Vector3(1.5f, .04f, .75f), Hlp.white, true);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Hlp.Box(hi, "Leg", new Vector3(sx * .68f, .51f, sz * .32f), new Vector3(.04f, 1.02f, .04f), Hlp.white);

            Hlp.AddArmchairRow(lounge, "CorridorArmchairs206", -15.5f, 58.85f, 90, 4, .82f);

            var banner = Hlp.Face(details, "GraduateSignBanner", Hlp.At(-4.0f, 40.35f), 90);
            Hlp.Box(banner, "StandBase", new Vector3(0, .02f, 0), new Vector3(.56f, .04f, .35f), Hlp.black);
            Hlp.Box(banner, "Board", new Vector3(0, .92f, 0), new Vector3(.56f, 1.70f, .03f), Hlp.navy, true);
            Hlp.Label(banner, "Text", "대학원 행정팀 (208호)\n미래혁신지원센터 (206호) →", new Vector3(0, 1.0f, -.02f), new Vector2(.50f, 1.2f), Color.white, 34);

            Hlp.AddVendingAndRecycling(basement, details, Hlp.At(7.55f, 22.0f), 0, includeVending: false);

            for (float v = 13f; v <= 36f; v += 3.5f) Hlp.Downlight(details, 1.2f, v);
            for (float v = 3.0f; v <= 24f; v += 4.0f) Hlp.Downlight(details, 0.5f, v);
            for (float u = -22f; u <= 2f; u += 3.5f) Hlp.Downlight(details, u, 57.4f);
            for (float u = -16f; u <= 0f; u += 3.5f) Hlp.Downlight(details, u, 41.8f);
            Hlp.FireExtinguisher(details, 6.2f, 25.8f);
            Hlp.FireExtinguisher(details, 1.5f, 49.0f);
            Hlp.FireExtinguisher(details, -13.2f, 56.2f);
        }
    }
}
