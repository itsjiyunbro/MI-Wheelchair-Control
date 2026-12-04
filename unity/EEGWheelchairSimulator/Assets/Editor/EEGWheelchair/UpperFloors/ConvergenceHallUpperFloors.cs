using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using P = EEGWheelchairSimulator.Editor.ConvergenceHallClassroomProps;
using Hlp = EEGWheelchairSimulator.Editor.ConvergenceHallUpperFloorHelpers;

namespace EEGWheelchairSimulator.Editor
{
    public static class ConvergenceHallUpperFloors
    {
        [MenuItem("Tools/EEG Wheelchair/Build Convergence Hall 2F And 3F")]
        public static void BuildAndValidate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Hlp.LoadMaterials();
            EditorSceneManager.OpenScene(ConvergenceHallB1Setup.ScenePath);

            var b1 = GameObject.Find("ConvergenceHallB1");
            var first = GameObject.Find("ConvergenceHall1F");
            if (!b1 || !first)
                throw new InvalidOperationException("ConvergenceHallB1 and ConvergenceHall1F must exist in scene first.");

            // Destroy old 2F / 3F instances if rebuilding
            foreach (string oldName in new[] { "ConvergenceHall2F", "ConvergenceHall3F" })
            {
                var old = GameObject.Find(oldName);
                if (old) UnityEngine.Object.DestroyImmediate(old);
            }

            var asset2 = ConvergenceHallSecondFloor.BuildPrefab(b1);
            var asset3 = ConvergenceHallThirdFloor.BuildPrefab(b1);

            Vector3 firstOrigin = first.transform.position;
            var second = (GameObject)PrefabUtility.InstantiatePrefab(asset2);
            second.transform.position = firstOrigin + Vector3.up * Hlp.StoreyRise;
            PrefabUtility.RecordPrefabInstancePropertyModifications(second.transform);

            var third = (GameObject)PrefabUtility.InstantiatePrefab(asset3);
            third.transform.position = firstOrigin + Vector3.up * (Hlp.StoreyRise + Hlp.UpperStoreyRise);
            PrefabUtility.RecordPrefabInstancePropertyModifications(third.transform);

            PrepareFirstFloorConnections(first);
            BuildSiteAndFirstFloorRoofCaps(first.transform);
            ConnectUpperStairs(first, second, third);
            ConfigureAllFloorNavigation(firstOrigin);
            BuildFourFloorElevators(b1, first, second, third);

            // Reset wheelchair to B1 default start
            var movement = UnityEngine.Object.FindFirstObjectByType<WheelchairMovement>();
            var basementSpawn = ConvergenceHallB1Setup.Plan(745, 830, .5f);
            movement.transform.SetPositionAndRotation(basementSpawn, Quaternion.identity);
            UnityEngine.Object.FindFirstObjectByType<CameraFollow>().SnapToTarget();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.SaveScene(scene, ConvergenceHallFirstFloor.Scene, true);
            AssetDatabase.SaveAssets();

            Debug.Log("UPPER_FLOORS_BUILT: 2F (201-219, 203-1, containers, lounge, services) and 3F (301-323, auditorium 318, project rooms) connected to B1/1F.");
            ConvergenceHallUpperFloorsValidation.BeginChecks();
        }

        public static void ReconnectIfPresent()
        {
            var b1 = GameObject.Find("ConvergenceHallB1");
            var first = GameObject.Find("ConvergenceHall1F");
            var second = GameObject.Find("ConvergenceHall2F");
            var third = GameObject.Find("ConvergenceHall3F");
            if (!b1 || !first || !second || !third) return;
            Hlp.LoadMaterials();
            PrepareFirstFloorConnections(first);
            BuildSiteAndFirstFloorRoofCaps(first.transform);
            ConnectUpperStairs(first, second, third);
            ConfigureAllFloorNavigation(first.transform.position);
            BuildFourFloorElevators(b1, first, second, third);
        }

        static void PrepareFirstFloorConnections(GameObject first)
        {
            // Open 1F stairwell ceilings and UpperBluebell 2F-height baffles in the unified scene
            var upperBack = first.transform.Find("Details/UpperStairBack");
            if (upperBack)
            {
                upperBack.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(upperBack.gameObject);
            }
            var yonsei = first.transform.Find("Details/UpperBluebell/YonseiLetters");
            if (yonsei)
            {
                yonsei.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(yonsei.gameObject);
            }
            foreach (string path in new[]
            {
                "Details/NorthStairwell/StairwellCeiling",
                "Details/NorthStairwell/HighFrontWall",
                "Details/SouthStairwell/StairwellCeiling",
                "Details/UpperStairHighReturn",
                "Details/UpperGalleryEnd",
                "Details/UpperStairLandingHeader",
                "Details/UpperGalleryStub",
                "Details/UpperBluebell/LandingSofa",
                "Details/UpperBluebell/TallWindowWall",
            })
            {
                var obj = first.transform.Find(path);
                if (obj)
                {
                    obj.gameObject.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(obj.gameObject);
                }
            }
            // Clamp 1F stairwell perimeter walls cleanly below 2F floor elevation (y=4.50m) to eliminate floor corner protrusions
            foreach (string wallPath in new[]
            {
                "Details/NorthStairwell/BackWall",
                "Details/NorthStairwell/LeftWall",
                "Details/NorthStairwell/RightWall",
                "Details/SouthStairwell/LeftWall",
                "Details/SouthStairwell/RightWall",
                "Details/SouthStairwell/BackWall",
            })
            {
                var wall = first.transform.Find(wallPath);
                if (wall && wall.localScale.y > 4.46f)
                {
                    wall.localScale = new Vector3(wall.localScale.x, 4.46f, wall.localScale.z);
                    wall.localPosition = new Vector3(wall.localPosition.x, 2.23f, wall.localPosition.z);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(wall);
                }
            }
        }

        static void BuildSiteAndFirstFloorRoofCaps(Transform first)
        {
            var old = GameObject.Find("ConvergenceHallSiteExtensions");
            if (old) UnityEngine.Object.DestroyImmediate(old);

            var site = new GameObject("ConvergenceHallSiteExtensions").transform;
            site.position = first.position;

            // Keep 1F Bluebell tall glazing only up to 1F ceiling (y=4.42m) so clear glass doesn't poke into 2F above UpperLanding
            var glass1F = AssetDatabase.LoadAssetAtPath<Material>(Hlp.Mats + "BluebellRailGlass.mat") ?? Hlp.glass;
            for (int i = 0; i < 5; i++)
            {
                float uWin = 14.8f - (i * 2.6f + 1.25f);
                Hlp.Box(site, "Bluebell1FWindowPane_" + i, Hlp.At(uWin, 34.71f, 2.21f), new Vector3(.025f, 4.42f, 2.55f), glass1F);
                Hlp.Box(site, "Bluebell1FWindowMullion_" + i, Hlp.At(14.8f - i * 2.6f, 34.71f, 2.21f), new Vector3(.09f, 4.42f, .09f), Hlp.black);
            }

            // Cap uncovered 1F podium roofs (u=19..40.2 where 2F steps back) ABOVE Navy_* slat backing (3.04m) so no black backing pokes into 2F atrium views!
            float podiumRoofY = Hlp.H + .27f;
            Hlp.Rect(site, "Podium1FRoof_East", new Hlp.R(18.5f, 0.0f, 37.2f, 25.5f), podiumRoofY, .10f, Hlp.white);
            Hlp.Rect(site, "Podium1FRoof_CenterSouth", new Hlp.R(19.0f, 25.5f, 40.2f, 36.6f), podiumRoofY, .10f, Hlp.white);
            Hlp.Rect(site, "Podium1FRoof_West", new Hlp.R(19.0f, 36.6f, 37.2f, 66.0f), podiumRoofY, .10f, Hlp.white);

            // Seal the 1F->2F plenum cavity around UpperBluebell opening (y = 1F+H = 7.35m up to 2F floor = 9.00m) so raw black 1F slat backing is hidden
            float plenumDropH = Hlp.StoreyRise - Hlp.H + .06f;
            float plenumMidY = Hlp.StoreyRise - plenumDropH / 2f + .02f;
            Hlp.Box(site, "BluebellAtriumPlenumV0", Hlp.At(11.5f, 29.0f, plenumMidY), new Vector3(.14f, plenumDropH, 20.0f), Hlp.white);
            Hlp.Box(site, "BluebellAtriumPlenumU1", Hlp.At(14.8f, 31.81f, plenumMidY), new Vector3(5.64f, plenumDropH, .14f), Hlp.white);
            Hlp.Box(site, "BluebellAtriumPlenumU0", Hlp.At(3.6f, 31.81f, Hlp.StoreyRise - .16f), new Vector3(5.64f, .30f, .14f), Hlp.white);

            // 3F courtyard rooftop terrace slab (over 2F roof at y = StoreyRise + UpperStoreyRise - 0.095), clear of Open2F3FStair opening
            float terraceY = Hlp.StoreyRise + Hlp.UpperStoreyRise - .095f;
            Hlp.Rect(site, "Terrace3FPaving_West", new Hlp.R(-6.5f, 28.5f, 17.0f, 50.6f), terraceY, .06f, Hlp.stone);
            Hlp.Rect(site, "Terrace3FPaving_South", new Hlp.R(14.0f, 50.6f, 17.0f, 58.0f), terraceY, .06f, Hlp.stone);

            // Hillside retaining plinth beneath the North half (u=-29.5..-0.35) where terrain rises behind B1/1F up to 2F level (y=8.92m)
            float fullPlinthH = Hlp.StoreyRise * 2f - .08f; // spans y=0 (B1) to y=8.92m (just below 2F floor)
            float plinthMidY = -Hlp.StoreyRise + fullPlinthH / 2f;
            Hlp.Box(site, "NorthHillsidePlinth", Hlp.At(-14.925f, 33.0f, plinthMidY), new Vector3(69.0f, fullPlinthH, 29.15f), Hlp.stone);

            // Extended campus ground apron seated just below Ground elevation (-4.53m relative to 1F) with non-overlapping edges
            var groundGo = GameObject.Find("Ground");
            Material groundMat = groundGo ? groundGo.GetComponent<Renderer>().sharedMaterial : Hlp.stone;
            Hlp.Rect(site, "CampusGroundApronNorth", new Hlp.R(-34.0f, -4.0f, -0.5f, 70.0f), -Hlp.StoreyRise - .039f, .02f, groundMat);
            Hlp.Rect(site, "CampusGroundApronWest", new Hlp.R(-0.5f, 66.0f, 42.0f, 72.0f), -Hlp.StoreyRise - .039f, .02f, groundMat);
            Hlp.Rect(site, "CampusGroundApronEast", new Hlp.R(-0.5f, -6.0f, 42.0f, 0.0f), -Hlp.StoreyRise - .039f, .02f, groundMat);
        }

        static void ConnectUpperStairs(GameObject first, GameObject second, GameObject third)
        {
            // Remove previous upper stair connectors
            foreach (var floor in new[] { second, third })
            {
                var details = floor.transform.Find("Details");
                foreach (var old in details.Cast<Transform>().Where(t => t.name.EndsWith("ConnectedStair") || t.name == "Open2F3FStair").ToArray())
                    UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            // 1F -> 2F & 2F -> 3F North & South Core Stairwells
            ConnectCoreStairRun(first, second, "1F2F_NorthConnectedStair", east: true, Hlp.StoreyRise);
            ConnectCoreStairRun(second, third, "2F3F_NorthConnectedStair", east: true, Hlp.UpperStoreyRise);
            ConnectCoreStairRun(first, second, "1F2F_SouthConnectedStair", east: false, Hlp.StoreyRise);
            ConnectCoreStairRun(second, third, "2F3F_SouthConnectedStair", east: false, Hlp.UpperStoreyRise);

            // 2F -> 3F Open Switchback Stair (photos 04 & 09)
            BuildOpenSwitchback2F3F(second, third);
        }

        static void ConnectCoreStairRun(GameObject lowerFloor, GameObject upperFloor, string name, bool east, float storeyRise)
        {
            var upperDetails = upperFloor.transform.Find("Details");
            var connected = P.Group(upperDetails, name);
            Vector3 anchor = east ? Hlp.At(15f, 25.5f) : Hlp.At(1.8f, 59.4f);
            float yaw = east ? 90f : -90f;
            connected.position = lowerFloor.transform.TransformPoint(anchor);
            connected.rotation = lowerFloor.transform.rotation * Quaternion.Euler(0, yaw, 0);

            float width = east ? 3.80f : 3.26f;
            float depth = east ? 6.95f : 6.40f;
            const int count = 13;
            float start = east ? .95f : 1.25f, landingDepth = .95f, mid = storeyRise / 2f;
            float turn = depth - landingDepth;
            float tread = (turn - start) / count;
            float rise = mid / count;
            float laneWidth = (width - .12f) / 2f;
            float lowerX = (east ? 1 : -1) * (laneWidth + .12f) / 2f;
            float upperX = -lowerX;

            void Surface(string n, Vector3 pos, Vector3 size)
            {
                var s = Hlp.Box(connected, n, pos, size, Hlp.stairTile);
                s.gameObject.AddComponent<BoxCollider>();
            }

            for (int i = 0; i < count; i++)
            {
                float lh = (i + 1) * rise;
                float lz = start + (i + .5f) * tread;
                Surface("LowerTread" + i, new Vector3(lowerX, lh / 2f, lz), new Vector3(laneWidth, lh, tread));
                float uh = mid + (i + 1) * rise;
                float uhEff = (i == count - 1) ? uh - .007f : uh;
                float uz = turn - (i + .5f) * tread;
                Surface("ReturnTread" + i, new Vector3(upperX, uhEff - rise / 2f, uz), new Vector3(laneWidth, rise, tread));
                Hlp.Box(connected, "LowerNosing" + i, new Vector3(lowerX, lh + .003f, lz - tread / 2f + .012f), new Vector3(laneWidth, .006f, .023f), Hlp.silver);
                Hlp.Box(connected, "ReturnNosing" + i, new Vector3(upperX, uhEff + .003f, uz + tread / 2f - .012f), new Vector3(laneWidth, .006f, .023f), Hlp.silver);
            }
            Surface("MidLanding", new Vector3(0, mid - .075f, turn + landingDepth / 2f), new Vector3(width, .15f, landingDepth));
            var slabBottom = new Vector3(upperX, mid - .16f, turn);
            var slabTop = new Vector3(upperX, storeyRise - .16f, start);
            var slab = Hlp.Box(connected, "ReturnSupport", (slabBottom + slabTop) / 2f, new Vector3(laneWidth, .15f, Vector3.Distance(slabBottom, slabTop)), Hlp.stairTile);
            slab.localRotation = Quaternion.LookRotation(slabTop - slabBottom);

            // Lower & Upper landing slabs bridging door thresholds (offset by a few mm to avoid Z-fighting with floor slabs)
            if (east)
            {
                Surface("LowerApproach", new Vector3(0, -.094f, start / 2f), new Vector3(width, .18f, start));
                Surface("UpperLanding", new Vector3(upperX, storeyRise - .091f, (.32f + start) / 2f), new Vector3(laneWidth, .18f, start - .32f));
                Surface("UpperBridge", new Vector3(0, storeyRise - .091f, .16f), new Vector3(width, .18f, .32f));
            }
            else
            {
                if (lowerFloor.name == "ConvergenceHall1F")
                    Surface("LowerApproach", new Vector3(0, -.094f, start / 2f), new Vector3(width, .18f, start));
                Surface("UpperBridge", new Vector3(-.06f, storeyRise - .090f, start / 2f), new Vector3(3.48f, .18f, start));
            }

            foreach (int side in new[] { -1, 1 })
            {
                float x = lowerX + side * (laneWidth / 2f - .055f);
                Hlp.AddStairRail(connected, new Vector3(x, .03f, start), new Vector3(x, mid, turn));
                x = upperX + side * (laneWidth / 2f - .055f);
                Hlp.AddStairRail(connected, new Vector3(x, mid, turn), new Vector3(x, storeyRise, start));
                if (east)
                    Hlp.AddStairRail(connected, new Vector3(x, storeyRise, start), new Vector3(x, storeyRise, .32f));
            }
            if (!east && upperFloor.name == "ConvergenceHall3F")
                Hlp.AddStairRail(connected, new Vector3(lowerX - laneWidth / 2f + .05f, storeyRise, start), new Vector3(lowerX + laneWidth / 2f - .05f, storeyRise, start));
            Hlp.AddStairRail(connected, new Vector3(-width / 2f + .05f, mid, depth - .065f), new Vector3(width / 2f - .05f, mid, depth - .065f));

            var upperDoorObj = upperDetails.Find(east ? "NorthStairwell/StairDoor" : "SouthStairwell/StairDoor")
                ?? upperDetails.Find(east ? "NorthStairwell/StairDoor" : "SouthStairwell");
            var upperDoor = upperDoorObj ? upperDoorObj.GetComponent<InteractiveDoor>() : null;
            Vector3[] path;
            if (east)
            {
                path = new[]
                {
                    new Vector3(lowerX * .50f, 0, -.35f),
                    new Vector3(lowerX * .50f, 0, .43f),
                    new Vector3(lowerX, 0, .68f),
                    new Vector3(lowerX, 0, start),
                    new Vector3(lowerX, mid, turn),
                    new Vector3(lowerX, mid, turn + .46f),
                    new Vector3(upperX, mid, turn + .46f),
                    new Vector3(upperX, mid, turn),
                    new Vector3(upperX, storeyRise, start),
                    new Vector3(upperX, storeyRise, .22f),
                    new Vector3(upperX * .50f, storeyRise, .05f),
                    new Vector3(upperX * .50f, storeyRise, -.82f),
                };
            }
            else
            {
                bool from1F = lowerFloor.name == "ConvergenceHall1F";
                path = from1F
                    ? new[]
                    {
                        new Vector3(lowerX * .50f, 0, -.35f),
                        new Vector3(lowerX * .50f, 0, .43f),
                        new Vector3(lowerX, 0, .60f),
                        new Vector3(lowerX, 0, start),
                        new Vector3(lowerX, mid, turn),
                        new Vector3(lowerX, mid, turn + .46f),
                        new Vector3(upperX, mid, turn + .46f),
                        new Vector3(upperX, mid, turn),
                        new Vector3(upperX, storeyRise, start),
                        new Vector3(upperX, storeyRise, .60f),
                        new Vector3(-1.55f, storeyRise, .60f),
                        new Vector3(-2.45f, storeyRise, .60f),
                    }
                    : new[]
                    {
                        new Vector3(-2.45f, 0, 1.00f),
                        new Vector3(-1.55f, 0, 1.00f),
                        new Vector3(lowerX, 0, 1.00f),
                        new Vector3(lowerX, 0, start),
                        new Vector3(lowerX, mid, turn),
                        new Vector3(lowerX, mid, turn + .46f),
                        new Vector3(upperX, mid, turn + .46f),
                        new Vector3(upperX, mid, turn),
                        new Vector3(upperX, storeyRise, start),
                        new Vector3(upperX, storeyRise, .60f),
                        new Vector3(-1.55f, storeyRise, .60f),
                        new Vector3(-2.45f, storeyRise, .60f),
                    };
            }
            connected.gameObject.AddComponent<StairWalkRoute>().Configure(path, upperDoor);
        }

        static void BuildOpenSwitchback2F3F(GameObject second, GameObject third)
        {
            // Open Switchback 2F <-> 3F in shaft u=-11.0..-6.5 (width 4.50m centered at -8.75), v=49.0..54.0 (depth 5.0m)
            var g = P.Group(third.transform.Find("Details"), "Open2F3FStair");
            g.position = second.transform.TransformPoint(Hlp.At(-8.75f, 49.0f));
            g.rotation = second.transform.rotation * Quaternion.Euler(0, -90f, 0);

            const float width = 4.50f, depth = 5.00f, lowerStart = .35f, upperStart = 1.20f, landingDepth = 1.00f;
            float mid = 2.20f; // Raised turnaround height for real open headroom
            const int lowerCount = 13, upperCount = 9;
            float turn = depth - landingDepth;
            float lowerTread = (turn - lowerStart) / lowerCount;
            float upperTread = (turn - upperStart) / upperCount;
            float riseLower = mid / lowerCount;
            float riseUpper = (Hlp.UpperStoreyRise - mid) / upperCount;
            float laneWidth = (width - .16f) / 2f;
            float lowerX = -(laneWidth + .16f) / 2f;
            float upperX = -lowerX;

            void Surface(string n, Vector3 pos, Vector3 size, Material mat = null)
            {
                var s = Hlp.Box(g, n, pos, size, mat ?? Hlp.stone);
                s.gameObject.AddComponent<BoxCollider>();
            }

            for (int i = 0; i < lowerCount; i++)
            {
                float lh = (i + 1) * riseLower;
                float lz = lowerStart + (i + .5f) * lowerTread;
                Surface("LowerTread" + i, new Vector3(lowerX, lh / 2f, lz), new Vector3(laneWidth, lh, lowerTread));
                // Stepped center spine strictly below LowerTread line (y = 0..lh) so handrails never merge with a tall wall
                Hlp.Box(g, "OpenStairCenterDividerStep_" + i, new Vector3(0, lh / 2f, lz), new Vector3(.14f, lh, lowerTread + .005f), Hlp.white, true);
            }
            for (int i = 0; i < upperCount; i++)
            {
                float uh = mid + (i + 1) * riseUpper;
                float uhEff = (i == upperCount - 1) ? uh - .007f : uh;
                float uz = turn - (i + .5f) * upperTread;
                Surface("ReturnTread" + i, new Vector3(upperX, uhEff - riseUpper / 2f, uz), new Vector3(laneWidth, riseUpper, upperTread));
            }
            Surface("MidLanding", new Vector3(0, mid / 2f, turn + landingDepth / 2f), new Vector3(width, mid, landingDepth));
            var sb = new Vector3(upperX, mid - .14f, turn);
            var st = new Vector3(upperX, Hlp.UpperStoreyRise - .14f, upperStart);
            var slab = Hlp.Box(g, "ReturnSupport", (sb + st) / 2f, new Vector3(laneWidth, .14f, Vector3.Distance(sb, st)), Hlp.white);
            slab.localRotation = Quaternion.LookRotation(st - sb);
            Surface("UpperLanding", new Vector3(upperX, Hlp.UpperStoreyRise - .102f, upperStart / 2f), new Vector3(laneWidth, .18f, upperStart));
            Surface("LowerApproach", new Vector3(lowerX, -.094f, lowerStart / 2f), new Vector3(laneWidth, .18f, lowerStart));
            Hlp.Box(g, "TopTactilePad", new Vector3(upperX, Hlp.UpperStoreyRise + .004f, upperStart - .19f), new Vector3(laneWidth, .008f, .34f), Hlp.yellow);
            Hlp.Box(g, "BottomTactilePad", new Vector3(lowerX, .004f, -.25f), new Vector3(laneWidth, .008f, .34f), Hlp.yellow);

            // Tasks 2 & 3: Remove protruding left wall at floor level (CeilingApronSouth kept overhead only at y>=H); center spine stays below MidLanding & LowerTread
            float shaftH = Hlp.UpperStoreyRise - .185f;
            float lowerCeilingH = Hlp.H; // 2.85m
            Hlp.Box(g, "OpenStairWestApron", new Vector3(width / 2f + .06f, (mid + shaftH) / 2f, (turn - 1.2f + depth) / 2f), new Vector3(.12f, shaftH - mid, depth - (turn - 1.2f)), Hlp.white);
            Hlp.Box(g, "MidLandingRearWall", new Vector3(upperX, (mid + .08f) / 2f, turn), new Vector3(laneWidth + .14f, mid + .08f, .14f), Hlp.white, true);
            Hlp.Box(g, "MidLandingSideSeal", new Vector3(width / 2f + .06f, (mid + .08f) / 2f, (turn + depth) / 2f), new Vector3(.12f, mid + .08f, landingDepth), Hlp.white, true);
            Hlp.Box(g, "OpenStairCenterSpineLanding", new Vector3(0, mid / 2f, (turn + depth) / 2f), new Vector3(.14f, mid, landingDepth), Hlp.white, true);
            Hlp.Box(g, "OpenStairMouthBulkhead", new Vector3(lowerX, (lowerCeilingH + shaftH) / 2f, 1.55f), new Vector3(laneWidth + .18f, shaftH - lowerCeilingH, .14f), Hlp.white);
            Hlp.Box(g, "CeilingApronSouth", new Vector3(-width / 2f, (lowerCeilingH + shaftH) / 2f, depth / 2f), new Vector3(.12f, shaftH - lowerCeilingH, depth), Hlp.white);
            Hlp.Box(g, "CeilingApronWest",  new Vector3(0, (lowerCeilingH + shaftH) / 2f, depth + .06f), new Vector3(width, shaftH - lowerCeilingH, .12f), Hlp.white);
            foreach (var (bn, bPos, bSz) in new[]
            {
                ("WheelchairGuard2F", new Vector3(lowerX, .55f, .08f), new Vector3(laneWidth + .1f, 1.10f, .12f)),
                ("WheelchairGuard3F", new Vector3(upperX, Hlp.UpperStoreyRise + .55f, upperStart - .05f), new Vector3(laneWidth + .1f, 1.10f, .12f)),
            })
            {
                var blk = Hlp.Box(g, bn, bPos, bSz, Hlp.white, true);
                blk.GetComponent<Renderer>().enabled = false;
            }

            // Continuous 3-bar cable stair railings on open sides + wall-mounted handrail along the East wall (u=-6.50)
            float outerWestX = width / 2f; // +2.25f == u=-11.00 (matches OpenStairRailU0)
            float wallFaceX = -width / 2f + .065f; // u=-6.565 interior face of WC-W-W/WC-W-M wall
            float handRailX = wallFaceX + .085f;   // 8.5cm clear inside stair
            float backRailZ = depth - .06f;
            Hlp.Add3FCableRailing(g, "ReturnCenterRail",    new Vector3(0f, Hlp.UpperStoreyRise, upperStart), new Vector3(0f, mid, turn), skipStartPost: true, barOffsetStep: 1.35f, addCollider: false);
            Hlp.Add3FCableRailing(g, "ReturnOuterWestRail", new Vector3(outerWestX, Hlp.UpperStoreyRise, upperStart), new Vector3(outerWestX, mid, turn), skipStartPost: true, barOffsetStep: 1.35f, addCollider: false);
            Hlp.Add3FCableRailing(g, "MidLandingWestRail",  new Vector3(outerWestX, mid, turn), new Vector3(outerWestX, mid, backRailZ), skipStartPost: true, addCollider: false);
            Hlp.Add3FCableRailing(g, "MidLandingBackRail",  new Vector3(outerWestX, mid, backRailZ), new Vector3(wallFaceX, mid, backRailZ), skipStartPost: true, addCollider: false);
            Hlp.Add3FCableRailing(g, "LowerCenterRail",     new Vector3(0f, 0f, lowerStart), new Vector3(0f, mid, turn), addCollider: false);
            P.Tube(g, "EastWallFlightHandrail",  new Vector3(handRailX, .88f, lowerStart), new Vector3(handRailX, mid + .88f, turn), .028f, Hlp.black);
            P.Tube(g, "EastWallLandingHandrail", new Vector3(handRailX, mid + .88f, turn), new Vector3(handRailX, mid + .88f, backRailZ - .08f), .028f, Hlp.black);
            P.Tube(g, "EastWallBottomReturn",    new Vector3(wallFaceX, .88f, lowerStart), new Vector3(handRailX, .88f, lowerStart), .028f, Hlp.black);
            P.Tube(g, "EastWallTopReturn",       new Vector3(wallFaceX, mid + .88f, backRailZ - .08f), new Vector3(handRailX, mid + .88f, backRailZ - .08f), .028f, Hlp.black);
            foreach (float bz in new[] { 1.60f, 2.85f, 4.35f })
            {
                float by = bz <= turn ? Mathf.Lerp(.88f, mid + .88f, (bz - lowerStart) / (turn - lowerStart)) : mid + .88f;
                P.Tube(g, "EastWallBracket_" + bz, new Vector3(wallFaceX, by, bz), new Vector3(handRailX, by, bz), .020f, Hlp.black);
            }

            var path = new[]
            {
                new Vector3(lowerX, 0, -.65f),
                new Vector3(lowerX, 0, lowerStart),
                new Vector3(lowerX, mid, turn),
                new Vector3(lowerX, mid, turn + .45f),
                new Vector3(upperX, mid, turn + .45f),
                new Vector3(upperX, mid, turn),
                new Vector3(upperX, Hlp.UpperStoreyRise, upperStart),
                new Vector3(upperX, Hlp.UpperStoreyRise, .60f),
                new Vector3(width / 2f + .75f, Hlp.UpperStoreyRise, .60f),
            };
            g.gameObject.AddComponent<StairWalkRoute>().Configure(path, null);
        }

        static void ConfigureAllFloorNavigation(Vector3 firstOrigin)
        {
            var movement = UnityEngine.Object.FindFirstObjectByType<WheelchairMovement>();
            var sim = UnityEngine.Object.FindFirstObjectByType<SimulationController>();
            var follow = UnityEngine.Object.FindFirstObjectByType<CameraFollow>();
            var navigation = sim.GetComponent<ConvergenceFloorNavigation>();
            if (!navigation) navigation = sim.gameObject.AddComponent<ConvergenceFloorNavigation>();

            var hud = UnityEngine.Object.FindFirstObjectByType<WheelchairStatusUI>();
            var canvas = hud.GetComponent<Canvas>();
            var old = canvas.transform.Find("FloorShortcuts");
            if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);

            var panel = new GameObject("FloorShortcuts", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            panel.SetParent(canvas.transform, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one;
            panel.anchoredPosition = new Vector2(-18, -18);
            panel.sizeDelta = new Vector2(260, 162);
            panel.GetComponent<Image>().color = new Color(.035f, .065f, .11f, .94f);

            var label = new GameObject("FloorLabel", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(panel, false);
            label.font = Hlp.font;
            label.fontSize = 16;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            var lr = (RectTransform)label.transform;
            lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(.5f, 1);
            lr.anchoredPosition = new Vector2(0, -6);
            lr.sizeDelta = new Vector2(245, 49);

            var source = hud.transform.Find("StatusPanel/StartButton");
            var specs = new (string name, string text, Vector2 pos, UnityEngine.Events.UnityAction action)[]
            {
                ("BasementButton", "B1 · PgDn", new Vector2(10, -64), navigation.GoToBasement),
                ("FirstFloorButton", "1F", new Vector2(134, -64), navigation.GoToFirstFloor),
                ("SecondFloorButton", "2F", new Vector2(10, -110), navigation.GoToSecondFloor),
                ("ThirdFloorButton", "3F · PgUp", new Vector2(134, -110), navigation.GoToThirdFloor),
            };
            foreach (var (name, text, pos, action) in specs)
            {
                var t = (RectTransform)UnityEngine.Object.Instantiate(source.gameObject, panel).transform;
                t.name = name;
                t.anchorMin = t.anchorMax = t.pivot = new Vector2(0, 1);
                t.anchoredPosition = pos;
                t.sizeDelta = new Vector2(116, 38);
                var button = t.GetComponent<Button>();
                button.onClick = new Button.ButtonClickedEvent();
                UnityEventTools.AddPersistentListener(button.onClick, action);
                var tx = t.GetComponentInChildren<Text>();
                tx.font = Hlp.font;
                tx.fontSize = 15;
                tx.text = text;
            }

            Vector3 b1Spawn = ConvergenceHallB1Setup.Plan(745, 830, .5f);
            Vector3 f1Spawn = firstOrigin + Hlp.At(17, 27, .5f);
            Vector3 f2Spawn = firstOrigin + Vector3.up * Hlp.StoreyRise + Hlp.At(1.5f, 27.5f, .5f);
            Vector3 f3Spawn = firstOrigin + Vector3.up * (Hlp.StoreyRise + Hlp.UpperStoreyRise) + Hlp.At(-15.25f, 26.0f, .5f);
            navigation.ConfigureAllFloors(sim, movement, follow, label, b1Spawn, f1Spawn, f2Spawn, f3Spawn, 0, 90, 90, 90);
        }

        static Text UiText(Transform p, string name, string value, Font font, Vector2 size, Vector2 offset)
        {
            var t = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(p, false);
            t.font = font;
            t.text = value;
            t.fontSize = 15;
            t.color = Color.white;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            var r = (RectTransform)t.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, 1);
            r.anchoredPosition = offset;
            r.sizeDelta = size;
            return t;
        }

        static Button UiButton(Transform panel, Transform template, string name, string label, Vector2 pos, UnityEngine.Events.UnityAction action)
        {
            var r = (RectTransform)UnityEngine.Object.Instantiate(template.gameObject, panel).transform;
            r.name = name;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(149, 34);
            var b = r.GetComponent<Button>();
            b.onClick = new Button.ButtonClickedEvent();
            UnityEventTools.AddPersistentListener(b.onClick, action);
            var t = r.GetComponentInChildren<Text>();
            t.font = Hlp.font;
            t.fontSize = 14;
            t.text = label;
            return b;
        }

        static void BuildFourFloorElevators(GameObject b1, GameObject first, GameObject second, GameObject third)
        {
            var sim = UnityEngine.Object.FindFirstObjectByType<SimulationController>();
            var actor = UnityEngine.Object.FindFirstObjectByType<WheelchairMovement>();
            var follow = UnityEngine.Object.FindFirstObjectByType<CameraFollow>();
            var hud = UnityEngine.Object.FindFirstObjectByType<WheelchairStatusUI>();

            var old = sim.transform.Find("PassengerElevators");
            if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            old = hud.transform.Find("ElevatorControls");
            if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            foreach (string n in new[] { "EastTransitFade", "WestTransitFade" })
            {
                old = hud.transform.Find(n);
                if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            var root = P.Group(sim.transform, "PassengerElevators");
            var ui = new GameObject("ElevatorControls", typeof(RectTransform)).GetComponent<RectTransform>();
            ui.SetParent(hud.transform, false);
            ui.anchorMin = Vector2.zero;
            ui.anchorMax = Vector2.one;
            ui.offsetMin = ui.offsetMax = Vector2.zero;
            var template = hud.transform.Find("StatusPanel/StartButton");

            foreach (bool east in new[] { true, false })
            {
                string name = east ? "동쪽 엘리베이터" : "서쪽 엘리베이터";
                var g = P.Group(root, east ? "EastLift" : "WestLift");
                var lift = g.gameObject.AddComponent<PassengerElevator>();

                var lower = ConvergenceHallElevatorCabins.Door(b1, east);
                string hallPath = east ? "RoomsAndCores/NorthElevatorHall" : "RoomsAndCores/SouthElevatorHall/LeftWallElevator";
                var s1 = first.transform.Find(hallPath);
                var s2 = second.transform.Find(hallPath);
                var s3 = third.transform.Find(hallPath);

                var stops = new[]
                {
                    new PassengerElevator.Stop { cabin = lower.Find("MeasuredCabin"), door = lower.GetComponent<InteractiveDoor>() },
                    new PassengerElevator.Stop { cabin = s1.Find("MeasuredCabin"), door = s1.GetComponent<InteractiveDoor>(), indicator = s1.Find("PhotoElevatorDetails/PhotoFloorIndicator/FloorNumber").GetComponent<Text>() },
                    new PassengerElevator.Stop { cabin = s2.Find("MeasuredCabin"), door = s2.GetComponent<InteractiveDoor>(), indicator = s2.Find("PhotoElevatorDetails/PhotoFloorIndicator/FloorNumber").GetComponent<Text>() },
                    new PassengerElevator.Stop { cabin = s3.Find("MeasuredCabin"), door = s3.GetComponent<InteractiveDoor>(), indicator = s3.Find("PhotoElevatorDetails/PhotoFloorIndicator/FloorNumber").GetComponent<Text>() },
                };

                var panel = new GameObject(east ? "EastControls" : "WestControls", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                panel.SetParent(ui, false);
                panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, 1);
                panel.anchoredPosition = new Vector2(0, -18);
                panel.sizeDelta = new Vector2(330, 200);
                panel.GetComponent<Image>().color = new Color(.035f, .065f, .11f, .97f);

                var label = UiText(panel, "Status", name, Hlp.font, new Vector2(314, 62), new Vector2(0, -5));
                var b = UiButton(panel, template, "B1", "B1 · 지하 1층", new Vector2(12, -70), lift.GoToBasement);
                var f1 = UiButton(panel, template, "1F", "1F · 1층", new Vector2(169, -70), lift.GoToFirstFloor);
                var f2 = UiButton(panel, template, "2F", "2F · 2층", new Vector2(12, -112), lift.GoToSecondFloor);
                var f3 = UiButton(panel, template, "3F", "3F · 3층", new Vector2(169, -112), lift.GoToThirdFloor);
                var o = UiButton(panel, template, "Open", "문 열기 / 호출", new Vector2(12, -154), lift.OpenDoors);
                var c = UiButton(panel, template, "Close", "문 닫기", new Vector2(169, -154), lift.CloseDoors);

                var fade = new GameObject(east ? "EastTransitFade" : "WestTransitFade", typeof(RectTransform), typeof(Canvas), typeof(Image));
                var rect = (RectTransform)fade.transform;
                rect.SetParent(hud.transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var fc = fade.GetComponent<Canvas>();
                fc.overrideSorting = true;
                fc.sortingOrder = 200;
                var image = fade.GetComponent<Image>();
                image.color = Color.clear;
                image.raycastTarget = false;
                var ft = UiText(rect, "TravelMessage", "엘리베이터 이동 중", Hlp.font, new Vector2(400, 60), Vector2.zero);
                var fr = (RectTransform)ft.transform;
                fr.anchorMin = fr.anchorMax = fr.pivot = new Vector2(.5f, .5f);
                fade.SetActive(false);
                panel.gameObject.SetActive(false);

                lift.Configure(name, stops, sim, actor, follow, panel.gameObject, label, b, f1, o, c, image, f2, f3);

                var metal = s1.Find("CallPanel").GetComponent<Renderer>().sharedMaterial;
                var dark = s1.Find("FloorDisplayBacking").GetComponent<Renderer>().sharedMaterial;
                foreach (var stop in stops)
                {
                    var existing = stop.cabin.Find("PassengerControlPanel");
                    if (existing) UnityEngine.Object.DestroyImmediate(existing.gameObject);
                    var p = P.Group(stop.cabin, "PassengerControlPanel");
                    p.localPosition = new Vector3(.75f, 1.13f, .65f);
                    p.localRotation = Quaternion.Euler(0, 90, 0);
                    P.Box(p, "Plate", Vector3.zero, new Vector3(.2f, .56f, .02f), metal);
                    for (int i = 0; i < 4; i++)
                        P.Box(p, "Button" + i, new Vector3(0, i * .11f - .165f, -.016f), new Vector3(.065f, .065f, .014f), dark);
                }
            }
        }
    }
}
