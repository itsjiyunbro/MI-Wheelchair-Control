using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Hlp = EEGWheelchairSimulator.Editor.ConvergenceHallUpperFloorHelpers;

namespace EEGWheelchairSimulator.Editor
{
    [InitializeOnLoad]
    public static class ConvergenceHallUpperFloorsValidation
    {
        static IEnumerator checks;
        static int frame = -1;
        static string error;
        static double deadline;

        static ConvergenceHallUpperFloorsValidation()
        {
            if (SessionState.GetBool("UpperFloors.Checking", false))
                EditorApplication.update += Tick;
            if (Application.isBatchMode && Environment.GetCommandLineArgs().Any(a => a.Contains("ConvergenceHallUpperFloors")))
                EditorApplication.update += SkipSearch;
        }

        static void SkipSearch()
        {
            var pending = EditorApplication.delayCall;
            if (pending == null) return;
            foreach (var c in pending.GetInvocationList())
                if (c.Method.DeclaringType?.FullName == "UnityEditor.Search.SearchInit" && c.Method.Name == "IndexationOnStartup")
                    EditorApplication.delayCall -= (EditorApplication.CallbackFunction)c;
        }

        public static void CaptureAndCheck()
        {
            Hlp.LoadMaterials();
            BeginChecks();
        }

        public static void BeginChecks()
        {
            EditorSceneManager.OpenScene(ConvergenceHallB1Setup.ScenePath);
            SessionState.SetBool("UpperFloors.Checking", true);
            SessionState.SetBool("UpperFloors.Entered", false);
            checks = null;
            error = null;
            deadline = EditorApplication.timeSinceStartup + 240;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            try
            {
                if (!EditorApplication.isPlaying)
                {
                    if (SessionState.GetBool("UpperFloors.Entered", false)) Finish(null);
                    return;
                }
                SessionState.SetBool("UpperFloors.Entered", true);
                if (checks == null)
                {
                    deadline = EditorApplication.timeSinceStartup + 240;
                    Application.logMessageReceived += OnLog;
                    checks = Run();
                }
                if (EditorApplication.timeSinceStartup > deadline)
                    throw new TimeoutException("Upper floors validation timed out");
                if (Time.frameCount == frame) return;
                frame = Time.frameCount;
                if (!checks.MoveNext())
                {
                    if (error != null) throw new Exception(error);
                    Finish(null);
                }
            }
            catch (Exception ex) { Finish(ex); }
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error) error = message;
        }

        static void Finish(Exception ex)
        {
            SessionState.SetBool("UpperFloors.Checking", false);
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            if (ex != null) Debug.LogException(ex);
            else Debug.Log("UPPER_FLOORS_PLAY_OK");
            EditorApplication.ExitPlaymode();
            if (Application.isBatchMode) EditorApplication.Exit(ex == null ? 0 : 1);
        }

        static void Require(bool cond, string msg) { if (!cond) throw new Exception("UPPER_FLOORS: " + msg); }

        static IEnumerator Run()
        {
            for (int i = 0; i < 8; i++) yield return null;
            var b1 = GameObject.Find("ConvergenceHallB1");
            var f1 = GameObject.Find("ConvergenceHall1F");
            var f2 = GameObject.Find("ConvergenceHall2F");
            var f3 = GameObject.Find("ConvergenceHall3F");
            Require(b1 && f1 && f2 && f3, "Missing one of B1/1F/2F/3F root objects");

            ValidateFloorGeometry(f2, new[] { "202", "203", "203-1", "204", "205", "206", "207", "208", "209", "210", "212", "213", "214", "215", "216", "217", "218", "219" }, "2F");
            ValidateFloorGeometry(f3, new[] { "301", "302", "303", "304", "305", "306", "307", "308", "309", "310", "311", "312", "313", "314", "315", "316", "318-1", "318-2", "319", "320", "321", "322", "323" }, "3F");
            Require(f2.transform.Find("Details/Containers201/201_Gray"), "Missing 201 container");

            var sim = UnityEngine.Object.FindFirstObjectByType<SimulationController>();
            var chair = UnityEngine.Object.FindFirstObjectByType<WheelchairMovement>();
            var guard = chair.GetComponent<WheelchairCollisionGuard>();
            var nav = UnityEngine.Object.FindFirstObjectByType<ConvergenceFloorNavigation>();

            Require(chair.transform.position.y < 1f && !sim.IsRunning, "Default start must be on B1");

            // Check 2F & 3F navigation shortcuts & drive clearance
            nav.GoToSecondFloor();
            Require(Mathf.Abs(chair.transform.position.y - 9.5f) < .2f && !sim.IsRunning, "2F shortcut failed");
            sim.SetControlSource(WheelchairControlSource.Keyboard);
            sim.StartSimulation();
            Vector3 begin2 = chair.transform.position;
            for (int i = 0; i < 30; i++) chair.ApplyDirectionalInput(1, 0, 1f / 30f, WheelchairControlSource.Keyboard);
            Require(Vector3.Distance(begin2, chair.transform.position) > .4f, "2F wheelchair movement blocked");
            sim.StopSimulation();

            nav.GoToThirdFloor();
            Require(Mathf.Abs(chair.transform.position.y - (5.0f + Hlp.StoreyRise + Hlp.UpperStoreyRise)) < .2f && !sim.IsRunning, "3F shortcut failed");
            sim.StartSimulation();
            Vector3 begin3 = chair.transform.position;
            for (int i = 0; i < 30; i++) chair.ApplyDirectionalInput(1, 0, 1f / 30f, WheelchairControlSource.Keyboard);
            Require(Vector3.Distance(begin3, chair.transform.position) > .4f, "3F wheelchair movement blocked");
            sim.StopSimulation();

            sim.ResetSimulation();
            Require(chair.transform.position.y < 1f && !sim.IsRunning, "RESET did not return to B1");

            // Sample corridor routes on 2F & 3F with wheelchair footprint
            var routes2 = new[]
            {
                new[] { new Vector2(0.5f, 15.0f), new Vector2(0.5f, 58.2f) },    // 210..209..201..West corridor
                new[] { new Vector2(2.0f, 27.2f), new Vector2(16.0f, 27.2f) },   // North-South lobby past EastLift & EastStair
                new[] { new Vector2(2.0f, 17.45f), new Vector2(7.0f, 17.45f) },  // 211 aisle facing 212 & locked RCCollegeEntrance
                new[] { new Vector2(6.95f, 36.2f), new Vector2(6.95f, 50.8f) },  // Walkable enclosed 201 interior container street
                new[] { new Vector2(6.95f, 50.6f), new Vector2(12.2f, 50.6f) },  // 201 West lounge turn beside 202
                new[] { new Vector2(-12.35f, 42.3f), new Vector2(0.5f, 42.3f) },  // Courtyard corridor (209/204 <-> pulled-closer CourtyardGlassExit)
                new[] { new Vector2(-12.35f, 42.3f), new Vector2(-12.35f, 54.0f) },// Lounge204 -> 206 passage (clear of window seating)
                new[] { new Vector2(-13.8f, 52.0f), new Vector2(-13.8f, 58.0f) },// North passage -> 206..208 West corridor
                new[] { new Vector2(-23.5f, 58.0f), new Vector2(-11.8f, 58.0f) },// Closed 208..206 / 전기실..205 West corridor
                new[] { new Vector2(-13.8f, 58.0f), new Vector2(-11.8f, 58.0f) },// 205 U0 corner approach
                new[] { new Vector2(0.5f, 56.0f), new Vector2(17.5f, 56.0f) },    // 201 West -> narrowed 202 <-> 203 3-bay window corridor
            };
            CheckRoutes(f2.transform, routes2, guard, "2F");

            var routes3 = new[]
            {
                new[] { new Vector2(-14.25f, 22.0f), new Vector2(-14.25f, 55.8f) }, // Main 318/301-305 slatted corridor (-16.5..-12.0)
                new[] { new Vector2(-14.25f, 22.25f), new Vector2(-19.2f, 22.25f) },// Pulled-closer East Exit vestibule
                new[] { new Vector2(-15.6f,  4.5f), new Vector2(-15.6f, 21.5f) },   // 319-322 East corridor (-16.7..-14.5)
                new[] { new Vector2(-14.25f, 22.5f), new Vector2( -9.5f, 22.5f) },  // East Brick Lobby -> bins & pulled-back 90-deg vending turn
                new[] { new Vector2( -9.5f, 22.5f), new Vector2( -9.5f, 28.45f) },   // Past pulled-back vending wall up to widened East corridor
                new[] { new Vector2( -9.5f, 28.45f), new Vector2( 16.0f, 28.45f) },   // Corridor past EastServiceStair (1:1), 323, EastLift & SEExit
                new[] { new Vector2(  5.6f, 25.4f), new Vector2(  5.6f, 28.45f) },   // Room 323 double entrance north of flat wall
                new[] { new Vector2(-15.2f, 55.5f), new Vector2( 13.0f, 55.5f) },   // 2.4m West corridor NWExit..SouthWestCorridorExit
                new[] { new Vector2(-16.0f, 58.2f), new Vector2( -8.2f, 58.2f) },   // Symmetric 315 gallery pocket (314 U0 <-> 316 U1)
                new[] { new Vector2(-13.0f, 49.6f), new Vector2(-10.1f, 49.6f) },   // Walkable Open2F3FStair 3F West UpperLanding
                new[] { new Vector2(  5.15f, 55.8f), new Vector2(  5.15f, 62.4f) },  // WestLift approach past 313 steel door
            };
            CheckRoutes(f3.transform, routes3, guard, "3F");

            // Verify exterior exits & locked 212/215 doors cannot be opened and block the wheelchair, and stairs/walls block penetration
            ValidateContainmentAndWallSeals(f2, f3, guard);

            // Verify all doors on 2F & 3F open/close at 30/120fps and stay isolated per floor
            foreach (var floor in new[] { f2, f3 })
            {
                foreach (var door in floor.GetComponentsInChildren<InteractiveDoor>())
                {
                    foreach (var m in door.Motions)
                        Require(m.target && m.target.IsChildOf(floor.transform), "Door has external moving part: " + door.Label);
                    foreach (int fps in new[] { 30, 120 })
                    {
                        door.SetProgressInstant(0);
                        door.SetOpen(true);
                        for (int i = 0; i < fps; i++) door.Step(1f / fps);
                        Require(door.Progress > .99f, "Door failed to open: " + door.Label);
                        door.SetOpen(false);
                        for (int i = 0; i < fps; i++) door.Step(1f / fps);
                        Require(door.Progress < .01f, "Door failed to close: " + door.Label);
                    }
                    door.ResetDoor();
                }
            }

            // 4-floor elevator validation on BOTH EastLift & WestLift
            ValidateFourFloorElevators(sim, chair, guard, nav);

            // StairWalkRoute validation on ALL upper stairs (1F<->2F, 2F<->3F, Open2F3FStair)
            ValidateUpperStairs(f2, f3);

            // Capture verification screenshots
            var args = Environment.GetCommandLineArgs();
            int output = Array.IndexOf(args, "-upperFloorCaptures");
            string dir = output >= 0 && output + 1 < args.Length ? args[output + 1] : Path.Combine(Directory.GetCurrentDirectory(), "UpperFloorCaptures");
            Directory.CreateDirectory(dir);
            var cap = CaptureScreenshots(f2, f3, dir);
            while (cap.MoveNext()) yield return cap.Current;

            sim.ResetSimulation();
            Debug.Log("UPPER_FLOORS_VALIDATION_OK: 2F & 3F geometry, corridor clearance, 4-floor elevators (B1<->1F<->2F<->3F), upper stairs, and captures passed.");
        }

        static void ValidateFloorGeometry(GameObject floor, string[] expectedRooms, string tag)
        {
            var a = floor.transform.Find("RoomsAndCores");
            foreach (string code in expectedRooms)
                Require(a.Find("Room" + code), $"{tag} missing Room{code}");
            foreach (var r in floor.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials)
                    Require(m && !m.IsKeywordEnabled("_EMISSION"), $"{tag} missing/emissive material on {r.name}");
            Require(floor.GetComponentsInChildren<Light>().Length == 0, $"{tag} unexpected decorative lights");
            Debug.Log($"{tag}_GEOMETRY_OK: {expectedRooms.Length} rooms verified.");
        }

        static void ValidateContainmentAndWallSeals(GameObject f2, GameObject f3, WheelchairCollisionGuard guard)
        {
            foreach (var door in f2.GetComponentsInChildren<InteractiveDoor>().Concat(f3.GetComponentsInChildren<InteractiveDoor>()))
            {
                string label = door.Label ?? "";
                foreach (string forbidden in new[] { "EXIT", "비상구", "출입구", "210", "212", "213", "214", "215", "216", "217", "218", "219", "205", "206", "207", "208", "소화용수", "물탱크", "기계실", "MDF", "방재실", "전기실", "301", "313" })
                    Require(!label.Contains(forbidden), "Non-student or exterior door must not be openable: " + label);
            }

            // Locked exits & stairs must physically block the wheelchair footprint
            var blockers2F = new[]
            {
                new Vector2(-13.5f, 42.3f), // Pulled-closer CourtyardGlassExit
                new Vector2(-15.5f, 47.3f), // LoungeWestWindowWall
                new Vector2(-24.5f, 58.0f), // Closed Room208 U1 dead-end (NO NW exit)
                new Vector2(-23.5f, 59.0f), // Pushed-west WestServiceCorridorWall locked 전기실 door beside 208
                new Vector2( -8.75f, 51.5f),// OpenStairCenterDivider wall hugging stairs
                new Vector2( -9.9f, 53.0f), // MidLandingRearWall
                new Vector2(  0.5f, 13.5f), // East210Exit
                new Vector2( 21.5f, 26.25f),// SouthEast216Exit
                new Vector2( 21.5f, 31.9f), // SouthBluebellCap
                new Vector2( 18.5f, 56.00f),// SouthWest203Window (3-bay frosted glazing)
                new Vector2( -1.0f, 25.825f), // EastServiceStair mouth guard (widened 1:1)
                new Vector2(  3.6f, 31.8f), // UpperBluebell stair mouth guard
                new Vector2(  9.2f, 29.0f), // UpperBluebellEastHalfWall
                new Vector2(  1.92f, 59.40f),// 2F WestStairCloseV0
                new Vector2( 15.0f, 34.8f), // Void2F V0 frosted wall
                new Vector2(  8.5f, 41.0f), // Void2F U0 frosted wall
                new Vector2( -7.75f, 49.08f),// Open2F3FStair 2F lower mouth guard
                new Vector2(  7.50f, 53.00f),// 201_BlueW sealed West booth end (no walkthrough to WestLift)
                new Vector2(  4.5f, 16.5f),  // 212 solid wall
                new Vector2(  8.0f, 17.45f), // RCCollegeEntrance locked frosted double glass door
                new Vector2( 19.25f, 25.5f), // 216 locked server room door
            };
            foreach (var p in blockers2F)
                Require(!guard.CanOccupy(Hlp.World(f2.transform, p.x, p.y, .5f), Quaternion.identity),
                    $"2F barrier leaked wheelchair at (u={p.x}, v={p.y})");

            var blockers3F = new[]
            {
                new Vector2(-17.16f, 53.38f),// NorthWestTerraceExit double exit doors recessed at u=-17.16
                new Vector2(-17.16f, 46.63f),// VoidTerrace wide glazing behind recycling bins
                new Vector2(-16.83f, 57.00f),// NWTerraceStartPillar flush 1자 at u=-16.50..-17.16
                new Vector2(-16.83f, 49.00f),// VoidTerracePillar flush 1자 at u=-16.50..-17.16
                new Vector2(-16.80f, 47.45f),// VoidTerraceRecycling recessed flush with pillars
                new Vector2(-20.2f, 22.25f),// EastMainCorridorExit pulled closer
                new Vector2(-15.6f,  3.5f), // EastWingEndWall
                new Vector2(  5.25f, 29.8f),// Widened EastTerraceCourtyardWall
                new Vector2( 17.0f, 27.65f),// EastLiftSouthExit flush to EastStair
                new Vector2(  1.92f, 59.40f),// 3F WestStairCloseV0
                new Vector2(  3.84f, 58.20f),// 313 TPS-style steel storage door
                new Vector2(  1.80f, 57.00f),// 313 solid corridor wall (no V0 door)
                new Vector2( -3.83f, 57.00f),// 314 flush corridor front wall
                new Vector2(  9.78f, 57.00f),// WC-W-M flush 1자 at v=57.00 with Room 313
                new Vector2(  7.10f, 57.00f),// WestLiftCornerWall pulled flush 1자 at v=57.00 with WC-W-M & 313
                new Vector2( 14.0f, 55.80f),// SouthWestCorridorExit
                new Vector2( -9.92f, 50.15f),// Open2F3FStair 3F upper mouth guard
                new Vector2(-11.0f, 52.10f),// OpenStairRailU0
                new Vector2( -8.75f, 54.0f),// OpenStairRailV1
                new Vector2( -8.75f, 49.60f),// OpenStairRailInner along UpperLanding edge
                new Vector2( -7.60f, 49.00f),// Room305 V1 flush behind Open2F3FStair
                new Vector2( -7.20f, 22.80f),// Pulled-back 323-N 90-deg frosted vending U0 wall
                new Vector2(  5.00f, 24.46f),// Room 323 V1 flush 1자 wall with 323-N
                new Vector2( -3.5f, 27.15f), // EastServiceRailV1 on 3F (widened 1:1)
                new Vector2( -6.0f, 25.825f), // EastService3FMouthGuard on 3F
            };
            foreach (var p in blockers3F)
                Require(!guard.CanOccupy(Hlp.World(f3.transform, p.x, p.y, .5f), Quaternion.identity),
                    $"3F barrier leaked wheelchair at (u={p.x}, v={p.y})");

            // Check SouthElevatorHall corner recess seal (no gap inside WestLift lobby on 2F & 3F)
            foreach (var floor in new[] { f2, f3 })
            {
                var hall = floor.transform.Find("RoomsAndCores/SouthElevatorHall");
                var cornerWall = hall.Find("WestLiftCornerWall");
                Require(cornerWall && cornerWall.GetComponent<BoxCollider>(), floor.name + " missing WestLiftCornerWall collider");
            }
            Debug.Log("CONTAINMENT_SEALS_OK: all exterior exits locked, stairs guarded, WestLift corners sealed, and 212/215 wing inaccessible.");
        }

        static void CheckRoutes(Transform floor, Vector2[][] routes, WheelchairCollisionGuard guard, string tag)
        {
            int samples = 0;
            foreach (var route in routes)
            {
                var a = Hlp.World(floor, route[0].x, route[0].y, .5f);
                var b = Hlp.World(floor, route[1].x, route[1].y, .5f);
                var rot = Quaternion.LookRotation(b - a);
                for (float t = 0; t <= 1f; t += .04f)
                {
                    var p = Vector3.Lerp(a, b, t);
                    if (!guard.CanOccupy(p, rot))
                    {
                        var hits = Physics.OverlapBox(p + Vector3.up * .2f, new Vector3(.65f, .58f, .65f), rot, ~0, QueryTriggerInteraction.Ignore)
                            .Select(c => c.name + "@" + c.transform.parent?.name).Distinct();
                        throw new Exception($"UPPER_FLOORS: {tag} corridor collision at {floor.InverseTransformPoint(p)} hitting [{string.Join(", ", hits)}]");
                    }
                    samples++;
                }
            }
            Debug.Log($"{tag}_ROUTES_OK: {samples} wheelchair corridor samples passed.");
        }

        static void ValidateFourFloorElevators(SimulationController sim, WheelchairMovement chair, WheelchairCollisionGuard guard, ConvergenceFloorNavigation nav)
        {
            var lifts = UnityEngine.Object.FindObjectsByType<PassengerElevator>(FindObjectsSortMode.None);
            Require(lifts.Length == 2, "Expected 2 lifts (EastLift & WestLift)");
            var pairs = new[] { (0, 2), (2, 3), (3, 1), (1, 3), (3, 0) };
            foreach (var lift in lifts)
            {
                Require(lift.Stops.Length == 4, lift.name + " must have 4 stops (B1, 1F, 2F, 3F)");
                foreach (var (fromFloor, toFloor) in pairs)
                {
                    sim.ResetSimulation();
                    var s = lift.Stops[fromFloor];
                    s.door.SetProgressInstant(1);
                    chair.transform.SetPositionAndRotation(lift.BoardingPosition(fromFloor), s.cabin.rotation);
                    Physics.SyncTransforms();
                    Require(lift.FullyInside(fromFloor), $"{lift.name} not inside stop {fromFloor}");
                    Require(guard.CanOccupy(chair.transform.position, chair.transform.rotation), $"{lift.name} cabin blocked at stop {fromFloor}");
                    Require(lift.RequestFloor(toFloor), $"{lift.name} rejected trip {fromFloor}->{toFloor}");
                    for (int k = 0; k < 60 * 6; k++) lift.Step(1f / 60f);
                    Require(!lift.Busy && !sim.MovementLocked && !sim.IsRunning, $"{lift.name} stuck after {fromFloor}->{toFloor}");
                    Require(lift.FullyInside(toFloor), $"{lift.name} wrong arrival cabin for {fromFloor}->{toFloor}");
                    Require(lift.Stops[toFloor].door.Progress > .99f, $"{lift.name} arrival door closed at {toFloor}");
                    Require(Vector3.Dot(chair.transform.forward, -lift.Stops[toFloor].cabin.forward) > .999f, $"{lift.name} arrival not exit-facing at {toFloor}");

                    // W-only disembarkation check
                    sim.SetControlSource(WheelchairControlSource.Keyboard);
                    sim.StartSimulation();
                    for (int k = 0; k < 60; k++) chair.ApplyDirectionalInput(1, 0, 1f / 60f, WheelchairControlSource.Keyboard);
                    sim.StopSimulation();
                    Require(!lift.FullyInside(toFloor), $"{lift.name} blocked W-only exit at {toFloor}");
                }
            }
            sim.ResetSimulation();
            Debug.Log("FOUR_FLOOR_ELEVATOR_OK: EastLift & WestLift verified across B1, 1F, 2F, and 3F.");
        }

        static void ValidateUpperStairs(GameObject f2, GameObject f3)
        {
            var free = Camera.main.GetComponent<DemoFreeCamera>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var toggle = typeof(DemoFreeCamera).GetMethod("ToggleStairWalk", flags);
            var walk = typeof(DemoFreeCamera).GetMethod("WalkStairs", flags);
            var active = typeof(DemoFreeCamera).GetField("stairRoute", flags);

            var routes = f2.GetComponentsInChildren<StairWalkRoute>().Concat(f3.GetComponentsInChildren<StairWalkRoute>()).ToArray();
            Require(routes.Length == 5, "Expected 5 upper stair routes (4 core runs + Open2F3FStair), got " + routes.Length);

            var eye = Vector3.up * StairWalkRoute.EyeHeight;
            foreach (var route in routes)
            {
                float expectedRise = route.name.StartsWith("1F2F_") ? Hlp.StoreyRise : Hlp.UpperStoreyRise;
                Require(Mathf.Abs(route.PositionAt(route.Length).y - route.PositionAt(0).y - expectedRise) < .01f, route.name + " rise mismatch");
                for (float d = .8f; d < route.Length - .8f; d += .15f)
                {
                    var ground = route.PositionAt(d);
                    Require(Physics.Raycast(ground + Vector3.up * .30f, Vector3.down, .55f, ~LayerMask.GetMask("WheelchairObstacle"), QueryTriggerInteraction.Ignore),
                        route.name + " missing physical support at " + route.transform.InverseTransformPoint(ground));
                }
            }

            free.EnterFreeView();
            try
            {
                foreach (var route in routes)
                {
                    foreach (bool ascending in new[] { true, false })
                    {
                        var from = route.PositionAt(ascending ? 0 : route.Length) + eye;
                        var to = route.PositionAt(ascending ? route.Length : 0) + eye;
                        free.transform.position = from;
                        toggle.Invoke(free, null);
                        Require((StairWalkRoute)active.GetValue(free) == route, "Failed to join stair: " + route.name);
                        route.OpenUpperDoor();
                        int maxFrames = Mathf.CeilToInt(route.Length / 1.65f * 60) + 12;
                        for (int frame = 0; frame < maxFrames && (StairWalkRoute)active.GetValue(free); frame++)
                            walk.Invoke(free, new object[] { ascending ? 1f : -1f, 1f / 60f });
                        Require(Vector3.Distance(free.transform.position, to) < .01f && active.GetValue(free) == null,
                            "Stair walk failed to complete: " + route.name);
                    }
                }
            }
            finally
            {
                foreach (var d in f2.GetComponentsInChildren<InteractiveDoor>().Concat(f3.GetComponentsInChildren<InteractiveDoor>()))
                    d.ResetDoor();
                free.ExitFreeView();
            }
            Debug.Log("UPPER_STAIRS_OK: 5 stair routes (1F<->2F, 2F<->3F core + open) physically supported and traversed both ways.");
        }

        static IEnumerator CaptureScreenshots(GameObject f2, GameObject f3, string dir)
        {
            var cam = Camera.main;
            var follow = cam.GetComponent<CameraFollow>();
            var free = cam.GetComponent<DemoFreeCamera>();
            free.EnterFreeView();
            follow.enabled = false;
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (canvas.renderMode != RenderMode.WorldSpace) canvas.enabled = false;
            ShaderUtil.allowAsyncCompilation = false;
            cam.fieldOfView = 70;

            var shots = new (Transform floor, Vector3 eye, Vector3 look, string file)[]
            {
                (f2.transform, new Vector3(1.5f, 41.0f, 1.45f), new Vector3(5.0f, 37.5f, 1.35f), "2F_201Containers.png"),
                (f2.transform, new Vector3(1.8f, 32.0f, 1.55f), new Vector3(4.8f, 34.7f, 1.25f), "2F_201ScreenWallView.png"),
                (f2.transform, new Vector3(7.0f, 36.2f, 1.55f), new Vector3(7.4f, 51.0f, 1.25f), "2F_201InteriorStreet.png"),
                (f2.transform, new Vector3(8.8f, 50.6f, 1.48f), new Vector3(13.5f, 50.8f, 1.25f), "2F_201AlleyLoungeAnd202.png"),
                (f2.transform, new Vector3(3.2f, 54.0f, 1.55f), new Vector3(0.0f, 56.8f, 1.35f), "2F_203_1InlineWithWC.png"),
                (f2.transform, new Vector3(2.8f, 55.2f, 1.50f), new Vector3(7.0f, 52.8f, 1.00f), "2F_WestLiftAndContainers.png"),
                (f2.transform, new Vector3(6.5f, 56.0f, 1.50f), new Vector3(18.5f, 56.0f, 1.35f), "2F_203FlushWestLiftCheck.png"),
                (f2.transform, new Vector3(-3.2f, 42.2f, 1.55f), new Vector3(-3.2f, 44.5f, 1.35f), "2F_T2_204SideWallsAnd4Glass.png"),
                (f2.transform, new Vector3(-1.5f, 42.3f, 1.55f), new Vector3(-14.7f, 42.3f, 1.35f), "2F_T3_CourtyardCorridorExit.png"),
                (f2.transform, new Vector3(-8.2f, 45.2f, 1.50f), new Vector3(-7.75f, 51.0f, 1.35f), "2F_T4_OpenStairHalfVisible.png"),
                (f2.transform, new Vector3(-9.5f, 46.5f, 1.55f), new Vector3(-15.5f, 46.5f, 1.35f), "2F_T5_LoungeWindowAndProtrudingExit.png"),
                (f2.transform, new Vector3(-14.2f, 58.0f, 1.55f), new Vector3(-11.0f, 56.5f, 1.35f), "2F_T6_205NoCorridorClosedStair.png"),
                (f2.transform, new Vector3(-15.5f, 58.0f, 1.55f), new Vector3(-24.5f, 58.0f, 1.35f), "2F_T7_206To208FourDoorsDeadEnd.png"),
                (f2.transform, new Vector3(-13.8f, 50.8f, 1.55f), new Vector3(-11.0f, 51.5f, 1.25f), "2F_T8_OpenStairSideClosed.png"),
                (f2.transform, new Vector3(1.8f, 31.8f, 1.45f), new Vector3(10.0f, 30.8f, .10f), "2F_BluebellTopToVoid.png"),
                (f3.transform, new Vector3(-14.25f, 25.0f, 1.6f), new Vector3(-14.25f, 46.0f, 1.4f), "3F_MainLobbyAnd318.png"),
                (f3.transform, new Vector3(-20.0f, 34.25f, 1.55f), new Vector3(-25.0f, 34.25f, 1.35f), "3F_T6_318ClearInterior.png"),
                (f3.transform, new Vector3(-14.25f, 22.25f, 1.55f), new Vector3(-20.2f, 22.25f, 1.35f), "3F_EastExitVestibuleCheck.png"),
                (f3.transform, new Vector3(-15.5f, 23.0f, 1.55f), new Vector3(-15.5f, 16.0f, 1.35f), "3F_WCEW_Beside319Check.png"),
                (f2.transform, new Vector3(1.5f, 25.5f, 1.55f), new Vector3(-3.5f, 25.5f, 1.25f), "2F_T1_EastServiceStairBottomCheck.png"),
                (f2.transform, new Vector3(-11.0f, 42.3f, 1.55f), new Vector3(-14.0f, 42.3f, 1.35f), "2F_T2_CourtyardExit2GlassAndBacking.png"),
                (f2.transform, new Vector3(-7.0f, 45.2f, 1.50f), new Vector3(-9.5f, 51.0f, 1.35f), "2F_T3_OpenStairCleanNoBoxOrChairs.png"),
                (f2.transform, new Vector3(-13.8f, 58.0f, 1.55f), new Vector3(-11.0f, 57.6f, 1.35f), "2F_T4T5_205CornerAndElectricalPushed.png"),
                (f3.transform, new Vector3(-14.2f, 22.5f, 1.55f), new Vector3(-7.6f, 22.5f, 1.35f), "3F_T7_EastLobbyFrostedAndPulledBack.png"),
                (f3.transform, new Vector3(-10.5f, 27.6f, 1.55f), new Vector3(1.5f, 25.2f, 1.25f), "3F_T8_EastStair3Frosted1WallAnd323.png"),
                (f3.transform, new Vector3(15.0f, 28.0f, 1.55f), new Vector3(15.0f, 25.0f, 1.30f), "3F_T9_NorthStairwellNoHalfWall.png"),
                (f3.transform, new Vector3(1.5f, 27.6f, 1.55f), new Vector3(10.5f, 23.5f, 1.35f), "3F_T10_323FlushAndEastLiftCheck.png"),
                (f3.transform, new Vector3(-14.0f, 52.5f, 1.55f), new Vector3(-12.5f, 56.5f, 1.35f), "3F_T4_VoidStepInlineCheck.png"),
                (f3.transform, new Vector3(-13.5f, 55.6f, 1.55f), new Vector3(-16.8f, 58.6f, 1.25f), "3F_T3_West315And316Corner.png"),
                (f3.transform, new Vector3(-13.5f, 55.6f, 1.55f), new Vector3(-7.0f, 58.6f, 1.25f), "3F_T3_East314StepDoorCheck.png"),
                (f3.transform, new Vector3(1.5f, 55.6f, 1.55f), new Vector3(1.5f, 57.5f, 1.35f), "3F_313NoCorridorDoorCheck.png"),
                (f3.transform, new Vector3(6.5f, 55.6f, 1.55f), new Vector3(9.8f, 57.5f, 1.25f), "3F_T1T2_WCWFlushAndTilesCheck.png"),
                (f3.transform, new Vector3(8.5f, 55.8f, 1.55f), new Vector3(13.8f, 56.8f, 1.35f), "3F_T1_WCWWFlushAndSWExit.png"),
                (f3.transform, new Vector3(6.2f, 62.4f, 1.50f), new Vector3(3.9f, 60.2f, 1.35f), "3F_WestCoreStairFacingLift.png"),
                (f3.transform, new Vector3(-14.2f, 54.6f, 1.65f), new Vector3(-9.0f, 50.8f, 1.15f), "3F_T5_OpenStairCutEdgeAndLanding.png"),
                (f3.transform, new Vector3(-14.2f, 49.6f, 1.55f), new Vector3(-9.5f, 49.6f, 1.25f), "3F_T5_OpenStairWestLanding.png"),
                (f3.transform, new Vector3(-15.6f, 20.5f, 1.55f), new Vector3(-15.6f, 4.0f, 1.35f), "3F_319To322DualDoors.png"),
                (f3.transform, new Vector3(1.5f, 27.6f, 1.55f), new Vector3(11.5f, 22.8f, 1.35f), "3F_T8_323AndEastLiftTilesCheck.png"),
                (f3.transform, new Vector3(-12.2f, 52.8f, 1.45f), new Vector3(-7.0f, 57.5f, 1.25f), "3F_NewT1_OpenStairRailAndCornerCheck.png"),
                (f3.transform, new Vector3(-13.8f, 52.5f, 1.50f), new Vector3(-13.8f, 45.0f, 1.35f), "3F_NewT2_CorridorLookEastAt49Pillar.png"),
                (f3.transform, new Vector3(-12.4f, 52.8f, 1.50f), new Vector3(-17.16f, 51.8f, 1.30f), "3F_NewT3_TerraceFacadeBayOrder.png"),
                (f3.transform, new Vector3(11.5f, 56.2f, 1.45f), new Vector3(6.8f, 59.8f, 1.25f), "3F_NewT4_WestLiftAndWCFlush1Ja.png"),
                (f3.transform, new Vector3(-11.2f, 49.6f, 1.50f), new Vector3(-7.5f, 52.8f, 0.85f), "3F_NewT5_OpenStairSteppedDividerAndRails.png"),
                (f2.transform, new Vector3(1.2f, 23.0f, 1.50f), new Vector3(-2.0f, 21.8f, 1.25f), "2F_NewT1_WCEWhiteAndNoOverlap.png"),
                (f2.transform, new Vector3(-8.75f, 44.5f, 1.50f), new Vector3(-8.75f, 50.8f, 1.65f), "2F_NewT2T3_OpenStairFrontStepped.png"),
                (f2.transform, new Vector3(-12.8f, 45.8f, 1.50f), new Vector3(-7.8f, 50.8f, 1.35f), "2F_NewT2T3_OpenStairAngleNoProtrusion.png"),
                (f2.transform, new Vector3(-18.5f, 57.5f, 1.55f), new Vector3(-24.0f, 58.6f, 1.35f), "2F_NewT5_ElectricalRoomMovedTo208End.png"),
                (f3.transform, new Vector3(4.0f, 55.6f, 1.50f), new Vector3(11.0f, 57.0f, 1.25f), "3F_NewT6_313AndWCWFlush57.png"),
                (f3.transform, new Vector3(3.45f, 60.2f, 1.50f), new Vector3(1.2f, 62.5f, 1.15f), "3F_NewT7_SouthStairInsideSteps.png"),
                (f3.transform, new Vector3(-13.8f, 53.5f, 1.50f), new Vector3(-16.8f, 47.5f, 1.10f), "3F_NewT8_TerraceBinsFlushWithPillars.png"),
                (f3.transform, new Vector3(-13.8f, 51.0f, 1.50f), new Vector3(-13.8f, 60.0f, 1.30f), "3F_NewT8_315PocketAndPillars1Ja.png"),
                (f3.transform, new Vector3(1.5f, 27.8f, 1.50f), new Vector3(4.5f, 24.5f, 1.30f), "3F_NewT9_323NoProtrudingPillar.png"),
                (f3.transform, new Vector3(1.5f, 27.2f, 1.50f), new Vector3(-7.0f, 27.2f, 1.25f), "3F_NewT10_EastService1To1Ratio.png"),
                (f2.transform, new Vector3(3.45f, 60.2f, 1.50f), new Vector3(1.2f, 62.5f, 1.15f), "2F_NewT2_SouthStairInsideEntrance.png"),
                (f3.transform, new Vector3(8.5f, 54.8f, 1.50f), new Vector3(3.0f, 57.5f, 1.25f), "3F_NewT3_WestLiftCornerFlush1Ja.png"),
                (f3.transform, new Vector3(-9.5f, 20.8f, 1.45f), new Vector3(-7.3f, 23.5f, 1.25f), "3F_NewT11_VendingCloseToGlass.png"),
                (f2.transform, new Vector3(-42.0f, 92.0f, 25.0f), new Vector3(8.0f, 33.0f, -2.0f), "Ext_Iso_NW.png"),
                (f2.transform, new Vector3(58.0f, -26.0f, 25.0f), new Vector3(8.0f, 33.0f, -2.0f), "Ext_Iso_SE.png"),
            };

            foreach (var (floor, eye, look, file) in shots)
            {
                cam.transform.position = Hlp.World(floor, eye.x, eye.y, eye.z);
                cam.transform.LookAt(Hlp.World(floor, look.x, look.y, look.z));
                for (int i = 0; i < 4; i++) yield return null;
                Capture(cam, Path.Combine(dir, file));
            }

            // Top-down orthographic plan overviews centered over [-29..22] x [0..66]
            var site = GameObject.Find("ConvergenceHallSiteExtensions");
            foreach (var (floor, name) in new[] { (f2, "2F_PlanOverview.png"), (f3, "3F_PlanOverview.png") })
            {
                var ceil = floor.transform.Find("Ceilings");
                bool hideUpper = floor == f2;
                ceil.gameObject.SetActive(false);
                if (hideUpper) { f3.SetActive(false); if (site) site.SetActive(false); }
                cam.orthographic = true;
                cam.orthographicSize = 40;
                cam.transform.position = Hlp.World(floor.transform, -3.5f, 33f, 75f);
                cam.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.right);
                for (int i = 0; i < 4; i++) yield return null;
                Capture(cam, Path.Combine(dir, name));
                if (hideUpper) { f3.SetActive(true); if (site) site.SetActive(true); }
                ceil.gameObject.SetActive(true);
                cam.orthographic = false;
            }
            free.ExitFreeView();
        }

        static void Capture(Camera camera, string path)
        {
            var rt = new RenderTexture(1600, 900, 24);
            var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            var previous = camera.targetTexture;
            var active = RenderTexture.active;
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            float scale = pipeline ? pipeline.renderScale : 1;
            try
            {
                if (pipeline) pipeline.renderScale = 1;
                camera.targetTexture = rt;
                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = rt });
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
                Debug.Log("UPPER_FLOOR_CAPTURE: " + path);
            }
            finally
            {
                if (pipeline) pipeline.renderScale = scale;
                camera.targetTexture = previous;
                RenderTexture.active = active;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(image);
            }
        }
    }
}
