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
                new Hlp.R(-28.0f, 59.0f,  0.0f, 66.0f), // West spine: MDF실, 방재실, 전기실, 203-1
                new Hlp.R(-28.0f, 50.5f, -15.5f, 59.0f),// 208, 207, 206, West corridor (v=57.0..59.0)
                new Hlp.R(-15.5f, 44.5f,  0.0f, 59.0f), // North courtyard lounge/passage, 205, OpenStair, WC-W, 204
                new Hlp.R(-27.5f, 34.0f, -15.5f, 44.5f),// 물탱크실, 기계실
                new Hlp.R(-15.5f, 34.0f, -13.5f, 44.5f),// Mechanical vestibule & courtyard turn
                new Hlp.R(-13.5f, 35.0f,  0.0f, 44.5f), // 소화용수, courtyard corridor (v=41.5..44.5), 209 West
                new Hlp.R( -6.0f, 13.5f,  2.0f, 35.0f), // 210, WC-E, EastServiceStair, 209 East + Main E-W corridor (-1..+2)
                new Hlp.R(  2.0f,  4.5f, 21.5f, 29.0f), // 211 Lounge, 212..219 RC Wing, EastLift, EastStair, 216, SE exit lobby
                new Hlp.R(  0.0f, 29.0f, 22.0f, 55.0f), // UpperBluebell, Void2F, 201 Containers, 202
                new Hlp.R(  0.0f, 55.0f, 18.5f, 66.0f), // WestStair, WestLift, 203, 202-203 exit corridor, corridor north of WestCore
            };

            var floorHoles = new[]
            {
                new Hlp.R( 3.6f, 29.0f, 14.8f, 34.616f), // 1F->2F UpperBluebell stair opening
                new Hlp.R( 8.5f, 34.8f, 22.0f, 49.5f),   // 2F central VOID atrium
                new Hlp.R(13.0f, 18.4f, 17.0f, 25.5f),   // East stairwell shaft
                new Hlp.R( 0.0f, 59.4f,  3.6f, 66.0f),   // West stairwell shaft
            };

            var roofHoles = new[]
            {
                new Hlp.R(  3.6f, 29.0f,  14.8f, 34.616f), // UpperBluebell open to 1F/2F slats
                new Hlp.R(  8.5f, 34.8f,  22.0f, 49.5f),   // Void2F open atrium
                new Hlp.R( -6.0f, 24.5f,  -1.0f, 27.15f),  // East service stair opening up to 3F (widened 1:1)
                new Hlp.R(-11.0f, 49.0f,  -6.5f, 54.0f),   // Open2F3FStair opening up to 3F
                new Hlp.R( 13.0f, 18.4f,  17.0f, 25.5f),   // East stairwell continuous shaft
                new Hlp.R(  0.0f, 59.4f,   3.6f, 66.0f),   // West stairwell continuous shaft
            };

            var uBreaks = new[] { -28f, -27.5f, -24.5f, -19.5f, -15.5f, -14.5f, -13.5f, -11f, -10.5f, -8.4f, -6.5f, -6f, -1f, 0f, 1.6f, 2f, 3.6f, 7f, 8.16f, 8.4f, 8.45f, 8.5f, 13f, 13.5f, 14.8f, 15.5f, 17f, 18.5f, 21.5f, 22f };
            var vBreaks = new[] { 4.5f, 13.5f, 16.5f, 17f, 18.4f, 21f, 23.5f, 24.5f, 25.5f, 27.15f, 29f, 34f, 34.616f, 34.8f, 35f, 40f, 40.5f, 42.5f, 44.5f, 49f, 49.5f, 50f, 52.5f, 53f, 54f, 54.5f, 54.8f, 55f, 56f, 57f, 57.5f, 59f, 59.4f, 66f };
            var floors = P.Group(root, "Floors");

            for (int i = 0; i < uBreaks.Length - 1; i++)
            {
                for (int j = 0; j < vBreaks.Length - 1; j++)
                {
                    float u0 = uBreaks[i], u1 = uBreaks[i + 1], v0 = vBreaks[j], v1 = vBreaks[j + 1];
                    float u = (u0 + u1) / 2f, v = (v0 + v1) / 2f;
                    if (!domains.Any(r => r.Contains(u, v))) continue;

                    var patch = new Hlp.R(u0, v0, u1, v1);
                    bool bluebellTopWood = u >= 1.6f && u <= 3.6f && v >= 29.0f && v <= 34.616f;
                    if (!bluebellTopWood && !floorHoles.Any(r => r.Contains(u, v)))
                    {
                        var slab = Hlp.Rect(floors, $"Floor_{i}_{j}", patch, -.09f, .18f, Hlp.tile);
                        slab.gameObject.AddComponent<BoxCollider>();
                    }
                    if (!roofHoles.Any(r => r.Contains(u, v)))
                        Hlp.Rect(roofs, $"Roof_{i}_{j}", patch, Hlp.UpperStoreyRise - .21f, .03f, Hlp.white);
                }
            }

            // White corridor ceilings across non-slatted walkways
            var whiteCeilings = new[]
            {
                new Hlp.R(-24.5f, 57.0f, -11.0f, 59.0f), // West Grad/Utility corridor ending flush at 208 (u=-24.5) & 205 (u=-11.0)
                new Hlp.R(-15.5f, 49.0f, -11.0f, 57.0f), // Continuous passage West of OpenStair (closes v=49..50.5 gap)
                new Hlp.R(-15.5f, 44.5f,  -6.5f, 49.0f), // Lounge204 north courtyard hall
                new Hlp.R(-13.5f, 40.5f,  -6.0f, 44.5f), // Continuous courtyard corridor past 204 straight to protruding CourtyardGlassExit (-13.5)
                new Hlp.R( -6.5f, 40.5f,  -1.0f, 44.5f), // Widened courtyard corridor west of 209 (v=40.5..44.5)
                new Hlp.R( -1.0f, 13.5f,   2.0f, 35.0f), // East gallery corridor (210/WC-E/209 vs 212..214)
                new Hlp.R(  0.0f, 35.0f,   4.0f, 59.4f), // Main E-W corridor north of 201 & WestStair
                new Hlp.R(  3.6f, 49.5f,  13.5f, 54.8f), // Continuous ceiling above 201_W booths, Void2F west & street approach
                new Hlp.R(  3.6f, 54.8f,   8.45f, 57.5f),// Ceiling in front of WestLift & 201 west end
                new Hlp.R(  0.0f, 57.5f,   8.45f, 59.4f),// Corridor east of WestStair/WestLift
                new Hlp.R(  8.4f, 54.5f,  18.5f, 57.5f), // 202 <-> 203 narrowed 3-bay corridor (Room 203 pulled to v=57.5)
                new Hlp.R(  2.0f, 16.5f,   8.0f, 18.4f), // 211 aisle in front of 212 & RC entrance
                new Hlp.R(  2.0f, 18.4f,   8.0f, 25.5f), // 211 Lobby flat white ceiling
                new Hlp.R( 17.0f, 25.5f,  21.5f, 29.0f), // South-East exit lobby beside 216 (pulled flush to v=25.5)
                new Hlp.R( 14.8f, 29.0f,  21.5f, 34.8f), // Walkable balcony south of UpperBluebell
                new Hlp.R(  2.0f, 25.5f,  14.8f, 29.0f), // Hall in front of EastLift
            };
            foreach (var r in whiteCeilings)
                if (r.u1 > r.u0 + .01f && r.v1 > r.v0 + .01f)
                    Hlp.Rect(roofs, "WhiteCorridorCeiling", r, Hlp.H + .05f, .10f, Hlp.white);

            // Stair/corridor edge walls & exterior perimeter closures
            Hlp.Wall(architecture, "CourtyardNorthSolidWall", Hlp.At(-9.75f, 40.5f), 90, 7.5f, "2F"); // continuous white right wall along 204 corridor (u=-13.5..-6.0)
            // Task 2: 2 steel-framed frosted glass bays (NO white corner pillar) joining pulled-closer CourtyardGlassExit (u=-13.50) + white opaque backing behind all glass!
            var cyRetGlass = Hlp.Face(architecture, "CourtyardExitReturnGlass", Hlp.At(-14.50f, 44.05f), -90);
            foreach (var (gx0, gx1, idx) in new[] { (-1.00f, 0.00f, 0), (0.00f, 1.00f, 1) })
            {
                float gw = gx1 - gx0, gmid = (gx0 + gx1) / 2f;
                Hlp.Box(cyRetGlass, "Pane_" + idx, new Vector3(gmid, Hlp.H / 2f, 0), new Vector3(gw - .04f, Hlp.H - .06f, .024f), Hlp.frostedGlass, true);
                Hlp.Box(cyRetGlass, "Bot_" + idx, new Vector3(gmid, .03f, 0), new Vector3(gw, .06f, .06f), Hlp.black);
                Hlp.Box(cyRetGlass, "Top_" + idx, new Vector3(gmid, Hlp.H - .03f, 0), new Vector3(gw, .06f, .06f), Hlp.black);
            }
            foreach (float mx in new[] { -1.00f, 0.00f, 1.00f })
                Hlp.Box(cyRetGlass, "SteelMullion_" + mx, new Vector3(mx, Hlp.H / 2f, 0), new Vector3(.055f, Hlp.H, .065f), Hlp.black, true);
            Hlp.Wall(architecture, "CourtyardGlassOpaqueBackU", Hlp.At(-13.66f, 42.275f), 180, 3.55f, "2F", solid: Hlp.white);
            Hlp.Wall(architecture, "CourtyardGlassOpaqueBackV", Hlp.At(-14.50f, 43.91f), -90, 2.00f, "2F", solid: Hlp.white);
            Hlp.Wall(architecture, "MechVestibuleClose", Hlp.At(-15.5f, 37.25f), 180, 6.5f, "2F");
            Hlp.Box(architecture, "SoffitDrop204U0", Hlp.At(-6.5f, 46.75f, (Hlp.H + Hlp.UpperStoreyRise - .18f) / 2f), new Vector3(4.5f, Hlp.UpperStoreyRise - Hlp.H - .18f, .13f), Hlp.white);
            Hlp.Box(architecture, "SoffitDropWCWV0", Hlp.At(-3.185f, 49.0f, (Hlp.H + Hlp.UpperStoreyRise - .18f) / 2f), new Vector3(.13f, Hlp.UpperStoreyRise - Hlp.H - .18f, 6.37f), Hlp.white);
            Hlp.Wall(architecture, "EastStairAlcoveBackWall", Hlp.At(-6.0f, 25.825f), 180, 2.65f, "2F");
            Hlp.Wall(architecture, "SouthBluebellCap", Hlp.At(21.5f, 31.9f), 0, 5.8f, "2F");
            Hlp.Wall(architecture, "Void2FSouthExterior", Hlp.At(22.0f, 42.15f), 0, 14.7f, "2F");
            Hlp.Wall(architecture, "Void2FSouthWestStep", Hlp.At(20.25f, 49.5f), 90, 3.5f, "2F");
            Hlp.Wall(architecture, "NorthCourtyard206Cap", Hlp.At(-15.5f, 50.5f), 0, 0.01f, "2F"); // flush join at v=50.5

            // Exterior 2F-to-3F slab spandrel bands (y = H .. UpperStoreyRise-0.06) so exterior looks seamlessly solid between 2F and 3F
            float bandH = Hlp.UpperStoreyRise - Hlp.H - .06f;
            float bandY = Hlp.H + bandH / 2f;
            if (bandH > .05f)
            {
                Hlp.Box(architecture, "UpperSlabEast210", Hlp.At(0.5f, 13.5f, bandY), new Vector3(.14f, bandH, 3.0f), Hlp.white);
                Hlp.Box(architecture, "UpperSlabSE216", Hlp.At(21.5f, 22.75f, bandY), new Vector3(12.5f, bandH, .14f), Hlp.white);
                Hlp.Box(architecture, "UpperSlabSouthBluebell", Hlp.At(21.5f, 31.9f, bandY), new Vector3(5.8f, bandH, .14f), Hlp.white);
                Hlp.Box(architecture, "UpperSlabVoidSouth", Hlp.At(22.0f, 42.15f, bandY), new Vector3(14.7f, bandH, .14f), Hlp.white);
                Hlp.Box(architecture, "UpperSlabVoidStep", Hlp.At(20.25f, 49.5f, bandY), new Vector3(.14f, bandH, 3.5f), Hlp.white);
                Hlp.Box(architecture, "UpperSlabSW202", Hlp.At(18.5f, 52.0f, bandY), new Vector3(5.0f, bandH, .14f), Hlp.white);
                Hlp.Box(architecture, "UpperSlabSW203Win", Hlp.At(18.5f, 56.0f, bandY), new Vector3(3.0f, bandH, .14f), Hlp.white);
                Hlp.Box(architecture, "UpperSlabCourtyardWin", Hlp.At(-15.5f, 47.28f, bandY), new Vector3(6.45f, bandH, .14f), Hlp.white);
                Hlp.Box(architecture, "UpperSlabCourtyardExit", Hlp.At(-13.50f, 42.3f, bandY), new Vector3(3.5f, bandH, .14f), Hlp.white);
                Hlp.Box(architecture, "UpperSlabCourtyardRet", Hlp.At(-14.50f, 44.05f, bandY), new Vector3(.14f, bandH, 2.00f), Hlp.white);
            }

            // East service stair alcove widened to 2.65m (v=24.50..27.15) to match 1:1 with 3F East corridor
            var svc = P.Group(details, "EastServiceStairAlcove");
            const int svcSteps = 17;
            const float svcStart = -1.15f, svcRun = 4.85f, svcCenterV = 25.825f, svcStepW = 2.55f;
            float svcTread = svcRun / svcSteps, svcRise = Hlp.UpperStoreyRise / (svcSteps + 1);
            for (int st = 0; st < svcSteps; st++)
            {
                float hTop = (st + 1) * svcRise;
                float uAt = svcStart - (st + .5f) * svcTread;
                Hlp.Box(svc, "Step_" + st, Hlp.At(uAt, svcCenterV, hTop - svcRise / 2f), new Vector3(svcStepW, svcRise, svcTread), Hlp.stone, true);
                Hlp.Box(svc, "Nosing_" + st, Hlp.At(uAt + svcTread / 2f - .012f, svcCenterV, hTop + .003f), new Vector3(svcStepW, .006f, .024f), Hlp.silver);
            }
            var svcSb = Hlp.At(svcStart - .12f, svcCenterV, .07f);
            var svcSt = Hlp.At(svcStart - svcRun, svcCenterV, Hlp.UpperStoreyRise - svcRise - .06f);
            var svcSlope = Hlp.Box(svc, "SlopeSupport", (svcSb + svcSt) / 2f, new Vector3(svcStepW, .12f, Vector3.Distance(svcSb, svcSt)), Hlp.stone);
            svcSlope.localRotation = Quaternion.LookRotation(svcSt - svcSb);
            Hlp.Box(svc, "TopThresholdSlab", Hlp.At(-5.96f, svcCenterV, Hlp.UpperStoreyRise - .06f), new Vector3(svcStepW, .12f, .18f), Hlp.stone, true);
            foreach (var (sidePrefix, wallV, railV) in new[] { ("Left", 24.46f, 24.56f), ("Right", 27.19f, 27.09f) })
            {
                P.Tube(svc, sidePrefix + "WallHandrail", Hlp.At(svcStart - .15f, railV, .86f), Hlp.At(svcStart - svcRun, railV, Hlp.UpperStoreyRise + .86f), .030f, Hlp.black);
                P.Tube(svc, sidePrefix + "BottomReturn", Hlp.At(svcStart - .15f, railV, .86f), Hlp.At(svcStart - .15f, wallV, .86f), .030f, Hlp.black);
                P.Tube(svc, sidePrefix + "TopReturn", Hlp.At(-6.0f, railV, Hlp.UpperStoreyRise + .86f), Hlp.At(-6.65f, railV, Hlp.UpperStoreyRise + .86f), .030f, Hlp.black);
                P.Tube(svc, sidePrefix + "TopWallEnd", Hlp.At(-6.65f, railV, Hlp.UpperStoreyRise + .86f), Hlp.At(-6.65f, wallV, Hlp.UpperStoreyRise + .86f), .030f, Hlp.black);
            }
            Hlp.StairMouthGuard(details, "EastServiceStairMouthGuard", Hlp.At(-1.0f, svcCenterV), 180f, 2.65f);

            // Leave UpperBluebell top (u=3.6) visibly open like real stairs; replace East full wall with a half-height parapet wall (1.10m).
            Hlp.StairMouthGuard(details, "UpperBluebell2FMouthGuard", Hlp.At(3.6f, 31.808f), 180f, 5.616f);
            Hlp.Guard(details, "UpperBluebellEastHalfWall", Hlp.At(9.2f, 29.0f, .55f), new Vector3(.13f, 1.1f, 11.2f));
            Hlp.Wall(architecture, "UpperBluebellSouthMask", Hlp.At(14.8f, 31.808f), 0, 5.616f, "2F");
            Hlp.Wall(architecture, "Void2FNorthFrosted", Hlp.At(8.5f, 42.15f), 180, 14.7f, "2F", glazed: true, frosted: true);
            Hlp.Wall(architecture, "Void2FEastMask", Hlp.At(15.25f, 34.8f), -90, 13.5f, "2F");
            Hlp.Wall(architecture, "Void2FWestAlleyWall", Hlp.At(11.0f, 49.5f), 90, 5.0f, "2F");
            Hlp.Wall(architecture, "Void2FWestMask", Hlp.At(17.75f, 49.5f), 90, 8.5f, "2F");
        }

        static void Rooms(GameObject basement)
        {
            // East RC Wing (212..219, 216) — closed behind solid 212 wall + frosted double glass entrance at u=8.0, v=16.5..18.4!
            Hlp.TeachingRoom(architecture, roofs, details, "2F", "214", new Hlp.R(2.0f, 4.5f, 7.0f, 8.5f), "u1", "RC학사지도실", "RC Advising", locked: true);
            Hlp.TeachingRoom(architecture, roofs, details, "2F", "213", new Hlp.R(2.0f, 8.5f, 7.0f, 12.5f), "u1", "학사지도상담실 2", "Advising 2", locked: true);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "212", new Hlp.R(2.0f, 12.5f, 8.0f, 16.5f), "", "RC융합대학", "RC Convergence College", locked: true);

            // 215 enclosed behind u=8.0 (no side corridor or mint glass wall in 211 Lobby)
            Hlp.Room(architecture, roofs, "2F", "215", new Hlp.R(8.0f, 4.5f, 15.5f, 16.5f), "", "RC라운지", "RC Lounge", locked: true);
            Hlp.AddRoundTableSet(details, "Lounge215TableA", 10.2f, 10.5f);
            Hlp.AddRoundTableSet(details, "Lounge215TableB", 13.2f, 10.5f);
            Hlp.Downlight(details, 10.2f, 10.5f);
            Hlp.Downlight(details, 13.2f, 10.5f);

            // Direct locked frosted double glass entrance from 211 Lobby into RC wing (u=8.0, v=16.5..18.4)
            var rcEnt = Hlp.Face(architecture, "RCCollegeEntrance", Hlp.At(8.0f, 17.45f), 180);
            Hlp.Panel(rcEnt, "TrimL", -0.95f, -0.85f, glazed: true, frosted: true);
            Hlp.Panel(rcEnt, "TrimR", 0.85f, 0.95f, glazed: true, frosted: true);
            var rcDoor = P.Group(rcEnt, "LockedRCEntranceDoor");
            Hlp.Door(rcDoor, "2F", "215", "RC융합대학", "RC Convergence College", 1.70f, clear: true, glazedWall: true, addPlaque: false, locked: true, frosted: true);
            Hlp.Box(rcEnt, "RCSignBacking", new Vector3(0, 2.55f, -.01f), new Vector3(1.76f, .34f, .025f), Hlp.white);
            Hlp.Label(rcEnt, "RCTitle", "RC융합대학", new Vector3(0, 2.55f, -.028f), new Vector2(1.66f, .30f), new Color(.032f, .052f, .10f), 220);

            Hlp.TeachingRoom(architecture, roofs, details, "2F", "219", new Hlp.R(15.5f, 4.5f, 21.5f, 8.5f), "u0", "RC융합대학장실", "RC Dean Office", locked: true);
            Hlp.TeachingRoom(architecture, roofs, details, "2F", "218", new Hlp.R(15.5f, 8.5f, 21.5f, 12.5f), "u0", "RC행정실", "RC Admin", locked: true);
            Hlp.TeachingRoom(architecture, roofs, details, "2F", "217", new Hlp.R(15.5f, 12.5f, 21.5f, 16.5f), "u0", "RC융합대학 행정팀", "RC Admin Team", locked: true);
            var r216 = Hlp.UtilityOrServerRoom(architecture, roofs, "2F", "216", new Hlp.R(17.0f, 16.5f, 21.5f, 25.5f), "v1", "서버실", "Server Room", racks: true, locked: true);
            var door216 = r216.Find("V1/Door_216");
            var noEntry = P.Group(door216, "NoEntryNotice");
            noEntry.localPosition = new Vector3(0, 1.56f, -.004f);
            Hlp.Box(noEntry, "Backing", Vector3.zero, new Vector3(.26f, .090f, .012f), Hlp.white);
            Hlp.Box(noEntry, "Stripe", new Vector3(0, .033f, -.007f), new Vector3(.26f, .022f, .004f), Hlp.red);
            Hlp.Label(noEntry, "Title", "관계자 외 출입금지", new Vector3(0, -.010f, -.010f), new Vector2(.24f, .052f), new Color(.12f, .12f, .14f), 36);

            // East North Utility / Offices (u=-6..-1, v=13.5..42.5) facing E-W corridor (u=-1..+2); non-student spaces locked
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "210", new Hlp.R(-6.0f, 13.5f, -1.0f, 17.5f), "u1", "관리실", "Management Office", locked: true);
            Hlp.Room(architecture, roofs, "2F", "WC-E-M", new Hlp.R(-6.0f, 17.5f, -1.0f, 21.0f), "u1", "남자 화장실", "Men");
            Hlp.Room(architecture, roofs, "2F", "WC-E-W", new Hlp.R(-6.0f, 21.0f, -1.0f, 24.5f), "u1", "여자 화장실", "Women");
            var r209 = Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "209", new Hlp.R(-6.0f, 27.15f, -1.0f, 40.5f), "u1", "커리어플래닝룸", "Career Planning Room", glaze: true, tableCount: 3, doorOffset: -3.0f);
            // Solid white plaster backing behind LeftDirectoryBoard & Mascots (v=27.15..29.50; yaw=0 has +X=-v)
            var old209U1 = r209.Find("U1");
            if (old209U1) Object.DestroyImmediate(old209U1.gameObject);
            var u1_209 = Hlp.Face(r209, "U1", Hlp.At(-1.0f, 33.5f), 0);
            Hlp.Panel(u1_209, "LeftGlass", -7.0f, 2.45f, glazed: true);
            var d209 = P.Group(u1_209, "Door_209");
            d209.localPosition = new Vector3(3.0f, 0, 0);
            Hlp.Door(d209, "2F", "209", "커리어플래닝룸", "Career Planning Room", 1.0f, false, glazedWall: true, addPlaque: true);
            Hlp.Panel(u1_209, "MidGlass", 3.55f, 4.00f, glazed: true);
            Hlp.Panel(u1_209, "RightSolid", 4.00f, 6.35f, glazed: false);

            // North Mechanical Block behind continuous CourtyardNorthSolidWall (v=40.5, no door or side corridor on v=40.5 per Task 3 & photo _24)
            Hlp.UtilityOrServerRoom(architecture, roofs, "2F", "소화용수", new Hlp.R(-13.5f, 35.0f, -6.0f, 40.5f), "", "소화용수", "Fire Water Tank", racks: false, locked: true);
            Hlp.UtilityOrServerRoom(architecture, roofs, "2F", "물탱크실", new Hlp.R(-27.5f, 34.0f, -15.5f, 40.0f), "", "물탱크실", "Water Tank Room", racks: false, locked: true);
            Hlp.UtilityOrServerRoom(architecture, roofs, "2F", "기계실", new Hlp.R(-27.5f, 40.0f, -15.5f, 44.5f), "", "기계실", "Mechanical Room", racks: false, locked: true);

            // Task 5: No interior utility rooms needed on 206..208 north side; place 전기실 door at opposite West dead-end next to 208 (-23.50)
            Hlp.Wall(architecture, "WestServiceCorridorWall", Hlp.At(-17.75f, 59.0f), -90, 13.5f, "2F", "전기실", "전기실", "Electrical Room", doorOffset: 5.75f, locked: true);
            var r203_1 = Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "203-1", new Hlp.R(-6.5f, 56.05f, 0.0f, 66.0f), "u1", "의료AI프로젝트실", "Healthcare AI Project Room", tableCount: 1, doorOffset: 3.2f);
            Hlp.Box(architecture, "SeamWC_203_1", Hlp.At(-.065f, 56.00f, Hlp.H / 2f), new Vector3(.18f, Hlp.H, .14f), Hlp.white, true);
            var leaf203_1 = r203_1.Find("U1/Door_203-1/Leaf0");
            if (leaf203_1)
            {
                Hlp.Box(leaf203_1, "VisionFrame", new Vector3(.27f, 1.46f, 0), new Vector3(.20f, 1.30f, .054f), Hlp.silver);
                Hlp.Box(leaf203_1, "VisionGlass", new Vector3(.27f, 1.46f, 0), new Vector3(.15f, 1.24f, .062f), Hlp.frostedGlass);
            }

            // Task 4: Room 205 (문서보존실) without EXIT sign and Door_205 pushed closer to the v=59.0 corner
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "208", new Hlp.R(-28.0f, 52.5f, -24.5f, 59.0f), "u1", "대학원 행정팀", "Graduate School Admin", doorOffset: -2.2f, locked: true);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "207", new Hlp.R(-24.5f, 51.5f, -19.5f, 57.0f), "v1", "대학원 부원장실", "Graduate Assoc. Dean", doorOffset: -1.3f, locked: true);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "206", new Hlp.R(-19.5f, 50.5f, -15.5f, 57.0f), "v1", "미래혁신지원센터", "MIRAE Innovation Center", doorOffset: 1.1f, locked: true);
            Hlp.ProjectOrOfficeRoom(architecture, roofs, "2F", "205", new Hlp.R(-11.0f, 54.0f, -6.5f, 59.0f), "u0", "문서보존실", "Graduate Document Room", doorOffset: 1.55f, locked: true);

            // Restrooms & Seminar 204 inline along u=-6.5..0; Task 2: 204 V0 = 1 solid side bay + door + 4 central glass bays + 1 solid side bay!
            Hlp.Room(architecture, roofs, "2F", "WC-W-W", new Hlp.R(-6.5f, 49.0f, 0.0f, 52.5f), "u1", "여자 화장실", "Women");
            Hlp.Room(architecture, roofs, "2F", "WC-W-M", new Hlp.R(-6.5f, 52.5f, 0.0f, 55.95f), "u1", "남자 화장실", "Men");
            Hlp.TeachingRoom(architecture, roofs, details, "2F", "204", new Hlp.R(-6.5f, 44.5f, 0.0f, 49.0f), "v0", "세미나실", "Seminar Room", glazed: true);
            var r204 = architecture.Find("Room204");
            var old204V0 = r204.Find("V0");
            if (old204V0) Object.DestroyImmediate(old204V0.gameObject);
            var v0_204 = Hlp.Face(r204, "V0", Hlp.At(-3.25f, 44.5f), -90);
            Hlp.Panel(v0_204, "EastSolidSide", -3.25f, -2.45f, glazed: false);
            var d204 = P.Group(v0_204, "Door_204");
            d204.localPosition = new Vector3(-1.95f, 0, 0);
            Hlp.Door(d204, "2F", "204", "세미나실", "Seminar Room", 1.0f, false, glazedWall: false, addPlaque: true);
            Hlp.Panel(v0_204, "CentralGlass4", -1.45f, 2.35f, glazed: true, frosted: true); // 3.80m / 0.95m = exact 4 frosted glass bays
            Hlp.Panel(v0_204, "WestSolidSide", 2.35f, 3.25f, glazed: false);

            // South-West Rooms (202 flush at v=54.5 with 201_BlueW, 203 flush against WestLift wall u=8.16!)
            Hlp.TeachingRoom(architecture, roofs, details, "2F", "202", new Hlp.R(13.5f, 49.5f, 18.5f, 54.5f), "v1", "학생창업보육실", "SW Startups Incubator", glazed: true);
            var r202 = architecture.Find("Room202");
            var old202U0 = r202.Find("U0");
            if (old202U0) Object.DestroyImmediate(old202U0.gameObject);
            var u0_202 = Hlp.Face(r202, "U0", Hlp.At(13.5f, 52.00f), 180);
            Hlp.Panel(u0_202, "LeftSolid", -2.50f, -2.35f, glazed: false);
            var d202Alley = P.Group(u0_202, "Door_202_Alley");
            d202Alley.localPosition = new Vector3(-1.85f, 0, 0);
            Hlp.Door(d202Alley, "2F", "202", "학생창업보육실", "SW Startups Incubator", 1.0f, false, glazedWall: true, addPlaque: true);
            Hlp.Panel(u0_202, "RightFrosted", -1.30f, -.20f, glazed: true, frosted: true);
            Hlp.Panel(u0_202, "BehindBoothSolid", -.20f, 2.50f, glazed: false);
            foreach (var leaf in new[] { u0_202.Find("Door_202_Alley/Leaf0"), r202.Find("V1/Door_202/Leaf0") })
            {
                if (!leaf) continue;
                Hlp.Box(leaf, "UsageNoticeSheet", new Vector3(-.04f, 1.42f, -.026f), new Vector3(.22f, .30f, .004f), Hlp.white);
            }
            Hlp.Box(u0_202, "SWCenterPlaque", new Vector3(-2.72f, 1.34f, -.016f), new Vector3(.18f, .12f, .010f), Hlp.navy);
            Hlp.TeachingRoom(architecture, roofs, details, "2F", "203", new Hlp.R(8.40f, 57.50f, 18.50f, 66.0f), "v0", "피지컬AI프로젝트실", "Physical AI Project Room", glazed: true);

            // East & West Elevators + Stairwells (aligned vertically to B1 & 1F; open overhead into 3F)
            Hlp.CopyNorthElevatorHall(basement, architecture, roofs, details, "2F", "2");
            Hlp.BuildNorthStairwellShell(details, "2F", new Hlp.R(13, 18.4f, 17, 25.5f), withCeiling: false);
            Hlp.CopySouthElevatorAndStairwell(basement, architecture, details, "2F", "2", buildCeiling: false);

            // Task 4: Pulled-closer CourtyardGlassExit (u=-13.50, v=42.30) with full-height opaque frosted side glass (no top/bottom clear bands)
            Hlp.LockedExitFacade(architecture, "CourtyardGlassExit", Hlp.At(-13.50f, 42.30f), 180, 3.50f, "2F", "중정 비상구");
            var cyExitTf = architecture.Find("CourtyardGlassExit");
            foreach (string sideName in new[] { "Left", "Right" })
            {
                var sideObj = cyExitTf.Find(sideName);
                if (sideObj) Object.DestroyImmediate(sideObj.gameObject);
            }
            foreach (var (sx0, sx1, sidx) in new[] { (-1.75f, -0.90f, 0), (0.90f, 1.75f, 1) })
            {
                float sw = sx1 - sx0, smid = (sx0 + sx1) / 2f;
                Hlp.Box(cyExitTf, "FullFrostedSide_" + sidx, new Vector3(smid, Hlp.H / 2f, .06f), new Vector3(sw - .04f, Hlp.H - .08f, .024f), Hlp.frostedGlass, true);
                Hlp.Box(cyExitTf, "FullFrostedBot_" + sidx,  new Vector3(smid, .03f, .06f), new Vector3(sw, .06f, .06f), Hlp.black);
                Hlp.Box(cyExitTf, "FullFrostedTop_" + sidx,  new Vector3(smid, Hlp.H - .03f, .06f), new Vector3(sw, .06f, .06f), Hlp.black);
                Hlp.Box(cyExitTf, "FullFrostedStile_" + sidx, new Vector3(sidx == 0 ? sx0 : sx1, Hlp.H / 2f, .06f), new Vector3(.055f, Hlp.H, .065f), Hlp.black, true);
            }
            var loungeWinWall = Hlp.Face(architecture, "LoungeWestWindowWall", Hlp.At(-15.50f, 47.275f), 180);
            Hlp.Panel(loungeWinWall, "SolidLeft", -3.225f, -1.70f, glazed: false);
            Hlp.Panel(loungeWinWall, "SolidRight", 1.70f, 3.225f, glazed: false);
            Hlp.Box(loungeWinWall, "WindowSillWall", new Vector3(0, .35f, 0), new Vector3(3.40f, .70f, .13f), Hlp.white, true);
            Hlp.Box(loungeWinWall, "WindowGlass", new Vector3(0, 1.62f, 0), new Vector3(3.32f, 1.82f, .025f), Hlp.frostedGlass);
            Hlp.Box(loungeWinWall, "WindowHdrBlack", new Vector3(0, 2.69f, 0), new Vector3(3.46f, .32f, .14f), Hlp.black, true);
            Hlp.Box(loungeWinWall, "WindowBotBlack", new Vector3(0, .72f, 0), new Vector3(3.46f, .05f, .14f), Hlp.black);
            Hlp.Box(loungeWinWall, "WindowTransomBlack", new Vector3(0, 1.32f, 0), new Vector3(3.42f, .06f, .14f), Hlp.black);
            foreach (float mx in new[] { -1.70f, 0f, 1.70f })
                Hlp.Box(loungeWinWall, "WindowMullion_" + mx, new Vector3(mx, 1.70f, 0), new Vector3(.06f, 2.00f, .14f), Hlp.black);
            Hlp.LockedExitFacade(architecture, "East210Exit", Hlp.At(0.5f, 13.5f), -90, 3.0f, "2F", "비상구");
            // SouthEast216Exit joins flush at v=25.5 corner with no side window; solid panel fills v=27.3..29.0
            var seExit = Hlp.Face(architecture, "SouthEast216Exit", Hlp.At(21.5f, 27.25f), 0);
            Hlp.Panel(seExit, "Right", -1.75f, -0.05f, glazed: false);
            var seDoor = P.Group(seExit, "LockedExitDoor");
            seDoor.localPosition = new Vector3(0.85f, 0, 0);
            Hlp.Door(seDoor, "2F", "EXIT", "비상구", "Exit", 1.70f, clear: true, glazedWall: true, addPlaque: false, locked: true, frosted: true);
            Hlp.ExitSign(seDoor, new Vector3(0, 2.65f, -.035f));
            Hlp.Wall(architecture, "SouthWest203Window", Hlp.At(18.50f, 56.00f), 0, 3.00f, "2F", glazed: true, frosted: true);

            // Restroom frosted glass doors inside 2F (all 4 open u1 SOUTH onto corridor!)
            Hlp.MatchBasementRestrooms(basement, architecture, "2F",
                new[] { "WC-E-M", "WC-E-W", "WC-W-M", "WC-W-W" },
                new[]
                {
                    new Hlp.R(-6.0f, 17.5f, -1.0f, 21.0f),
                    new Hlp.R(-6.0f, 21.0f, -1.0f, 24.5f),
                    new Hlp.R(-6.5f, 52.5f,  0.0f, 55.95f),
                    new Hlp.R(-6.5f, 49.0f,  0.0f, 52.5f),
                },
                new[] { "U1", "U1", "U1", "U1" });
            foreach (var (facePath, shiftX) in new[]
            {
                ("RoomWC-E-W/V1", -.065f),
                ("RoomWC-E-W/V0",  .065f),
                ("RoomWC-E-M/V1", -.065f),
                ("RoomWC-E-M/V0",  .065f),
                ("Room210/V1",    -.065f),
            })
            {
                var part = architecture.Find(facePath);
                if (!part) continue;
                foreach (string wpart in new[] { "Wall", "WallSkirting" })
                {
                    var tp = part.Find(wpart);
                    if (!tp) continue;
                    if (facePath == "RoomWC-E-W/V1" && wpart == "Wall") tp.GetComponent<Renderer>().sharedMaterial = Hlp.white;
                    tp.localPosition = new Vector3(tp.localPosition.x + shiftX, tp.localPosition.y, tp.localPosition.z);
                    tp.localScale = new Vector3(tp.localScale.x - .13f, tp.localScale.y, tp.localScale.z);
                }
            }
            foreach (string wcName in new[] { "RoomWC-E-M", "RoomWC-E-W" })
            {
                var wc = architecture.Find(wcName);
                if (!wc) continue;
                foreach (string sub in new[] { "U1/Left", "U1/Right", "U1/RestroomReveal-1", "U1/RestroomReveal1", "U1/RestroomTransom", "U1/Door_WC-E-M/OpaqueTransom", "U1/Door_WC-E-W/OpaqueTransom", "U1/Wall" })
                {
                    var mr = wc.Find(sub)?.GetComponent<MeshRenderer>();
                    if (mr) mr.sharedMaterial = Hlp.white;
                }
            }
            var wcWWStairWall = architecture.Find("RoomWC-W-W/U0/Wall");
            if (wcWWStairWall) wcWWStairWall.GetComponent<Renderer>().sharedMaterial = Hlp.white;
            var wcWMStairWall = architecture.Find("RoomWC-W-M/U0/Wall");
            if (wcWMStairWall) wcWMStairWall.GetComponent<Renderer>().sharedMaterial = Hlp.white;
            var wcWMVestibuleWall = architecture.Find("RoomWC-W-M/V1/Wall");
            if (wcWMVestibuleWall) wcWMVestibuleWall.GetComponent<Renderer>().sharedMaterial = Hlp.white;
            // Eliminate Z-fighting at (-6.50, 49.0) & (-6.50, 52.5) beside Open2F3FStair
            var r204V1 = architecture.Find("Room204/V1");
            if (r204V1) Object.DestroyImmediate(r204V1.gameObject);
            var wcWWV1 = architecture.Find("RoomWC-W-W/V1");
            if (wcWWV1) Object.DestroyImmediate(wcWWV1.gameObject);
            foreach (var v0Face in new[] { architecture.Find("RoomWC-W-W/V0"), architecture.Find("RoomWC-W-M/V0") })
            {
                if (!v0Face) continue;
                foreach (string wpart in new[] { "Wall", "WallSkirting" })
                {
                    var tp = v0Face.Find(wpart);
                    if (!tp) continue;
                    tp.localPosition = new Vector3(tp.localPosition.x - .065f, tp.localPosition.y, tp.localPosition.z);
                    tp.localScale = new Vector3(tp.localScale.x - .13f, tp.localScale.y, tp.localScale.z);
                }
            }

            // Solid white wall connecting UpperBluebell railing (u=3.6) directly to containers/Void2F (u=8.5), with NO corridor protruding wall
            Hlp.Wall(architecture, "ContainerScreenWall", Hlp.At(9.20f, 34.70f), 90, 11.2f, "2F", solid: Hlp.white);
            Hlp.Box(architecture, "ContainerScreenSkirt", new Vector3(-34.70f, -.80f, -9.20f), new Vector3(.12f, 1.60f, 11.2f), Hlp.white);
        }

        static void Containers201()
        {
            var group = P.Group(details, "Containers201");
            // Flush L-shaped 201 startup booth street (ZERO wall/container gaps; single glass entrance between Blue and Navy booths; West end sealed!):
            var specs = new[]
            {
                ("201_Gray",   4.30f, 34.70f,  6.30f, 38.20f, Hlp.contGray,  false, "u0", "u1"),
                ("201_Blue",   4.30f, 38.20f,  6.30f, 41.80f, Hlp.contBlue,  false, "u0", "u1"),
                ("201_Navy",   4.30f, 43.60f,  6.30f, 47.70f, Hlp.contNavy,  false, "u0", "u1"),
                ("201_White",  4.30f, 47.70f,  6.30f, 51.80f, Hlp.contWhite, false, "u0", "u1"),
                ("201_BlueW",  6.30f, 51.80f,  9.90f, 54.50f, Hlp.contBlue,  false, "v1", "v0"),
                ("201_WhiteW", 9.90f, 51.80f, 13.50f, 54.50f, Hlp.contWhite, false, "v1", "v0"),
            };

            // Glass double entrance FLUSH between 201_Blue (v=41.8) and 201_Navy (v=43.6) leading into enclosed 201 interior street (2.55m flush height!)
            var streetGate = Hlp.Face(architecture, "ContainerStreetEntrance", Hlp.At(4.30f, 42.70f), 180f);
            Hlp.Box(streetGate, "TrimL", new Vector3(-0.84f, 1.275f, 0), new Vector3(.12f, 2.55f, .06f), Hlp.silver, true);
            Hlp.Box(streetGate, "TrimR", new Vector3( 0.84f, 1.275f, 0), new Vector3(.12f, 2.55f, .06f), Hlp.silver, true);
            Hlp.Box(streetGate, "TransomHdr", new Vector3(0, 2.425f, 0), new Vector3(1.56f, .25f, .08f), Hlp.contGray, true);
            Hlp.Box(streetGate, "SideReturnL", new Vector3(-0.90f, 1.275f, 1.00f), new Vector3(.08f, 2.55f, 2.00f), Hlp.contBlue, true);
            Hlp.Box(streetGate, "SideReturnR", new Vector3( 0.90f, 1.275f, 1.00f), new Vector3(.08f, 2.55f, 2.00f), Hlp.contNavy, true);
            Hlp.Box(streetGate, "TopCanopy",   new Vector3( 0.00f, 2.55f,  1.00f), new Vector3(1.80f, .08f, 2.00f), Hlp.contGray, true);
            var gateDoor = P.Group(streetGate, "Door_201_Entrance");
            Hlp.Door(gateDoor, "2F", "201", "학생창업보육실 입구", "Startup Street", 1.54f, clear: true, glazedWall: true, addPlaque: false);

            foreach (var (name, u0, v0, u1, v1, mat, hasSign, winEdge, openEdge) in specs)
            {
                var c = P.Group(group, name);
                float cu = (u0 + u1) / 2f, cv = (v0 + v1) / 2f;
                float du = u1 - u0, dv = v1 - v0;
                const float ch = 2.55f;
                Hlp.Box(c, "Roof", Hlp.At(cu, cv, ch), new Vector3(dv, .08f, du), mat, true);

                if (winEdge != "u0" && openEdge != "u0") Hlp.Box(c, "WallU0", Hlp.At(u0 + .05f, cv, ch / 2), new Vector3(dv - .02f, ch, .10f), mat, true);
                if (winEdge != "u1" && openEdge != "u1") Hlp.Box(c, "WallU1", Hlp.At(u1 - .05f, cv, ch / 2), new Vector3(dv - .02f, ch, .10f), mat, true);
                if (winEdge != "v0" && openEdge != "v0") Hlp.Box(c, "WallV0", Hlp.At(cu, v0 + .05f, ch / 2), new Vector3(.10f, ch, du - .02f), mat, true);
                if (winEdge != "v1" && openEdge != "v1") Hlp.Box(c, "WallV1", Hlp.At(cu, v1 - .05f, ch / 2), new Vector3(.10f, ch, du - .02f), mat, true);

                // Corridor-facing window face with ribbed corrugated steel profile
                float span = winEdge == "u0" ? dv : du;
                float winW = Mathf.Min(1.25f, span - .5f);
                float side = (span - winW) / 2f;
                Vector3 faceAt = winEdge == "u0" ? Hlp.At(u0, cv) : Hlp.At(cu, v1);
                var wf = Hlp.Face(c, "WindowFace", faceAt, winEdge == "u0" ? 180f : 90f);
                Hlp.Box(wf, "FrontL", new Vector3(-span / 2f + side / 2f, ch / 2f, 0), new Vector3(side, ch, .10f), mat, true);
                Hlp.Box(wf, "FrontR", new Vector3( span / 2f - side / 2f, ch / 2f, 0), new Vector3(side, ch, .10f), mat, true);
                Hlp.Box(wf, "FrontLow", new Vector3(0, .32f, 0), new Vector3(winW, .64f, .10f), mat, true);
                Hlp.Box(wf, "FrontHigh", new Vector3(0, 2.25f, 0), new Vector3(winW, .60f, .10f), mat, true);
                Hlp.Box(wf, "WindowGlass", new Vector3(0, 1.30f, 0), new Vector3(winW, 1.30f, .025f), Hlp.glass);
                for (float rx = -span / 2f + .2f; rx <= span / 2f - .2f; rx += .32f)
                    Hlp.Box(wf, "Rib", new Vector3(rx, ch / 2f, -.045f), new Vector3(.04f, ch, .04f), mat);

                // Interior-street-facing open booth frame + side walls + interior doorway
                float openSpan = openEdge == "u1" ? dv : du;
                Vector3 openAt = openEdge == "u1" ? Hlp.At(u1, cv) : Hlp.At(cu, v0);
                var op = Hlp.Face(c, "OpenFace", openAt, openEdge == "u1" ? 0f : -90f);
                float doorW = 0.96f, jambSide = Mathf.Max(.2f, (openSpan - doorW) / 2f);
                Hlp.Box(op, "PierL", new Vector3(-openSpan / 2f + jambSide / 2f, ch / 2f, 0), new Vector3(jambSide, ch, .10f), mat, true);
                Hlp.Box(op, "PierR", new Vector3( openSpan / 2f - jambSide / 2f, ch / 2f, 0), new Vector3(jambSide, ch, .10f), mat, true);
                Hlp.Box(op, "Header", new Vector3(0, 2.32f, 0), new Vector3(doorW, .46f, .10f), mat, true);

                // Booth interior furnishings per real booth photos (two folding tables + chairs + whiteboard + notice sheet)
                var desk = P.Instance(c, "TwoSeatFoldingDesk", "Desk", Hlp.At(cu, cv, 0f));
                desk.localRotation = Quaternion.Euler(0, openEdge == "u1" ? 90 : 0, 0);
                P.Instance(c, "BlueMeshChair", "Chair0", Hlp.At(cu + (openEdge == "u1" ? .28f : -.32f), cv + (openEdge == "u1" ? -.38f : .26f), 0f));
                P.Instance(c, "BlueMeshChair", "Chair1", Hlp.At(cu + (openEdge == "u1" ? -.28f : .32f), cv + (openEdge == "u1" ? .38f : -.26f), 0f));
                Hlp.Box(c, "BoothNotice", Hlp.At(cu + (openEdge == "u1" ? -.88f : 0f), cv + (openEdge == "v0" ? 1.15f : .35f), 1.45f),
                    openEdge == "u1" ? new Vector3(.56f, .44f, .02f) : new Vector3(.02f, .44f, .56f), Hlp.white);

                if (hasSign)
                {
                    var plaqueParent = Hlp.Face(c, "PlaqueMount", Hlp.At(u0 - .06f, v1 - .18f, 0f), 180);
                    Hlp.Plaque(plaqueParent, "201", "학생창업보육실", "Startup Incubator", .2f);
                }
            }

            // Interior container lounge alcove beside 202 (folding table + 3 ottomans + attached marble bar desk & stools along Void2F glass)
            Hlp.Box(group, "StreetMarbleDeskTop", Hlp.At(8.18f, 43.20f, .88f), new Vector3(6.80f, .05f, .52f), Hlp.stone, true);
            for (float bv = 40.2f; bv <= 46.2f; bv += 2.0f)
                Hlp.Box(group, "StreetMarbleBracket", Hlp.At(8.34f, bv, .72f), new Vector3(.05f, .30f, .34f), Hlp.white);
            for (int st = 0; st < 5; st++)
            {
                float sv = 40.4f + st * 1.40f;
                Hlp.Box(group, "StreetStoolSeat_" + st, Hlp.At(7.72f, sv, .62f), new Vector3(.34f, .06f, .34f), Hlp.contGray, true);
                Hlp.Box(group, "StreetStoolStem_" + st, Hlp.At(7.72f, sv, .31f), new Vector3(.06f, .62f, .06f), Hlp.black);
                Hlp.Box(group, "StreetStoolBase_" + st, Hlp.At(7.72f, sv, .02f), new Vector3(.34f, .03f, .34f), Hlp.silver);
            }
            Hlp.Box(group, "AlleyFoldingTableTop", Hlp.At(11.0f, 49.68f, .74f), new Vector3(.26f, .04f, 1.15f), Hlp.white, true);
            Hlp.Box(group, "AlleyFoldingTableLeg", Hlp.At(11.0f, 49.68f, .37f), new Vector3(.22f, .74f, 1.00f), Hlp.silver);
            for (int ot = 0; ot < 3; ot++)
                Hlp.Box(group, "AlleyOttoman_" + ot, Hlp.At(13.15f, 50.70f + ot * .44f, .22f), new Vector3(.40f, .44f, .40f), Hlp.black, true);

            for (float v = 35f; v <= 53f; v += 1.8f)
                Hlp.Rect(group, "MeshStripV", new Hlp.R(0.3f, v, 8.3f, v + .035f), Hlp.H - .05f, .025f, Hlp.meshCeil);
            for (float u = 0.6f; u <= 8.1f; u += 1.15f)
                Hlp.Rect(group, "MeshStripU", new Hlp.R(u, 35f, u + .035f, 53f), Hlp.H - .05f, .025f, Hlp.meshCeil);
            for (float v = 36.5f; v <= 51.5f; v += 4.2f)
            {
                foreach (float lightU in new[] { 2.0f, 7.3f })
                {
                    var p = Hlp.At(lightU, v, 2.38f);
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
        }

        static void LoungeAndFixtures(GameObject basement)
        {
            var lobby211 = P.Group(details, "Lounge211");

            // Two paired white cafe tables with white, lime-green, and slate-blue chairs matching 211 photo
            var lime = new Color(.60f, .86f, .36f);
            var skyGray = new Color(.54f, .66f, .74f);
            var whiteMat = Hlp.white;
            void AddPhotoCafeTable(string n, float u, float v, (float angDeg, Material seatMat)[] chairs)
            {
                var t = P.Group(lobby211, n);
                t.localPosition = Hlp.At(u, v);
                P.Cylinder(t, "WhiteTop", new Vector3(0, .72f, 0), new Vector3(.92f, .022f, .92f), whiteMat, Quaternion.identity);
                P.Cylinder(t, "Pedestal", new Vector3(0, .36f, 0), new Vector3(.055f, .35f, .055f), Hlp.silver, Quaternion.identity);
                foreach (float rad in new[] { 0f, 90f, 180f, 270f })
                    Hlp.Box(t, "Foot" + rad, new Vector3(.18f * Mathf.Cos(rad * Mathf.Deg2Rad), .02f, .18f * Mathf.Sin(rad * Mathf.Deg2Rad)), new Vector3(.34f, .024f, .04f), Hlp.silver);
                var col = t.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0, .42f, 0);
                col.size = new Vector3(1.18f, .84f, 1.18f);
                t.gameObject.layer = Hlp.obstacle;
                foreach (var (angDeg, mat) in chairs)
                {
                    float a = angDeg * Mathf.Deg2Rad;
                    var ch = Hlp.Face(t, "Chair_" + angDeg, new Vector3(.68f * Mathf.Cos(a), 0, .68f * Mathf.Sin(a)), 0);
                    ch.localRotation = Quaternion.LookRotation(-ch.localPosition);
                    Hlp.Box(ch, "Seat", new Vector3(0, .43f, 0), new Vector3(.45f, .055f, .44f), mat, true);
                    Hlp.Box(ch, "Back", new Vector3(0, .65f, -.19f), new Vector3(.44f, .34f, .055f), mat);
                    foreach (int sx in new[] { -1, 1 })
                        foreach (int sz in new[] { -1, 1 })
                            Hlp.Box(ch, $"Leg_{sx}_{sz}", new Vector3(sx * .18f, .21f, sz * .16f), new Vector3(.03f, .42f, .03f), Hlp.silver);
                }
            }
            var limeMat = Hlp.Surface("2F_CafeChairLime", lime);
            var skyMat = Hlp.Surface("2F_CafeChairSky", skyGray);
            AddPhotoCafeTable("Table211_A", 3.9f, 21.1f, new[] { (35f, whiteMat), (155f, skyMat), (275f, limeMat) });
            AddPhotoCafeTable("Table211_B", 5.5f, 21.8f, new[] { (65f, skyMat), (195f, whiteMat), (310f, skyMat) });

            // Front wall "RC융합대학 YONSEI" freestanding crest + 3D lettering monument
            var monument = Hlp.Face(lobby211, "RCYonseiMonument", Hlp.At(4.55f, 16.76f, 0f), 90);
            Hlp.Box(monument, "Plinth", new Vector3(0, .06f, 0), new Vector3(3.60f, .12f, .36f), whiteMat, true);
            Hlp.Box(monument, "HeaderBand", new Vector3(.30f, .96f, -.06f), new Vector3(1.65f, .28f, .06f), Hlp.navy);
            Hlp.Label(monument, "HeaderText", "RC융합대학", new Vector3(.30f, .96f, -.095f), new Vector2(1.55f, .24f), Color.white, 210);
            P.Cylinder(monument, "CrestOuter", new Vector3(-1.18f, .52f, -.04f), new Vector3(.56f, .06f, .56f), Hlp.contBlue, Quaternion.Euler(90, 0, 0));
            P.Cylinder(monument, "CrestInner", new Vector3(-1.18f, .52f, -.075f), new Vector3(.40f, .02f, .40f), whiteMat, Quaternion.Euler(90, 0, 0));
            Hlp.Box(monument, "YonseiShadow", new Vector3(.34f, .52f, -.04f), new Vector3(2.15f, .52f, .08f), Hlp.silver);
            Hlp.Box(monument, "YonseiFace", new Vector3(.34f, .52f, -.085f), new Vector3(2.10f, .48f, .03f), whiteMat);
            Hlp.Label(monument, "YonseiLetters", "YONSEI", new Vector3(.34f, .52f, -.105f), new Vector2(2.00f, .44f), new Color(.14f, .20f, .34f), 320);

            // Concrete right wall (u=7.92, v=18.4..25.5): two RC poster bulletin boards, louvered panel door, and black A-stand
            void AddPosterBoard(string n, float vCenter, Material[] cards, string[] captions)
            {
                var b = Hlp.Face(lobby211, n, Hlp.At(7.92f, vCenter, 0f), 180);
                Hlp.Box(b, "Frame", new Vector3(0, 1.62f, -.015f), new Vector3(2.26f, 1.24f, .03f), Hlp.navy);
                Hlp.Box(b, "Header", new Vector3(0, 2.15f, -.033f), new Vector3(2.18f, .14f, .01f), Hlp.contBlue);
                Hlp.Label(b, "HeaderText", "RC융합대학 안내", new Vector3(-.62f, 2.15f, -.042f), new Vector2(.88f, .11f), Color.white, 70, TextAnchor.MiddleLeft);
                for (int k = 0; k < 6; k++)
                {
                    float cx = -.72f + (k % 3) * .72f;
                    float cy = k < 3 ? 1.80f : 1.30f;
                    Hlp.Box(b, "Poster_" + k, new Vector3(cx, cy, -.034f), new Vector3(.62f, .44f, .008f), cards[k % cards.Length]);
                    if (k < captions.Length)
                        Hlp.Label(b, "PosterCap_" + k, captions[k], new Vector3(cx, cy, -.041f), new Vector2(.56f, .36f), Color.white, 56);
                }
            }
            var goldMat = Hlp.Surface("2F_PosterGold", new Color(.84f, .64f, .22f));
            var coralMat = Hlp.Surface("2F_PosterCoral", new Color(.76f, .34f, .24f));
            AddPosterBoard("PosterBoard_North", 23.35f, new[] { Hlp.contBlue, skyMat, whiteMat, goldMat, Hlp.contNavy, coralMat }, new[] { "RC 프로그램", "특강 안내", "동아리", "포럼", "워크숍", "공모전" });
            AddPosterBoard("PosterBoard_South", 20.65f, new[] { coralMat, Hlp.navy, limeMat, Hlp.contBlue, goldMat, Hlp.contNavy }, new[] { "호메로스", "미래 INVEST", "FORUM", "학술제", "멘토링", "모집" });

            var utilPanel = Hlp.Face(lobby211, "RightUtilityPanelDoor", Hlp.At(7.92f, 18.85f, 0f), 180);
            Hlp.Box(utilPanel, "Frame", new Vector3(0, 1.05f, -.012f), new Vector3(.78f, 2.04f, .024f), whiteMat);
            for (int lv = 0; lv < 7; lv++)
                Hlp.Box(utilPanel, "Louver_" + lv, new Vector3(0, .55f + lv * .18f, -.026f), new Vector3(.54f, .055f, .008f), Hlp.silver);

            var aFrame = Hlp.Face(lobby211, "RightAFrameStand", Hlp.At(7.45f, 19.35f, 0f), 155);
            Hlp.Box(aFrame, "FrontLeaf", new Vector3(0, .54f, -.09f), new Vector3(.56f, 1.04f, .03f), Hlp.black, true);
            Hlp.Box(aFrame, "BackLeaf", new Vector3(0, .54f, .09f), new Vector3(.56f, 1.04f, .03f), Hlp.black);
            Hlp.Box(aFrame, "PosterSheet", new Vector3(0, .56f, -.108f), new Vector3(.48f, .86f, .006f), whiteMat);

            // Left wall (u=-0.92, v=28.32): Convergence Hall directory board & 4 Yonsei eagle mascot standees
            var dirBoard = Hlp.Face(lobby211, "LeftDirectoryBoard", Hlp.At(-0.92f, 28.32f, 0f), 0);
            Hlp.Box(dirBoard, "Frame", new Vector3(0, 1.66f, -.015f), new Vector3(2.10f, 1.10f, .03f), whiteMat);
            Hlp.Box(dirBoard, "Header", new Vector3(0, 2.13f, -.033f), new Vector3(2.04f, .14f, .01f), Hlp.navy);
            Hlp.Label(dirBoard, "Title", "컨버전스홀 층별 안내", new Vector3(-.52f, 2.13f, -.042f), new Vector2(.95f, .10f), Color.white, 72, TextAnchor.MiddleLeft);
            Hlp.Label(dirBoard, "Col1", "3F  강의실 301-323 / 강당 318\n2F  RC융합대학 / 201-219", new Vector3(-.48f, 1.62f, -.038f), new Vector2(.92f, .72f), new Color(.14f, .16f, .20f), 50, TextAnchor.UpperLeft);
            Hlp.Label(dirBoard, "Col2", "1F  메인로비 / 강의실 101-113\nB1  주차장 / 코어홀 / 기계실", new Vector3(.50f, 1.62f, -.038f), new Vector2(.92f, .72f), new Color(.14f, .16f, .20f), 50, TextAnchor.UpperLeft);

            var mascotCoords = new[] { (27.55f, .68f), (28.03f, 1.05f), (28.51f, .90f), (28.97f, .64f) };
            for (int m = 0; m < mascotCoords.Length; m++)
            {
                var (mv, mh) = mascotCoords[m];
                var st = Hlp.Face(lobby211, "MascotStandee_" + m, Hlp.At(-0.78f, mv, 0f), 0);
                Hlp.Box(st, "Base", new Vector3(0, .015f, 0), new Vector3(.30f, .03f, .18f), Hlp.silver, true);
                Hlp.Box(st, "Body", new Vector3(0, mh * .48f + .03f, 0), new Vector3(.34f, mh * .85f, .025f), m % 2 == 0 ? skyMat : whiteMat);
                Hlp.Box(st, "Belly", new Vector3(0, mh * .38f + .03f, -.016f), new Vector3(.22f, mh * .42f, .008f), whiteMat);
                Hlp.Box(st, "Cap", new Vector3(0, mh * .86f + .03f, -.016f), new Vector3(.26f, mh * .16f, .012f), Hlp.contNavy);
            }

            Hlp.ExitSign(Hlp.Face(lobby211, "EastWCExitMarker", Hlp.At(-0.88f, 16.8f, 0f), 0), new Vector3(0, 2.52f, -.03f));

            // 211 ceiling 4-way cassette AC + neat downlight grid
            var ac = P.Group(lobby211, "CeilingCassetteAC");
            ac.localPosition = Hlp.At(4.8f, 22.0f, Hlp.H - .025f);
            Hlp.Box(ac, "Panel", Vector3.zero, new Vector3(.95f, .04f, .95f), whiteMat);
            Hlp.Box(ac, "Grille", new Vector3(0, -.022f, 0), new Vector3(.56f, .006f, .56f), Hlp.silver);
            foreach (float u in new[] { 2.8f, 4.8f, 6.8f })
                foreach (float v in new[] { 18.2f, 20.8f, 23.4f, 25.8f })
                    Hlp.Downlight(lobby211, u, v);

            // Task 5: Lounge204 tables & chairs clustered closer to the Courtyard Window (u=-14.35, v=45.5..49.4), leaving wide -12.35 lane to 206
            var lounge = P.Group(details, "Lounge204");
            Hlp.AddRoundTableSet(lounge, "RoundTable0", -14.35f, 45.5f);
            Hlp.AddRoundTableSet(lounge, "RoundTable1", -14.35f, 47.4f);

            var hi = Hlp.Face(lounge, "HighTable", Hlp.At(-14.7f, 49.4f), 180);
            Hlp.Box(hi, "Top", new Vector3(0, 1.02f, 0), new Vector3(1.5f, .04f, .75f), Hlp.white, true);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Hlp.Box(hi, "Leg", new Vector3(sx * .68f, .51f, sz * .32f), new Vector3(.04f, 1.02f, .04f), Hlp.white);

            Hlp.AddVendingAndRecycling(basement, details, Hlp.At(6.27f, 53.10f), 180, includeVending: false);

            Hlp.AddEscapePlanSign(details, "EscapePlan2F_WestLift", Hlp.At(2.85f, 59.32f), -90, "2F");

            for (float v = 15.5f; v <= 57.5f; v += 3.5f) Hlp.Downlight(details, 0.9f, v);
            Hlp.Downlight(details, -2.5f, 58.0f);
            for (float u = -26f; u <= -12f; u += 3.5f) Hlp.Downlight(details, u, 58.0f);
            for (float u = -14.5f; u <= -2f; u += 3.5f) Hlp.Downlight(details, u, 42.5f);
            Hlp.Downlight(details, 5.8f, 56.2f);
            Hlp.Downlight(details, 5.8f, 58.2f);
            Hlp.Downlight(details, 10.5f, 56.0f);
            Hlp.Downlight(details, 14.5f, 56.0f);
        }
    }
}
