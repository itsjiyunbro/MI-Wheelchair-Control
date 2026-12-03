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
                new Hlp.R(-29.0f, 24.0f, -16.5f, 44.5f), // 318-1, 318-2 grand lecture hall
                new Hlp.R(-28.0f, 44.5f, -16.5f, 52.5f), // Void3F atrium
                new Hlp.R(-20.2f, 20.5f, -16.5f, 24.0f), // Pulled-closer East Exit vestibule beside 318
                new Hlp.R(-16.5f, 20.5f, -12.0f, 57.0f), // Main E-W slatted corridor (318 <-> 301..305 <-> 315 pocket)
                new Hlp.R(-12.0f, 49.0f, -11.0f, 54.6f), // Walkway west of Open2F3FStair U0 rail & landing
                new Hlp.R(-12.0f, 20.5f,  -8.5f, 29.8f), // East Brick Lobby in front of WC-E-M / Bins / 90-deg Vending wall
                new Hlp.R( -8.5f, 24.46f,  2.0f, 29.8f), // EastServiceStair (-6..-1, 24.5..26.5) & widened 1:1 corridor beside 323-N
                new Hlp.R(  2.0f, 24.0f,   8.0f, 29.8f), // East corridor in front of Room 323 double entrance & EastLift approach
                new Hlp.R(  2.0f, 18.4f,   8.0f, 24.0f), // Room 323 North entrance annex beside EastLift
                new Hlp.R(  8.0f, 18.4f,  17.0f, 29.8f), // EastLift (8..13), EastStair (13..17) & SE lobby
                new Hlp.R(-24.5f,  3.5f,  -8.5f, 20.5f), // 319..322, WC-E-W, WC-E-M, 319-322 corridor (-16.7..-14.5)
                new Hlp.R( -8.5f,  4.5f,   2.0f, 24.46f),// 323-N extended north with 90-deg vending wall & 4 stair windows
                new Hlp.R(  2.0f,  4.5f,  17.0f, 18.4f), // 323 grand classroom aligned flush to EastStair (u=17.0)
                new Hlp.R(-12.0f, 29.8f,  -6.5f, 49.0f), // 301..305 flush to East courtyard wall (29.8) & Open2F3FStair (49.0)
                new Hlp.R(-11.0f, 49.0f,  -6.5f, 54.6f), // Open2F3FStair 3F landing (49.0..50.2) & cutout shaft
                new Hlp.R( -6.5f, 50.6f,  14.0f, 54.6f), // 306..312 row aligned to Open2F3FStair & West corridor
                new Hlp.R(-18.5f, 54.0f, -16.5f, 57.0f), // Pulled-closer NW Terrace Exit inline (v=54.0) with OpenStairRailV1
                new Hlp.R(-18.5f, 57.0f,  -8.5f, 60.2f), // 315/314/316 recessed gallery pocket (East 314 vertical wall & West 316 turn)
                new Hlp.R(-12.0f, 54.6f,  14.0f, 57.0f), // West N-S corridor (2.4m width per 3F photos)
                new Hlp.R(-24.5f, 57.8f, -18.5f, 66.0f), // 316 projected onto u=-18.5 corner wall (57.8..60.2)
                new Hlp.R(-18.5f, 60.2f,  -8.5f, 66.0f), // 315 Programming Lab recessed behind 5 frosted bays
                new Hlp.R( -8.5f, 57.0f,  -0.5f, 66.0f), // 314 PC Lab projected flush to v=57.0 with Door_314 on U0 (-8.5)
                new Hlp.R( -0.5f, 57.0f,  14.0f, 66.0f), // 313 storage, WestStair, WestLift, WC-W-M, WC-W-W flush on v=57.0
            };

            var floorHoles = new[]
            {
                new Hlp.R(-28.0f, 44.5f, -16.5f, 52.5f), // Void3F open atrium
                new Hlp.R(-11.0f, 50.2f,  -8.83f, 54.0f),// Open2F3FStair return flight cutout (leaves -11..-8.83, 49..50.2 solid landing)
                new Hlp.R( -8.83f, 49.0f, -6.5f, 54.0f), // Open2F3FStair lower shaft cutout
                new Hlp.R( -6.0f, 24.5f,  -1.0f, 26.5f), // EastServiceStair 2F<->3F cutout
                new Hlp.R( 13.0f, 18.4f,  17.0f, 25.5f), // EastStair shaft
                new Hlp.R(  0.0f, 59.4f,   3.6f, 66.0f), // WestStair shaft
            };
            var void3F = floorHoles[0];

            var uBreaks = new[] { -29f, -28f, -24.5f, -20.2f, -18.5f, -16.7f, -16.5f, -14.5f, -12f, -11f, -8.83f, -8.5f, -6.5f, -6f, -1f, -0.5f, 0f, 2f, 3.6f, 3.84f, 8f, 8.16f, 11.4f, 13f, 14f, 17f };
            var vBreaks = new[] { 3.5f, 4.5f, 10.5f, 16.8f, 18.4f, 20.5f, 24f, 24.46f, 24.5f, 25.5f, 26.5f, 29.8f, 44.5f, 49f, 50.2f, 50.6f, 52.5f, 54f, 54.6f, 57f, 57.8f, 59.4f, 60.2f, 65.4f, 66f };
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
                        Hlp.Rect(roofs, $"Roof_{i}_{j}", patch, Hlp.UpperStoreyRise - .06f, .12f, Hlp.white);
                }
            }

            Hlp.Rect(roofs, "Void3FSkylightGlass", void3F, Hlp.H + .05f, .04f, Hlp.glass);
            for (float v = 45.0f; v <= 52.0f; v += 2.0f)
                Hlp.Box(roofs, "Void3FSkylightMullion", Hlp.At(-22.25f, v, Hlp.H + .06f), new Vector3(.06f, .08f, 11.5f), Hlp.silver);

            var whiteCeilings = new[]
            {
                new Hlp.R(-16.7f,  3.5f, -14.5f, 20.5f), // 319..322 corridor
                new Hlp.R(  2.0f, 18.4f,   8.0f, 24.0f), // Room 323 North bay interior ceiling
                new Hlp.R(-12.0f, 54.6f,  14.0f, 57.0f), // West N-S corridor (306..312 <-> 314..WC-W)
                new Hlp.R(-18.5f, 57.0f,  -8.5f, 60.2f), // White ceiling soffit over 315/314/316 gallery pocket
                new Hlp.R( -0.5f, 57.0f,  14.0f, 59.4f), // 313 & WestLift corridor approach
                new Hlp.R(  3.84f, 59.4f,  8.16f, 65.4f),// SouthElevatorHall approach
            };
            foreach (var r in whiteCeilings)
                Hlp.Rect(roofs, "WhiteCorridorCeiling", r, Hlp.H + .05f, .10f, Hlp.white);

            Hlp.Slats(roofs, new Hlp.R(-16.5f, 24.0f, -12.0f, 57.0f), Hlp.H, "3F_MainLobby");
            Hlp.Slats(roofs, new Hlp.R(-20.2f, 20.5f,  -8.5f, 24.0f), Hlp.H, "3F_EastLobbySlats");
            Hlp.Slats(roofs, new Hlp.R( -8.5f, 24.46f, 17.0f, 29.8f), Hlp.H, "3F_EastStairLobbySlats");
            Hlp.Slats(roofs, new Hlp.R(-12.0f, 24.0f,  -8.5f, 29.8f), Hlp.H, "3F_EastBrickLobbySlats");
            Hlp.Slats(roofs, new Hlp.R(-12.0f, 49.0f,  -6.5f, 54.6f), Hlp.H, "3F_OpenStairSlats");
            Hlp.Slats(roofs, new Hlp.R(-18.5f, 54.0f, -12.0f, 57.0f), Hlp.H, "3F_NWTerraceSlats");

            // NW Terrace Exit pulled closer (u=-18.5) & VoidTerraceStepWall pulled inline (v=54.0) with OpenStairRailV1
            Hlp.LockedExitFacade(architecture, "NorthWestTerraceExit", Hlp.At(-18.50f, 55.30f), 180, 2.6f, "3F", "테라스");
            Hlp.Wall(architecture, "VoidTerraceStepWall", Hlp.At(-17.50f, 54.0f), 90, 2.0f, "3F", glazed: true, frosted: true);
            Hlp.Box(architecture, "VoidTerracePillar", Hlp.At(-16.5f, 54.0f, Hlp.H / 2f), new Vector3(.48f, Hlp.H, .48f), Hlp.white, true);
            Hlp.Wall(architecture, "VoidTerraceGlazing", Hlp.At(-16.5f, 49.25f), 180, 9.5f, "3F", glazed: true, frosted: true);
            Hlp.Wall(architecture, "VoidEastSideWall", Hlp.At(-22.25f, 52.5f), 90, 11.5f, "3F", glazed: true, frosted: true);
            Hlp.Wall(architecture, "VoidNorthGlazingWall", Hlp.At(-28.0f, 48.5f), 180, 8.0f, "3F", glazed: true, frosted: true);
            Hlp.Wall(architecture, "NorthVoidEastStep", Hlp.At(-28.5f, 44.5f), 90, 1.0f, "3F");

            // Task 4: EastMainCorridorExit pulled closer (u=-20.2) with clear-glass double-door vestibule frame (u=-18.6)
            Hlp.LockedExitFacade(architecture, "EastMainCorridorExit", Hlp.At(-20.2f, 22.25f), 180, 3.5f, "3F", "테라스");
            var eastVestibule = Hlp.Face(architecture, "EastExitVestibuleFrame", Hlp.At(-18.6f, 22.25f), 180);
            foreach (float sx in new[] { -1.32f, 1.32f })
            {
                Hlp.Box(eastVestibule, "ClearSideGlass_" + sx, new Vector3(sx, Hlp.H / 2f, .062f), new Vector3(.85f, Hlp.H, .022f), Hlp.glass);
                Hlp.Box(eastVestibule, "Mullion_" + sx, new Vector3(sx > 0 ? .89f : -.89f, Hlp.H / 2f, .06f), new Vector3(.045f, Hlp.H, .06f), Hlp.black, true);
                Hlp.Box(eastVestibule, "OuterStile_" + sx, new Vector3(sx > 0 ? 1.72f : -1.72f, Hlp.H / 2f, .06f), new Vector3(.055f, Hlp.H, .06f), Hlp.black, true);
                Hlp.Box(eastVestibule, "SideBottomSill_" + sx, new Vector3(sx, .03f, .06f), new Vector3(.85f, .06f, .06f), Hlp.black, true);
                Hlp.Box(eastVestibule, "SideTopRail_" + sx, new Vector3(sx, Hlp.H - .03f, .06f), new Vector3(.85f, .06f, .06f), Hlp.black, true);
            }
            Hlp.Box(eastVestibule, "VestibuleHeader", new Vector3(0, (2.35f + Hlp.H) / 2f, .06f), new Vector3(1.82f, Hlp.H - 2.35f, .08f), Hlp.black, true);
            // Seal ceiling-to-slab exterior soffit fascia above glazed curtain walls so no sky sliver leaks above H=2.85m
            Hlp.Box(architecture, "NWTerraceFascia", Hlp.At(-18.50f, 55.30f, (Hlp.H + Hlp.UpperStoreyRise) / 2f), new Vector3(2.6f, Hlp.UpperStoreyRise - Hlp.H, .14f), Hlp.white);
            Hlp.Box(architecture, "VoidStepFascia", Hlp.At(-17.50f, 54.0f, (Hlp.H + Hlp.UpperStoreyRise) / 2f), new Vector3(.14f, Hlp.UpperStoreyRise - Hlp.H, 2.0f), Hlp.white);
            Hlp.Box(architecture, "VoidTerraceGlazingFascia", Hlp.At(-16.5f, 49.25f, (Hlp.H + Hlp.UpperStoreyRise) / 2f), new Vector3(9.5f, Hlp.UpperStoreyRise - Hlp.H, .14f), Hlp.white);
            Hlp.Box(architecture, "VoidEastSideFascia", Hlp.At(-22.25f, 52.5f, (Hlp.H + Hlp.UpperStoreyRise) / 2f), new Vector3(.14f, Hlp.UpperStoreyRise - Hlp.H, 11.5f), Hlp.white);
            Hlp.Box(architecture, "VoidNorthFascia", Hlp.At(-28.0f, 48.5f, (Hlp.H + Hlp.UpperStoreyRise) / 2f), new Vector3(8.0f, Hlp.UpperStoreyRise - Hlp.H, .14f), Hlp.white);
            Hlp.Box(architecture, "EastExitFascia", Hlp.At(-20.2f, 22.25f, (Hlp.H + Hlp.UpperStoreyRise) / 2f), new Vector3(3.5f, Hlp.UpperStoreyRise - Hlp.H, .14f), Hlp.white);
            Hlp.Box(architecture, "EastCourtyardFascia", Hlp.At(5.25f, 29.8f, (Hlp.H + Hlp.UpperStoreyRise) / 2f), new Vector3(.14f, Hlp.UpperStoreyRise - Hlp.H, 23.5f), Hlp.white);
            Hlp.Box(architecture, "SEExitFascia", Hlp.At(17.0f, 27.65f, (Hlp.H + Hlp.UpperStoreyRise) / 2f), new Vector3(4.3f, Hlp.UpperStoreyRise - Hlp.H, .14f), Hlp.white);
            Hlp.Box(architecture, "SWExitFascia", Hlp.At(14.0f, 55.8f, (Hlp.H + Hlp.UpperStoreyRise) / 2f), new Vector3(2.4f, Hlp.UpperStoreyRise - Hlp.H, .14f), Hlp.white);
            Hlp.Wall(architecture, "EastAlcove318Side", Hlp.At(-18.35f, 24.0f), 90, 3.7f, "3F");
            Hlp.Wall(architecture, "EastBranchNorthStep", Hlp.At(-18.45f, 20.5f), -90, 3.5f, "3F", solid: Hlp.brick);
            Hlp.Wall(architecture, "EastWingEndWall", Hlp.At(-15.6f, 3.5f), -90, 2.2f, "3F", solid: Hlp.white);
            Hlp.Wall(architecture, "EastWingAnnexStep", Hlp.At(-8.5f, 4.0f), 0, 1.0f, "3F");

            // Widened East Lobby Courtyard Glazing wall (pushed to v=29.8 so corridor balances EastServiceStair) & SE exit flush with EastStair (u=17.0)
            Hlp.Wall(architecture, "EastTerraceCourtyardWall", Hlp.At(5.25f, 29.8f), 90, 23.5f, "3F", glazed: true, frosted: true);
            Hlp.LockedExitFacade(architecture, "EastLiftSouthExit", Hlp.At(17.0f, 27.65f), 0, 4.3f, "3F", "비상구");

            // West corridor exit (u=14.0, width 2.4m = exact corridor width) & Open2F3FStair 306 East return
            Hlp.LockedExitFacade(architecture, "SouthWestCorridorExit", Hlp.At(14.0f, 55.8f), 0, 2.4f, "3F", "테라스");
            Hlp.Wall(architecture, "OpenStair306SouthCorner", Hlp.At(-6.5f, 49.8f), 0, 1.6f, "3F");
            Hlp.Box(architecture, "OpenStairEastHeaderApron", Hlp.At(-6.5f, 49.8f, (Hlp.H + Hlp.UpperStoreyRise) / 2f), new Vector3(1.6f, Hlp.UpperStoreyRise - Hlp.H, .13f), Hlp.white, true);

            Hlp.VoidGuard(details, new Hlp.R(-28.0f, 44.5f, -16.5f, 52.5f), skipU1: true, skipV1: true);

            // 3-cable railings mounted strictly on floor cut edges: OpenStair opens West (u=-11, 49..50.2), EastServiceStair has glass+handrail left & cable rail right/end
            Hlp.Add3FCableRailing(details, "OpenStairRailU0",      Hlp.At(-11.0f, 50.2f), Hlp.At(-11.0f, 54.0f));
            Hlp.Add3FCableRailing(details, "OpenStairRailV1",      Hlp.At(-11.0f, 54.0f), Hlp.At( -6.5f, 54.0f));
            Hlp.Add3FCableRailing(details, "OpenStairRailInner",   Hlp.At(-8.83f, 49.0f), Hlp.At(-8.83f, 50.2f));
            Hlp.Add3FCableRailing(details, "EastServiceRailV1",    Hlp.At(-6.0f, 26.5f),  Hlp.At(-1.0f, 26.5f));
            Hlp.Add3FCableRailing(details, "EastServiceRailU1",    Hlp.At(-1.0f, 24.5f),  Hlp.At(-1.0f, 26.5f));
        }

        static void Rooms(GameObject basement)
        {
            void DualDoorHalfFrostedFront(string code, float midV, float halfLen, float wallU, string faceName, float yaw)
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

            // East Wing (319..323, WC-E-W, WC-E-M) calibrated to EastLift (8..13, 18.4..25.5)
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "320", new Hlp.R(-24.5f, 3.5f, -16.7f, 10.5f), "u1", "첨단강의실", "SW Lecture Room");
            DualDoorHalfFrostedFront("320", 7.0f, 3.5f, -16.7f, "U1", 0);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "319", new Hlp.R(-24.5f, 10.5f, -16.7f, 16.8f), "u1", "첨단강의실", "SW Lecture Room");
            DualDoorHalfFrostedFront("319", 13.65f, 3.15f, -16.7f, "U1", 0);
            Hlp.Room(architecture, roofs, "3F", "WC-E-W", new Hlp.R(-24.5f, 16.8f, -16.7f, 20.5f), "u1", "여자 화장실", "Women");

            Hlp.TeachingRoom(architecture, roofs, details, "3F", "322", new Hlp.R(-14.5f, 3.5f, -7.8f, 10.5f), "u0", "첨단강의실", "SW Lecture Room");
            DualDoorHalfFrostedFront("322", 7.0f, 3.5f, -14.5f, "U0", 180);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "321", new Hlp.R(-14.5f, 10.5f, -7.8f, 16.8f), "u0", "첨단강의실", "SW Lecture Room");
            DualDoorHalfFrostedFront("321", 13.65f, 3.15f, -14.5f, "U0", 180);
            Hlp.Room(architecture, roofs, "3F", "WC-E-M", new Hlp.R(-14.5f, 16.8f, -8.5f, 20.5f), "v1", "남자 화장실", "Men", doorOffset: -1.9f);

            // 323-N (projects north at u=-8.5 corner into EastLobby: U0 = 출입구 유리 유리 하얀기둥; V1 = 4 big clear glass windows + white pillar along EastServiceStair)
            var r323N = Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", "323-N", new Hlp.R(-8.5f, 4.5f, 2.0f, 24.46f), "v1", "세미나실", "Seminar Annex", glaze: true, frosted: false, tableCount: 2, doorOffset: 0f);
            foreach (string oldSide in new[] { "V1", "U0" })
            {
                var sideTf = r323N.Find(oldSide);
                if (sideTf) Object.DestroyImmediate(sideTf.gameObject);
            }
            var u0_323N = Hlp.Face(r323N, "U0", Hlp.At(-8.5f, 14.48f), 180);
            Hlp.Panel(u0_323N, "SolidInteriorSide", -9.98f, 6.02f, glazed: false);
            Hlp.Panel(u0_323N, "DoorCornerStileL", 6.02f, 6.08f, glazed: false);
            var d323N = P.Group(u0_323N, "Door_323-N");
            d323N.localPosition = new Vector3(6.58f, 0, 0);
            Hlp.Door(d323N, "3F", "323-N", "세미나실", "Seminar Annex", 1.0f, clear: true, glazedWall: false, addPlaque: true);
            Hlp.Panel(u0_323N, "DoorCornerStileR", 7.08f, 7.16f, glazed: false);
            foreach (var (gn, gx0, gx1) in new[] { ("VendingGlass1", 7.16f, 8.32f), ("VendingGlass2", 8.38f, 9.50f) })
            {
                float gw = gx1 - gx0, gmid = (gx0 + gx1) / 2f;
                Hlp.Box(u0_323N, gn + "Pane", new Vector3(gmid, Hlp.H / 2f, .062f), new Vector3(gw, Hlp.H - .08f, .022f), Hlp.glass, true);
                Hlp.Box(u0_323N, gn + "Sill", new Vector3(gmid, .03f, .06f), new Vector3(gw, .06f, .06f), Hlp.black);
                Hlp.Box(u0_323N, gn + "Head", new Vector3(gmid, Hlp.H - .03f, .06f), new Vector3(gw, .06f, .06f), Hlp.black);
            }
            Hlp.Box(u0_323N, "VendingGlassMullion", new Vector3(8.35f, Hlp.H / 2f, .06f), new Vector3(.06f, Hlp.H, .08f), Hlp.black, true);
            Hlp.Panel(u0_323N, "CornerPillarSeal", 9.50f, 9.98f, glazed: false);
            Hlp.Box(architecture, "WhitePillar323NCorner", Hlp.At(-8.22f, 24.22f, Hlp.H / 2f), new Vector3(.58f, Hlp.H, .56f), Hlp.white, true);

            var v1_323N = Hlp.Face(r323N, "V1", Hlp.At(-3.25f, 24.46f), 90);
            Hlp.Panel(v1_323N, "PillarSealL", -5.25f, -4.69f, glazed: false);
            for (int b = 0; b < 4; b++)
            {
                float bx0 = -4.69f + b * 2.34f, bw = 2.28f, bmid = bx0 + 1.17f;
                Hlp.Box(v1_323N, "MullionL_" + b, new Vector3(bx0, Hlp.H / 2f, .06f), new Vector3(.06f, Hlp.H, .08f), Hlp.black, true);
                Hlp.Box(v1_323N, "BigWindowPane_" + b, new Vector3(bmid, (.12f + Hlp.H - .05f) / 2f, .062f), new Vector3(bw, Hlp.H - .17f, .022f), Hlp.glass, true);
                Hlp.Box(v1_323N, "BigWindowPlinth_" + b, new Vector3(bmid, .06f, .06f), new Vector3(bw, .12f, .08f), Hlp.white, true);
                Hlp.Box(v1_323N, "BigWindowHead_" + b, new Vector3(bmid, Hlp.H - .025f, .06f), new Vector3(bw, .05f, .07f), Hlp.black);
            }
            Hlp.Box(v1_323N, "MullionEnd", new Vector3(4.67f, Hlp.H / 2f, .06f), new Vector3(.06f, Hlp.H, .08f), Hlp.black, true);
            Hlp.Panel(v1_323N, "PillarSealR", 4.67f, 5.25f, glazed: false);
            Hlp.Box(architecture, "EastServiceLeftStairWallApron", Hlp.At(-3.5f, 24.46f, -Hlp.UpperStoreyRise / 2f + .09f), new Vector3(.13f, Hlp.UpperStoreyRise + .18f, 5.0f), Hlp.white, true);
            Hlp.Box(architecture, "EastStairEndWhitePillar", Hlp.At(1.72f, 24.22f, Hlp.H / 2f), new Vector3(.58f, Hlp.H, .60f), Hlp.white, true);

            // Room 323 starts directly past EastStairEndWhitePillar (u=2.0..8.0 north entrance bay out to v=24.0 + classroom u=2..17, v=4.5..18.4)
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "323", new Hlp.R(2.0f, 4.5f, 17.0f, 18.4f), "v1", "첨단강의실", "SW Lecture Room", doubleDoor: true);
            var r323 = architecture.Find("Room323");
            var old323V1 = r323.Find("V1");
            if (old323V1) Object.DestroyImmediate(old323V1.gameObject);
            Hlp.Wall(r323, "V1_BehindEastCore", Hlp.At(12.5f, 18.4f), 90, 9.0f, "3F", solid: Hlp.white);
            Hlp.Wall(r323, "AnnexU0", Hlp.At(2.0f, 21.2f), 180, 5.6f, "3F", solid: Hlp.white);
            Hlp.Wall(r323, "AnnexU1", Hlp.At(8.0f, 21.2f), 0, 5.6f, "3F", solid: Hlp.white);
            Hlp.Wall(r323, "V1", Hlp.At(5.0f, 24.0f), 90, 6.0f, "3F", "323", "첨단강의실", "SW Lecture Room", doorOffset: -0.6f, doubleDoor: true);

            // 318 (12.5m deep, -29..-16.5, 24.0..44.5) & 301..305 (-12.0..-6.5, 29.8..49.0) aligned flush to 29.8 courtyard & 49.0 Open2F3FStair
            Split318(architecture, roofs, details);
            Hlp.UtilityOrServerRoom(architecture, roofs, "3F", "301", new Hlp.R(-12.0f, 29.8f, -6.5f, 32.6f), "u0", "창고", "Storage", racks: false, locked: true);
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "302", new Hlp.R(-12.0f, 32.6f, -6.5f, 36.1f), "u0", "첨단강의실", "SW Lecture Room", glazed: true, sideEntry: true);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", "303", new Hlp.R(-12.0f, 36.1f, -6.5f, 40.1f), "u0", "SW Help Desk", "SW Help Desk", glaze: true);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", "304", new Hlp.R(-12.0f, 40.1f, -6.5f, 43.9f), "u0", "워크샵실", "Workshop Room", glaze: true);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", "305", new Hlp.R(-12.0f, 43.9f, -6.5f, 49.0f), "u0", "프로젝트실", "SW Project Room", glaze: true);

            // Tasks 3 & 4: Symmetric pocket around 315 (-18.5..-8.5, v=60.2): 314 flush to v=57.0 (U0 has 벽 문 팻말 유리1) & 316 projected onto u=-18.5 corner wall
            Hlp.TeachingRoom(architecture, roofs, details, "3F", "316", new Hlp.R(-24.5f, 57.8f, -18.5f, 66.0f), "u1", "PC실습실", "PC Lab", glazed: true, computers: true);
            var r316 = architecture.Find("Room316");
            var old316U1 = r316.Find("U1");
            if (old316U1) Object.DestroyImmediate(old316U1.gameObject);
            var u1_316 = Hlp.Face(r316, "U1", Hlp.At(-18.5f, 61.9f), 0); // local +X = -v -> v_world = 61.9 - lx
            Hlp.Panel(u1_316, "SolidBehind315", -4.10f, 1.65f, glazed: false);
            Hlp.Panel(u1_316, "FrostedCornerBay", 1.65f, 2.65f, glazed: true, frosted: true); // v = 59.25..60.25
            Hlp.Panel(u1_316, "Door316PlaquePier", 2.65f, 2.95f, glazed: false);           // v = 58.95..59.25 (holds 316 plaque north of door!)
            var d316 = P.Group(u1_316, "Door_316");
            d316.localPosition = new Vector3(3.50f, 0, 0);                                   // v = 58.40
            Hlp.Door(d316, "3F", "316", "PC실습실", "PC Lab", 1.0f, false, glazedWall: false, addPlaque: true);
            Hlp.Panel(u1_316, "Door316PillarJamb", 4.00f, 4.10f, glazed: false);
            Hlp.Box(architecture, "EscapePlanPillar3F_NW", Hlp.At(-18.30f, 57.15f, Hlp.H / 2f), new Vector3(1.12f, Hlp.H, .48f), Hlp.white, true);

            Hlp.TeachingRoom(architecture, roofs, details, "3F", "315", new Hlp.R(-18.5f, 60.2f, -8.5f, 66.0f), "v0", "프로그래밍실습실", "Programming Lab", glazed: true, computers: true);
            var r315 = architecture.Find("Room315");
            var old315V0 = r315.Find("V0");
            if (old315V0) Object.DestroyImmediate(old315V0.gameObject);
            var v0_315 = Hlp.Face(r315, "V0", Hlp.At(-13.5f, 60.2f), -90); // u_world = -13.5 - lx
            Hlp.Panel(v0_315, "PierBetween314And315", -5.00f, -4.75f, glazed: false);          // u = -8.50..-8.75
            Hlp.Panel(v0_315, "ProgrammingFrostedBays", -4.75f, 3.25f, glazed: true, frosted: true); // u = -8.75..-16.75 (5 wide frosted bays)
            Hlp.Panel(v0_315, "Door315PlaquePier", 3.25f, 3.55f, glazed: false);               // u = -16.75..-17.05
            var d315 = P.Group(v0_315, "Door_315");
            d315.localPosition = new Vector3(4.10f, 0, 0);                                     // u = -17.60
            Hlp.Door(d315, "3F", "315", "프로그래밍실습실", "Programming Lab", 1.0f, false, glazedWall: false, addPlaque: true);
            Hlp.Panel(v0_315, "CornerSidelight", 4.60f, 5.00f, glazed: true, frosted: true);   // u = -18.10..-18.50 (90-deg corner beside extinguisher)
            var r315RearWallDesks = P.Group(r315, "FrontGlassWorkstations");
            for (int wk = 0; wk < 5; wk++)
            {
                float wu = -15.65f + wk * 1.48f; // spans u = -15.65..-9.73 behind the 5 glass bays
                Hlp.Box(r315RearWallDesks, "CPUBox_" + wk, Hlp.At(wu, 60.95f, .38f), new Vector3(.62f, .74f, .52f), Hlp.chairCream, true);
                Hlp.Box(r315RearWallDesks, "DeskTop_" + wk, Hlp.At(wu, 60.95f, .76f), new Vector3(.64f, .04f, .96f), Hlp.white);
                Hlp.Box(r315RearWallDesks, "Monitor_" + wk, Hlp.At(wu, 60.85f, .98f), new Vector3(.04f, .34f, .50f), Hlp.black);
            }

            Hlp.TeachingRoom(architecture, roofs, details, "3F", "314", new Hlp.R(-8.5f, 57.0f, -0.5f, 66.0f), "v0", "PC실습실", "PC Lab", glazed: true, computers: true);
            var r314 = architecture.Find("Room314");
            foreach (string side in new[] { "V0", "U0" })
            {
                var st = r314.Find(side);
                if (st) Object.DestroyImmediate(st.gameObject);
            }
            Hlp.Wall(r314, "V0", Hlp.At(-4.5f, 57.0f), -90, 8.0f, "3F", solid: Hlp.white);
            var u0_314 = Hlp.Face(r314, "U0", Hlp.At(-8.5f, 61.5f), 180); // v_world = 61.5 + lx, facing -u into 315 pocket
            Hlp.Panel(u0_314, "CorridorCornerWall", -4.50f, -4.15f, glazed: false);            // 벽 (v=57.00..57.35)
            var d314 = P.Group(u0_314, "Door_314");
            d314.localPosition = new Vector3(-3.65f, 0, 0);                                    // 문 (v=57.85)
            Hlp.Door(d314, "3F", "314", "PC실습실", "PC Lab", 1.0f, false, glazedWall: false, addPlaque: false);
            Hlp.Panel(u0_314, "PlaquePier", -3.15f, -2.70f, glazed: false);                    // 팻말 (v=58.35..58.80)
            Hlp.Plaque(u0_314, "314", "PC실습실", "PC Lab", -2.92f);
            Hlp.Panel(u0_314, "FrostedBay_1", -2.70f, -1.30f, glazed: true, frosted: true);    // 유리1 (v=58.80..60.20)
            Hlp.Panel(u0_314, "SharedWallWith315", -1.30f, 4.50f, glazed: false);

            // 313 "창고" (-0.5..3.84, 57.0..59.4): solid corridor wall (V0), steel door on U1 inside WestLift vestibule
            var r313 = Hlp.UtilityOrServerRoom(architecture, roofs, "3F", "313", new Hlp.R(-0.5f, 57.0f, 3.84f, 59.4f), "u1", "창고", "Storage", racks: false, locked: true);
            var old313U1 = r313.Find("U1");
            if (old313U1) Object.DestroyImmediate(old313U1.gameObject);
            Hlp.Wall(r313, "U1", Hlp.At(3.84f, 58.2f), 0, 2.4f, "3F", solid: Hlp.white);
            Hlp.SteelServiceDoor(details, "Room313_SteelStorageDoor", Hlp.At(3.84f, 58.20f), 0, "313", "창고");

            // Tasks 1 & 2: Pull WC-W-M & WC-W-W flush with 313 (v0=57.0) leaving only doorway reveal, and move Men sign left of Door_WC-W-M
            Hlp.Room(architecture, roofs, "3F", "WC-W-M", new Hlp.R(8.16f, 57.0f, 11.4f, 65.4f), "v0", "남자 화장실", "Men", doorOffset: -0.35f);
            Hlp.Room(architecture, roofs, "3F", "WC-W-W", new Hlp.R(11.4f, 57.0f, 14.0f, 66.0f), "v0", "여자 화장실", "Women", doorOffset: 0f);
            var wcWMFront = Hlp.Face(details, "WCWM_CornerSign", Hlp.At(9.18f, 56.96f), -90);
            Hlp.Box(wcWMFront, "Sign", new Vector3(0, 1.58f, -.016f), new Vector3(.18f, .24f, .014f), Hlp.navy);
            Hlp.Label(wcWMFront, "Txt", "Men\n남자", new Vector3(0, 1.58f, -.028f), new Vector2(.16f, .18f), Color.white, 34);

            // 306..312 along 2.4m West corridor (v=50.6..54.6, u=-6.5..14.0) with half-frosted glass bays
            for (int i = 0; i < 7; i++)
            {
                string code = (306 + i).ToString();
                float u0 = -6.5f + i * 2.93f, u1 = u0 + 2.93f;
                Hlp.ProjectOrOfficeRoom(architecture, roofs, "3F", code, new Hlp.R(u0, 50.6f, u1, 54.6f), "v1", "프로젝트실", "SW Project Room", glaze: true, frosted: true);
            }

            Hlp.MatchBasementRestrooms(basement, architecture, "3F",
                new[] { "WC-E-W", "WC-E-M", "WC-W-M", "WC-W-W" },
                new[]
                {
                    new Hlp.R(-24.5f, 16.8f, -16.7f, 20.5f),
                    new Hlp.R(-14.5f, 16.8f,  -8.5f, 20.5f),
                    new Hlp.R(  8.16f, 57.0f, 11.4f, 65.4f),
                    new Hlp.R( 11.4f, 57.0f, 14.0f, 66.0f),
                },
                new[] { "U1", "V1", "V0", "V0" });

            // Task 5 FIX: Preserve Door_WC-E-W intact on U1 (-16.7) right beside 319 while keeping U1 reveals white & V1 walls red brick!
            var wcEWV1 = architecture.Find("RoomWC-E-W/V1/Wall");
            if (wcEWV1) wcEWV1.GetComponent<Renderer>().sharedMaterial = Hlp.brick;
            var wcEWU1 = architecture.Find("RoomWC-E-W/U1");
            if (wcEWU1)
            {
                foreach (string wName in new[] { "Left", "Right", "RestroomReveal-1", "RestroomReveal1", "RestroomTransom" })
                {
                    var wt = wcEWU1.Find(wName);
                    if (wt) wt.GetComponent<Renderer>().sharedMaterial = Hlp.white;
                }
            }
            var wcEMU0Wall = architecture.Find("RoomWC-E-M/U0/Wall");
            if (wcEMU0Wall) wcEMU0Wall.GetComponent<Renderer>().sharedMaterial = Hlp.white;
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
            // Seamless brick corner returns on East brick portal & clean crisp white corridor exterior on West restrooms (WC-W-M, WC-W-W)
            Hlp.Box(architecture, "EastWCEMBrickCornerL", Hlp.At(-14.435f, 20.435f, Hlp.H / 2f), new Vector3(.135f, Hlp.H, .14f), Hlp.brick);
            Hlp.Box(architecture, "EastWCEMBrickCornerR", Hlp.At(-8.565f, 20.435f, Hlp.H / 2f), new Vector3(.135f, Hlp.H, .14f), Hlp.brick);
            var wcWM = architecture.Find("RoomWC-W-M");
            if (wcWM)
            {
                foreach (string sub in new[] { "U0/Wall", "U1/Wall", "V0/Left", "V0/Right", "V0/RestroomReveal-1", "V0/RestroomReveal1", "V0/RestroomTransom", "V0/Door_WC-W-M/OpaqueTransom" })
                {
                    var mr = wcWM.Find(sub)?.GetComponent<MeshRenderer>();
                    if (mr) mr.sharedMaterial = Hlp.white;
                }
            }
            var wcWWV0 = architecture.Find("RoomWC-W-W/V0");
            if (wcWWV0)
            {
                foreach (string sub in new[] { "Left", "Right", "RestroomReveal-1", "RestroomReveal1", "RestroomTransom", "Door_WC-W-W/OpaqueTransom" })
                {
                    var mr = wcWWV0.Find(sub)?.GetComponent<MeshRenderer>();
                    if (mr) mr.sharedMaterial = Hlp.white;
                }
            }
            var wcWWU0 = architecture.Find("RoomWC-W-W/U0");
            if (wcWWU0) Object.DestroyImmediate(wcWWU0.gameObject); // Shared u=11.4 partition already provided by WC-W-M/U1

            // East & West Elevators + Stairwells (with 3F steel grey TPS/PS service doors & unified corridor floor tiles)
            var northLift = Hlp.CopyNorthElevatorHall(basement, architecture, roofs, details, "3F", "3", steelPanelsGrey: true);
            Hlp.BuildNorthStairwellShell(details, "3F", new Hlp.R(13, 18.4f, 17, 25.5f), withCeiling: true);
            Hlp.CopySouthElevatorAndStairwell(basement, architecture, details, "3F", "3", buildCeiling: true, steelPanelsGrey: true);
            foreach (Transform liftTf in new[] { northLift, architecture.Find("SouthElevatorHall") })
            {
                if (!liftTf) continue;
                foreach (var mr in liftTf.GetComponentsInChildren<MeshRenderer>(true))
                    if (mr.gameObject.name.IndexOf("Floor", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        mr.enabled = false;
            }
            var westCoreFloor = details.Find("WestCoreGrayFloor");
            if (westCoreFloor) westCoreFloor.gameObject.SetActive(false);
        }

        static void Fixtures(GameObject basement)
        {
            // East Lobby brick wall fixtures left-to-right per real photo _05: WC-E-M -> Purifier -> Board+Bins -> 90-deg turn -> Vending -> R&D Banner -> Pillar
            var purifier = Hlp.Face(details, "WaterPurifier3F", Hlp.At(-12.75f, 20.74f, 0f), 90);
            Hlp.Box(purifier, "Body", new Vector3(0, .58f, 0), new Vector3(.34f, 1.16f, .36f), Hlp.white, true);
            Hlp.Box(purifier, "NozzleBay", new Vector3(0, .78f, -.18f), new Vector3(.26f, .24f, .02f), Hlp.silver);
            Hlp.Box(purifier, "TopAccent", new Vector3(0, 1.08f, -.185f), new Vector3(.34f, .10f, .01f), Hlp.navy);

            var dir3 = Hlp.Face(details, "DirectoryBoard3F", Hlp.At(-10.85f, 20.56f, 0f), 90);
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
                bins.transform.localPosition = Hlp.At(-10.85f, 20.84f, 0f);
                bins.transform.localRotation = Quaternion.Euler(0, 90, 0);

                var whiteVm = UnityEngine.Object.Instantiate(src.Find("WhiteVendingMachine").gameObject, amen);
                whiteVm.name = "WhiteVendingMachine";
                whiteVm.transform.localPosition = Hlp.At(-8.95f, 22.18f, 0f);
                whiteVm.transform.localRotation = Quaternion.Euler(0, 180, 0);

                var greenVm = UnityEngine.Object.Instantiate(src.Find("GreenVendingMachine").gameObject, amen);
                greenVm.name = "GreenVendingMachine";
                greenVm.transform.localPosition = Hlp.At(-8.95f, 23.33f, 0f);
                greenVm.transform.localRotation = Quaternion.Euler(0, 180, 0);

                var voidBins = UnityEngine.Object.Instantiate(src.Find("WoodRecyclingStation").gameObject, details);
                voidBins.name = "VoidTerraceRecycling";
                voidBins.transform.localPosition = Hlp.At(-16.05f, 52.50f, 0f);
                voidBins.transform.localRotation = Quaternion.identity;
            }

            var rdStand = Hlp.Face(details, "EastLobbyStandBanner3F", Hlp.At(-9.02f, 24.32f, 0f), 160);
            Hlp.Box(rdStand, "Base", new Vector3(0, .02f, 0), new Vector3(.52f, .04f, .30f), Hlp.black);
            Hlp.Box(rdStand, "Board", new Vector3(0, .88f, 0), new Vector3(.52f, 1.62f, .025f), Hlp.yellow, true);
            Hlp.Box(rdStand, "Sheet", new Vector3(0, .78f, -.015f), new Vector3(.46f, 1.15f, .006f), Hlp.white);
            Hlp.Label(rdStand, "Title", "R&D 공고 안내\nOPEN", new Vector3(0, 1.32f, -.02f), new Vector2(.46f, .34f), new Color(.10f, .12f, .16f), 36);

            var eastStairHeader = Hlp.Face(details, "EastServiceStairExitSign", Hlp.At(-6.10f, 25.5f, 2.55f), 180);
            Hlp.ExitSign(eastStairHeader, Vector3.zero);
            Hlp.AddEscapePlanSign(details, "EscapePlan3F_WestLift", Hlp.At(1.80f, 56.92f), -90, "3F");
            Hlp.AddEscapePlanSign(details, "EscapePlan3F_NWTerrace", Hlp.At(-17.88f, 57.15f), 0, "3F");
            Hlp.AddEscapePlanSign(details, "EscapePlan3F_MainEast", Hlp.At(-9.50f, 29.72f), -90, "3F");
            Hlp.AddEscapePlanSign(details, "EscapePlan3F_EastLift", Hlp.At(12.32f, 25.56f), 90, "3F");
            Hlp.Box(details, "EastServiceTopTactile", Hlp.At(-6.20f, 25.5f, .004f), new Vector3(1.94f, .008f, .34f), Hlp.yellow);
            Hlp.StairMouthGuard(details, "EastService3FMouthGuard", Hlp.At(-6.0f, 25.5f), 0f, 2.0f);
            Hlp.FireExtinguisher(details, -18.08f, 59.95f);
            Hlp.FireExtinguisher(details, -16.1f, 20.1f);

            for (float v = 25.5f; v <= 53.5f; v += 3.5f) Hlp.Downlight(details, -14.25f, v, onNavy: true);
            for (float v = 5.0f; v <= 19.5f; v += 3.5f) Hlp.Downlight(details, -15.6f, v);
            for (float u = -17f; u <= 13f; u += 4.0f) Hlp.Downlight(details, u, 55.8f);
            for (float u = -10.0f; u <= 15.0f; u += 4.0f) Hlp.Downlight(details, u, 28.0f);
        }

        static void Split318(Transform architecture, Transform roofs, Transform details)
        {
            var r = new Hlp.R(-29.0f, 24.0f, -16.5f, 44.5f);
            float midV = 34.25f;
            foreach (var (code, v0, v1) in new[] { ("318-1", midV, r.v1), ("318-2", r.v0, midV) })
            {
                Hlp.TeachingRoom(architecture, roofs, details, "3F", code, new Hlp.R(r.u0, v0, r.u1, v1), "u1", "첨단강의실", "SW Lecture Room");
                var frontWall = architecture.Find("Room" + code + "/U1");
                if (frontWall) Object.DestroyImmediate(frontWall.gameObject);
                var divider = architecture.Find("Room" + code + (code == "318-1" ? "/V0" : "/V1"));
                if (divider) Object.DestroyImmediate(divider.gameObject);
            }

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
