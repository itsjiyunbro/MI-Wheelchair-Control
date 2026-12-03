using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EEGWheelchairSimulator.Editor
{
    // Explicit batch-only Play Mode verification; inert during ordinary Editor use.
    [InitializeOnLoad]
    public static class Step07PredictionValidation
    {
        private const string ActiveKey = "EEG.Step07.ValidationActive";
        private const string FinishedKey = "EEG.Step07.ValidationFinished";
        private const string TimeoutOnlyKey = "EEG.Step07.TimeoutOnly";
        private static IEnumerator checks;
        private static int lastFrame = -1;
        private static Keyboard keyboard;
        private static Mouse mouse;
        private static string runtimeError;
        private static System.Diagnostics.Process sender;
        private static System.Net.Sockets.TcpClient wire;

        static Step07PredictionValidation()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
            if (SessionState.GetBool(ActiveKey, false)) EditorApplication.update += Tick;
        }

        public static void Begin()
        {
            if (string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ConvergenceHallB1Setup.ScenePath);
            Begin(timeoutOnly: false);
        }

        public static void BeginCommandTimeout()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Validation requires batch mode.");
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ConvergenceHallB1Setup.ScenePath);
            Begin(timeoutOnly: true);
        }

        private static void Begin(bool timeoutOnly)
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Validation requires batch mode.");
            SessionState.SetBool(TimeoutOnlyKey, timeoutOnly);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(FinishedKey, false);
            SessionState.SetFloat("EEG.Step07.Deadline", (float)EditorApplication.timeSinceStartup + 150f);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(ActiveKey, false))
            {
                Application.logMessageReceived += OnLog;
                checks = SessionState.GetBool(TimeoutOnlyKey, false) ? RunCommandTimeoutChecks() : RunChecks();
                lastFrame = -1;
            }
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(FinishedKey, false))
            {
                SessionState.SetBool(FinishedKey, false);
                EditorApplication.Exit(SessionState.GetInt("EEG.Step07.Result", 1));
            }
        }

        private static void OnLog(string message, string trace, LogType type)
        {
            // The headless Editor's search index can log this before the receiver starts.
            if (SessionState.GetBool(TimeoutOnlyKey, false) && type == LogType.Exception
                && trace.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup"))
                return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeError = message;
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            try
            {
                if (EditorApplication.timeSinceStartup > SessionState.GetFloat("EEG.Step07.Deadline", 0f))
                    throw new TimeoutException("Step 7 Play Mode validation timed out.");
                if (checks == null || !EditorApplication.isPlaying || Time.frameCount == lastFrame) return;
                lastFrame = Time.frameCount;
                if (!checks.MoveNext()) Finish(null);
            }
            catch (Exception error) { Finish(error); }
        }

        private static void Finish(Exception error)
        {
            Application.logMessageReceived -= OnLog;
            wire?.Dispose();
            if (sender != null) { if (!sender.HasExited) sender.Kill(); sender.Dispose(); sender = null; }
            EditorApplication.update -= Tick;
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            SessionState.SetBool(ActiveKey, false);
            SessionState.SetBool(FinishedKey, true);
            SessionState.SetInt("EEG.Step07.Result", error == null ? 0 : 1);
            if (error != null) Debug.LogException(error);
            else if (!SessionState.GetBool(TimeoutOnlyKey, false))
                Debug.Log("STEP07_PLAY_OK: real Play Mode keyboard input, Input System pointer clicks, stop gate, reset, HUD/buttons and camera passed.");
            EditorApplication.ExitPlaymode();
        }

        private static IEnumerator RunChecks()
        {
            // These are temporary test devices/settings and are never saved as project assets.
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            // A hidden batch Editor has no focused Game View; route test events to its player loop.
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard.MakeCurrent();
            mouse.MakeCurrent();
            var components = SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Component>(true)).ToArray();
            var simulation = components.OfType<SimulationController>().Single();
            var movement = components.OfType<WheelchairMovement>().Single();
            var hud = components.OfType<WheelchairStatusUI>().Single();
            var camera = components.OfType<CameraFollow>().Single();
            Transform panel = hud.transform.Find("StatusPanel");
            Button start = panel.Find("StartButton").GetComponent<Button>();
            Button stop = panel.Find("StopButton").GetComponent<Button>();
            Button reset = panel.Find("ResetButton").GetComponent<Button>();
            Text State(string name) => panel.Find(name).GetComponent<Text>();
            Vector3 initialPosition = movement.transform.position;
            Quaternion initialRotation = movement.transform.rotation;
            for (int i = 0; i < 4; i++) yield return null;
            Check(!simulation.IsRunning && !movement.IsMoving && movement.TurnInput == 0f, "Initial state is not stopped.");
            Check(State("SimulationText").text == "SIMULATION: STOPPED" && start.interactable && !stop.interactable && reset.interactable,
                "Initial HUD/button states are incorrect.");
            Keys(Key.W, Key.A);
            for (int i = 0; i < 8; i++) yield return null;
            CheckPose(movement.transform, initialPosition, initialRotation, "Initial stopped keyboard gate failed.");
            // A direct non-keyboard producer must also be blocked.
            movement.ApplyInput(true, 1f, 1f);
            CheckPose(movement.transform, initialPosition, initialRotation, "Direct command bypassed stopped simulation.");
            Keys();

            IEnumerator click = Click(start);
            while (click.MoveNext()) yield return click.Current;
            Check(simulation.IsRunning && !start.interactable && stop.interactable, "START pointer click did not start simulation.");
            Keys(Key.W);
            for (int i = 0; i < 10; i++) yield return null;
            Check(Vector3.Distance(movement.transform.position, initialPosition) > 0.001f && State("MoveText").text == "MOVE: FORWARD",
                "Running W input failed.");
            foreach (var input in new[] { new[] { Key.A }, new[] { Key.D }, new[] { Key.W, Key.A }, new[] { Key.W, Key.D }, new[] { Key.A, Key.D } })
            {
                Keys(input);
                for (int i = 0; i < 5; i++) yield return null;
                bool forward = input.Contains(Key.W);
                string steering = input.Contains(Key.A) == input.Contains(Key.D) ? "STRAIGHT" : input.Contains(Key.A) ? "LEFT" : "RIGHT";
                Check(State("MoveText").text == "MOVE: " + (forward ? "FORWARD" : "STOPPED")
                    && State("SteeringText").text == "STEERING: " + steering, "Keyboard combination HUD failed.");
                Vector3 view = camera.GetComponent<Camera>().WorldToViewportPoint(movement.transform.position);
                Check(view.z > 0f && view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f, "Camera lost target.");
            }
            Keys(Key.W, Key.D);
            click = Click(stop);
            while (click.MoveNext()) yield return click.Current;
            Vector3 stoppedPosition = movement.transform.position;
            Quaternion stoppedRotation = movement.transform.rotation;
            Check(!simulation.IsRunning && !movement.IsMoving && movement.TurnInput == 0f, "STOP did not clear motion immediately.");
            for (int i = 0; i < 8; i++) yield return null;
            CheckPose(movement.transform, stoppedPosition, stoppedRotation, "Held input moved the Cube after STOP.");
            Check(State("MoveText").text == "MOVE: STOPPED" && State("SteeringText").text == "STEERING: STRAIGHT", "Stopped HUD is stale.");
            Keys();
            click = Click(start);
            while (click.MoveNext()) yield return click.Current;
            // Exercise distant reset in addition to keyboard movement, without changing the initial snapshot.
            movement.ApplyInput(true, 1f, 5f);
            Keys(Key.W, Key.A);
            for (int i = 0; i < 8; i++) yield return null;
            click = Click(reset);
            while (click.MoveNext()) yield return click.Current;
            CheckPose(movement.transform, initialPosition, initialRotation, "RESET did not restore the runtime start pose.");
            Check(!simulation.IsRunning && !movement.IsMoving && movement.TurnInput == 0f, "RESET did not leave simulation stopped.");
            var cameraData = new SerializedObject(camera);
            Vector3 expectedCamera = initialPosition + Quaternion.Euler(0f, initialRotation.eulerAngles.y, 0f)
                * cameraData.FindProperty("offset").vector3Value;
            Check(Vector3.Distance(camera.transform.position, expectedCamera) < 0.002f, "Camera did not snap on RESET.");
            for (int i = 0; i < 8; i++) yield return null;
            CheckPose(movement.transform, initialPosition, initialRotation, "Held W moved the Cube after RESET.");
            Check(State("SimulationText").text == "SIMULATION: STOPPED" && start.interactable && !stop.interactable && reset.interactable,
                "RESET HUD/button state is wrong.");
            Keys();
            CheckCustomInitialPose();
            Canvas.ForceUpdateCanvases();
            foreach (Text text in hud.GetComponentsInChildren<Text>())
                Check(text.preferredWidth <= text.rectTransform.rect.width && text.preferredHeight <= text.rectTransform.rect.height,
                    "UI text does not fit: " + text.name);
            string[] args = Environment.GetCommandLineArgs();
            int previewIndex = Array.IndexOf(args, "-hudPreviewPath");
            if (previewIndex >= 0 && previewIndex + 1 < args.Length)
            {
                // Reuse only the existing offscreen preview helper; no earlier setup is executed.
                Type previewType = Type.GetType("EEGWheelchairSimulator.Editor.Step04HudValidation, Assembly-CSharp-Editor");
                previewType?.GetMethod("RenderPreview", BindingFlags.Static | BindingFlags.NonPublic)
                    ?.Invoke(null, new object[] { hud.GetComponent<Canvas>(), args[previewIndex + 1] });
            }
            foreach (var item in SocketChecks(simulation, movement, hud, camera, initialPosition, initialRotation)) yield return item;
            foreach (var item in PredictionChecks(simulation, movement, hud)) yield return item;
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            keyboard = null;
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            mouse = null;
            Check(runtimeError == null, "Runtime Console error: " + runtimeError);
        }

        private static System.Collections.Generic.IEnumerable<object> SocketChecks(SimulationController simulation,
            WheelchairMovement movement, WheelchairStatusUI hud, CameraFollow camera, Vector3 initialPosition, Quaternion initialRotation)
        {
            var receiver = movement.GetComponent<PythonWheelchairReceiver>();
            Check(receiver != null && !receiver.IsListening, "Keyboard mode must not start TCP listener.");
            var receiverData = new SerializedObject(receiver);
            var timeoutProperty = receiverData.FindProperty("commandTimeoutSeconds");
            float originalTimeout = timeoutProperty.floatValue;
            // Heavy multi-floor batch frames can exceed 2 s during single-command socket checks;
            // command timeout behaviour is verified explicitly in CommandTimeoutChecks / BeginCommandTimeout.
            timeoutProperty.floatValue = Mathf.Max(originalTimeout, 15f);
            receiverData.ApplyModifiedPropertiesWithoutUndo();
            simulation.ResetSimulation();
            simulation.SetControlSource(WheelchairControlSource.Python);
            foreach (var item in WaitFor(() => receiver.IsListening, "Listener did not start")) yield return item;
            for (int i = 0; i < 3; i++) yield return null;
            Check(hud.transform.Find("StatusPanel/ControlText").GetComponent<Text>().text == "CONTROL: PYTHON", "HUD source is not actual source.");
            StartSender();
            foreach (var item in WaitFor(() => receiver.IsConnected, "Python sender did not connect")) yield return item;
            foreach (var item in Send("forward", receiver)) yield return item;
            CheckPose(movement.transform, initialPosition, initialRotation, "Python bypassed initial STOPPED.");
            Check(receiver.LastConfidence == 0.87 && receiver.LastTimestamp > 1700000000, "Metadata was not retained.");
            simulation.StartSimulation();
            for (int i = 0; i < 8; i++) yield return null;
            CheckPose(movement.transform, initialPosition, initialRotation, "START replayed stopped command.");
            foreach (string command in new[] { "left", "right", "forward", "stop" })
            {
                Vector3 before = movement.transform.position;
                float yaw = movement.HeadingDegrees;
                foreach (var item in Send(command, receiver)) yield return item;
                for (int i = 0; i < 6; i++) yield return null;
                string expectedSteering = command == "left" ? "LEFT" : command == "right" ? "RIGHT" : "STRAIGHT";
                Check(hud.transform.Find("StatusPanel/MoveText").GetComponent<Text>().text == "MOVE: " + (command == "forward" ? "FORWARD" : "STOPPED")
                    && hud.transform.Find("StatusPanel/SteeringText").GetComponent<Text>().text == "STEERING: " + expectedSteering,
                    "Socket command/HUD mapping failed: " + command);
                if (command == "left" || command == "right")
                {
                    float angle = Mathf.DeltaAngle(yaw, movement.HeadingDegrees);
                    Check(command == "left" ? angle < 0 : angle > 0, "Wrong turn direction.");
                    Check(Vector3.Distance(before, movement.transform.position) < 0.001f, "Turn command moved forward.");
                }
                if (command == "forward") Check(Vector3.Distance(before, movement.transform.position) > 0.001f, "FORWARD did not move.");
                Vector3 view = camera.GetComponent<Camera>().WorldToViewportPoint(movement.transform.position);
                Check(view.z > 0 && view.x > 0 && view.x < 1 && view.y > 0 && view.y < 1, "Camera lost TCP controlled Cube.");
            }
            Vector3 stopped = movement.transform.position;
            Quaternion stoppedRotation = movement.transform.rotation;
            Keys(Key.W, Key.A);
            for (int i = 0; i < 8; i++) yield return null;
            movement.ApplyInput(true, 1, 1); // Default Keyboard source also rejected at common layer.
            CheckPose(movement.transform, stopped, stoppedRotation, "Keyboard bypassed Python source selection.");
            Keys();
            foreach (var item in Send("forward", receiver)) yield return item;
            simulation.StopSimulation();
            stopped = movement.transform.position;
            stoppedRotation = movement.transform.rotation;
            Check(receiver.CurrentCommand == "STOP", "STOP did not synchronously clear Python command.");
            foreach (var item in Send("left", receiver)) yield return item;
            foreach (var item in Send("forward", receiver)) yield return item;
            CheckPose(movement.transform, stopped, stoppedRotation, "Stopped Python command moved Cube.");
            simulation.StartSimulation();
            for (int i = 0; i < 8; i++) yield return null;
            CheckPose(movement.transform, stopped, stoppedRotation, "Restart replayed stale command.");
            foreach (var item in Send("right", receiver)) yield return item;
            simulation.ResetSimulation();
            CheckPose(movement.transform, initialPosition, initialRotation, "Socket RESET pose mismatch.");
            Check(!simulation.IsRunning && receiver.CurrentCommand == "STOP", "Socket RESET failed to clear state.");
            Vector3 expectedCamera = initialPosition + initialRotation * new SerializedObject(camera).FindProperty("offset").vector3Value;
            Check(Vector3.Distance(camera.transform.position, expectedCamera) < 0.002f, "Socket RESET camera snap failed.");
            simulation.StartSimulation();
            foreach (var item in Send("forward", receiver)) yield return item;
            sender.StandardInput.WriteLine("quit"); sender.StandardInput.Flush();
            foreach (var item in WaitFor(() => !receiver.IsConnected && sender.HasExited, "Python quit did not disconnect")) yield return item;
            for (int i = 0; i < 3; i++) yield return null;
            stopped = movement.transform.position; stoppedRotation = movement.transform.rotation;
            for (int i = 0; i < 8; i++) yield return null;
            CheckPose(movement.transform, stopped, stoppedRotation, "Disconnect left motion active.");
            Check(receiver.IsListening && simulation.IsRunning && receiver.CurrentCommand == "STOP", "Disconnect killed listener or changed simulation state.");
            sender.Dispose(); sender = null;
            StartSender();
            foreach (var item in WaitFor(() => receiver.IsConnected, "Reconnect failed")) yield return item;
            for (int i = 0; i < 5; i++) yield return null;
            CheckPose(movement.transform, stopped, stoppedRotation, "Reconnect replayed old motion.");
            foreach (var item in Send("left", receiver)) yield return item;
            sender.StandardInput.WriteLine("quit"); sender.StandardInput.Flush();
            foreach (var item in WaitFor(() => !receiver.IsConnected && sender.HasExited, "Second disconnect failed")) yield return item;
            sender.Dispose(); sender = null;

            // Adversarial framing uses a test-only peer; the preceding commands used the actual Python script.
            wire = new System.Net.Sockets.TcpClient();
            var connect = wire.ConnectAsync("127.0.0.1", 5055);
            foreach (var item in WaitFor(() => connect.IsCompleted && receiver.IsConnected, "Raw peer did not connect")) yield return item;
            Check(!connect.IsFaulted, "Raw peer connection failed.");
            int received = receiver.ReceivedCount;
            WriteWire("{\"command\":\"LEFT\",");
            for (int i = 0; i < 6; i++) yield return null;
            Check(receiver.ReceivedCount == received && receiver.CurrentCommand == "STOP", "Partial line was applied before newline.");
            WriteWire("\"confidence\":0.01,\"timestamp\":123.5}\n");
            foreach (var item in WaitFor(() => receiver.ReceivedCount > received, "Split NDJSON did not assemble")) yield return item;
            Check(receiver.CurrentCommand == "LEFT" && receiver.LastConfidence == 0.01 && receiver.LastTimestamp == 123.5, "Low confidence incorrectly rejected or metadata lost.");
            received = receiver.ReceivedCount;
            WriteWire("{bad json}\n{\"command\":\"UNKNOWN\",\"confidence\":0.9,\"timestamp\":1}\n{\"command\":\"STOP\"}\n");
            for (int i = 0; i < 12; i++) yield return null;
            Check(receiver.ReceivedCount == received && receiver.CurrentCommand == "LEFT", "Invalid/unknown message was accepted.");
            WriteWire("{\"command\":\"FORWARD\",\"confidence\":0.87,\"timestamp\":2}\n{\"command\":\"STOP\",\"confidence\":0.87,\"timestamp\":3}\n");
            foreach (var item in WaitFor(() => receiver.ReceivedCount == received + 2, "Combined NDJSON lines not parsed")) yield return item;
            Check(receiver.CurrentCommand == "STOP", "Last message in batch did not win.");
            // A line begun before STOP/START cannot become a fresh command after restart.
            WriteWire("{\"command\":\"FORWARD\",");
            for (int i = 0; i < 6; i++) yield return null;
            simulation.StopSimulation(); simulation.StartSimulation();
            received = receiver.ReceivedCount;
            WriteWire("\"confidence\":0.87,\"timestamp\":4}\n");
            for (int i = 0; i < 10; i++) yield return null;
            Check(receiver.ReceivedCount == received && receiver.CurrentCommand == "STOP", "Old partial line crossed input reset boundary.");
            WriteWire(new string('x', 4097) + "\n");
            foreach (var item in WaitFor(() => !receiver.IsConnected, "Oversized line did not close offending peer")) yield return item;
            Check(receiver.IsListening, "Bad client killed listener.");
            wire.Dispose(); wire = null;
            simulation.SetControlSource(WheelchairControlSource.Keyboard);
            Check(!receiver.IsListening && receiver.CurrentCommand == "STOP", "Source switch did not close listener/clear command.");
            stopped = movement.transform.position;
            Keys(Key.W);
            for (int i = 0; i < 8; i++) yield return null;
            Check(Vector3.Distance(stopped, movement.transform.position) > 0.001f, "Switching back to Keyboard failed.");
            Keys();
            simulation.ResetSimulation();
            simulation.SetControlSource(WheelchairControlSource.Python);
            foreach (var item in WaitFor(() => receiver.IsListening, "Listener could not restart on same port")) yield return item;
            receiverData.Update();
            timeoutProperty.floatValue = originalTimeout;
            receiverData.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("STEP07_SOCKET_OK: actual Python sender; metadata; four commands; source/STOP/RESET gates; stale-command invalidation; disconnect/reconnect; split/combined/invalid/oversized NDJSON; camera/HUD; listener restart.");
        }

        private static System.Collections.Generic.IEnumerable<object> WaitFor(Func<bool> condition, string message)
        {
            double deadline = EditorApplication.timeSinceStartup + 6;
            while (!condition())
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException(message);
                yield return null;
            }
            yield return null;
        }

        private static System.Collections.Generic.IEnumerable<object> Send(string command, PythonWheelchairReceiver receiver)
        {
            int before = receiver.ReceivedCount;
            sender.StandardInput.WriteLine(command);
            sender.StandardInput.Flush();
            foreach (var item in WaitFor(() => receiver.ReceivedCount > before, "Sender command timed out: " + command)) yield return item;
        }

        private static void StartSender()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-pythonExe");
            if (index < 0) throw new InvalidOperationException("Pass -pythonExe for real Python integration tests.");
            sender = new System.Diagnostics.Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo(args[index + 1], "-u \"" + Path.GetFullPath("Tools/PythonTestSender/send_commands.py") + "\"")
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
                }
            };
            sender.Start();
            // Drain redirected pipes without touching any Unity API from these callbacks.
            sender.BeginOutputReadLine();
            sender.BeginErrorReadLine();
        }

        private static void WriteWire(string text)
        {
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(text);
            wire.GetStream().Write(bytes, 0, bytes.Length);
        }

        private static System.Collections.Generic.IEnumerable<object> PredictionChecks(SimulationController simulation,
            WheelchairMovement movement, WheelchairStatusUI hud)
        {
            var receiver = movement.GetComponent<PythonWheelchairReceiver>();
            string Label(string name) => hud.transform.Find("StatusPanel/" + name).GetComponent<Text>().text;
            simulation.ResetSimulation();
            for (int i = 0; i < 3; i++) yield return null;
            Check(Label("ConnectionText") == "CONNECTION: WAITING" && Label("PredictionText") == "PREDICTION: -"
                && Label("ConfidenceText") == "CONFIDENCE: -", "Initial waiting HUD is stale.");
            Vector3 position = movement.transform.position;
            Quaternion rotation = movement.transform.rotation;
            string[] args = Environment.GetCommandLineArgs();
            int pythonIndex = Array.IndexOf(args, "-pythonExe");
            sender = new System.Diagnostics.Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo(args[pythonIndex + 1],
                    "-u \"" + Path.GetFullPath("Tools/PythonTestSender/stream_sender.py") + "\" --interval 0.15")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true }
            };
            sender.Start(); sender.BeginOutputReadLine(); sender.BeginErrorReadLine();
            foreach (var item in WaitFor(() => receiver.LastSequence >= 8, "Continuous fake predictions were not received")) yield return item;
            CheckPose(movement.transform, position, rotation, "Streaming predictions moved stopped Cube.");
            Check(Label("ConnectionText") == "CONNECTION: CONNECTED" && receiver.HasPrediction, "Connected prediction HUD missing.");
            Check(Label("PredictionText") == "PREDICTION: " + receiver.LastReceivedCommand, "Prediction HUD is not last received packet.");
            Check(Label("ConfidenceText") == "CONFIDENCE: " + (receiver.LastConfidence * 100).ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "%",
                "Confidence HUD percentage mismatch.");
            Check(Label("MoveText") == "MOVE: STOPPED" && Label("SteeringText") == "STEERING: STRAIGHT", "Stopped streaming movement HUD mismatch.");
            long? previousSequence = receiver.LastSequence;
            simulation.StartSimulation();
            Check(receiver.CurrentCommand == "STOP" && receiver.LastSequence == previousSequence, "START replayed prediction or cleared display history.");
            foreach (var item in WaitFor(() => receiver.LastSequence >= previousSequence + 6, "Running stream stopped receiving")) yield return item;
            Check(Vector3.Distance(position, movement.transform.position) > 0.001f, "New running stream did not move Cube.");
            simulation.StopSimulation();
            position = movement.transform.position; rotation = movement.transform.rotation;
            previousSequence = receiver.LastSequence;
            foreach (var item in WaitFor(() => receiver.LastSequence >= previousSequence + 4, "STOP stopped prediction receive")) yield return item;
            CheckPose(movement.transform, position, rotation, "STOP failed while streaming.");
            simulation.StartSimulation();
            foreach (var item in WaitFor(() => receiver.CurrentCommand == "FORWARD", "No fresh FORWARD after restart")) yield return item;
            sender.Kill();
            foreach (var item in WaitFor(() => sender.HasExited && !receiver.IsConnected, "Stream termination did not disconnect")) yield return item;
            sender.Dispose(); sender = null;
            for (int i = 0; i < 3; i++) yield return null;
            Check(!receiver.HasPrediction && receiver.LastSequence == null && receiver.CurrentCommand == "STOP", "Disconnect retained prediction/command.");
            Check(Label("ConnectionText") == "CONNECTION: WAITING" && Label("PredictionText") == "PREDICTION: -"
                && Label("ConfidenceText") == "CONFIDENCE: -", "Disconnect HUD did not clear.");

            wire = new System.Net.Sockets.TcpClient();
            var connect = wire.ConnectAsync("127.0.0.1", 5055);
            foreach (var item in WaitFor(() => connect.IsCompleted && receiver.IsConnected, "Prediction peer reconnect failed")) yield return item;
            simulation.StopSimulation();
            int count = receiver.ReceivedCount;
            WriteWire("{\"command\":\"LEFT\",\"confidence\":0.914,\"timestamp\":1726362000.125,\"sequence\":12}\n");
            foreach (var item in WaitFor(() => receiver.ReceivedCount > count, "v0.2 message missing")) yield return item;
            for (int i = 0; i < 3; i++) yield return null;
            Check(receiver.LastSequence == 12 && receiver.LastTimestamp == 1726362000.125, "v0.2 sequence/timestamp lost.");
            Check(Label("PredictionText") == "PREDICTION: LEFT" && Label("ConfidenceText") == "CONFIDENCE: 91.4%"
                && Label("SteeringText") == "STEERING: STRAIGHT", "Received prediction was inferred from movement.");
            int previewIndex = Array.IndexOf(args, "-hudPreviewPath");
            if (previewIndex >= 0)
            {
                // Batch frames run much faster than the Button color fade (0.08 s).
                // Let the existing UI transition finish before capturing a stopped-state preview.
                double settled = EditorApplication.timeSinceStartup + 0.15;
                foreach (var item in WaitFor(() => EditorApplication.timeSinceStartup >= settled, "HUD fade did not settle")) yield return item;
                Type.GetType("EEGWheelchairSimulator.Editor.Step04HudValidation, Assembly-CSharp-Editor")
                    .GetMethod("RenderPreview", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { hud.GetComponent<Canvas>(), args[previewIndex + 1] });
            }
            simulation.StartSimulation();
            position = movement.transform.position; rotation = movement.transform.rotation;
            for (int i = 0; i < 8; i++) yield return null;
            CheckPose(movement.transform, position, rotation, "Old prediction replayed on START.");
            Check(Label("PredictionText") == "PREDICTION: LEFT" && Label("SteeringText") == "STEERING: STRAIGHT", "START conflated prediction with movement.");
            count = receiver.ReceivedCount;
            WriteWire("{\"command\":\"RIGHT\",\"confidence\":0,\"timestamp\":2}\n");
            foreach (var item in WaitFor(() => receiver.ReceivedCount > count, "v0.1 message rejected")) yield return item;
            for (int i = 0; i < 4; i++) yield return null;
            Check(receiver.LastSequence == null && receiver.CurrentCommand == "RIGHT" && Label("ConfidenceText") == "CONFIDENCE: 0.0%",
                "v0.1/zero confidence compatibility failed (no threshold allowed).");
            count = receiver.ReceivedCount;
            WriteWire("{oops}\n{\"confidence\":0.8,\"timestamp\":1}\n{\"command\":\"LEFT\",\"timestamp\":1}\n"
                + "{\"command\":\"LEFT\",\"confidence\":-0.1,\"timestamp\":1}\n"
                + "{\"command\":\"LEFT\",\"confidence\":1.1,\"timestamp\":1}\n"
                + "{\"command\":\"UNKNOWN\",\"confidence\":0.8,\"timestamp\":1}\n\n  \r\n");
            for (int i = 0; i < 15; i++) yield return null;
            Check(receiver.IsConnected && receiver.ReceivedCount == count && receiver.CurrentCommand == "RIGHT"
                && Label("PredictionText") == "PREDICTION: RIGHT" && Label("ConfidenceText") == "CONFIDENCE: 0.0%",
                "Invalid message changed prediction or movement command.");
            foreach (var item in CommandTimeoutChecks(simulation, movement, receiver)) yield return item;
            count = receiver.ReceivedCount;
            WriteWire("{\"command\":\"STOP\",\"confidence\":1,\"timestamp\":3,\"sequence\":13}\n");
            foreach (var item in WaitFor(() => receiver.ReceivedCount > count, "Receiver stopped after invalid messages")) yield return item;
            for (int i = 0; i < 3; i++) yield return null;
            Check(Label("ConfidenceText") == "CONFIDENCE: 100.0%", "Confidence upper boundary formatting failed.");
            simulation.ResetSimulation();
            Check(!simulation.IsRunning && receiver.CurrentCommand == "STOP" && receiver.HasPrediction, "RESET did not separate prediction and motion.");
            simulation.SetControlSource(WheelchairControlSource.Keyboard);
            wire.Dispose(); wire = null;
            for (int i = 0; i < 3; i++) yield return null;
            Check(!receiver.HasPrediction && Label("ConnectionText") == "CONNECTION: -" && Label("PredictionText") == "PREDICTION: -"
                && Label("ConfidenceText") == "CONFIDENCE: -", "Keyboard mode retained Python HUD data.");
            Debug.Log("STEP07_PREDICTION_OK: real Python stream, STOPPED display/blocked movement, new-only START, disconnect/reconnect clearing, v0.1/v0.2, metadata, invalid messages and confidence boundaries.");
        }

        private static System.Collections.Generic.IEnumerable<object> CommandTimeoutChecks(
            SimulationController simulation, WheelchairMovement movement, PythonWheelchairReceiver receiver)
        {
            const string right = "{\"command\":\"RIGHT\",\"confidence\":0.9,\"timestamp\":4102444800}\n";
            const string forward = "{\"command\":\"FORWARD\",\"confidence\":0.9,\"timestamp\":1}\n";
            int count = receiver.ReceivedCount;
            WriteWire(right);
            foreach (var item in WaitFor(() => receiver.ReceivedCount > count, "Timed command was not received")) yield return item;
            Check(receiver.CurrentCommand == "RIGHT" && movement.TurnInput > 0, "Fresh command did not turn before timeout.");
            double started = EditorApplication.timeSinceStartup;
            float previousTimeScale = Time.timeScale;
            try
            {
                Time.timeScale = 0f;
                foreach (var item in WaitFor(() => EditorApplication.timeSinceStartup >= started + 1.4,
                    "Real-time clock did not advance")) yield return item;
                Check(receiver.CurrentCommand == "RIGHT", "Command expired early.");
                count = receiver.ReceivedCount;
                WriteWire("{\"command\":\"INVALID\",\"confidence\":1,\"timestamp\":1}\n");
                foreach (var item in WaitFor(() => receiver.CurrentCommand == "STOP",
                    "Silent connection did not stop movement")) yield return item;
                Check(EditorApplication.timeSinceStartup - started < 3.2 && receiver.ReceivedCount == count,
                    "Invalid command refreshed the timeout.");
                Check(receiver.IsConnected && simulation.IsRunning && movement.TurnInput == 0,
                    "Timeout did not clear rotation while keeping the connection and simulation active.");
            }
            finally { Time.timeScale = previousTimeScale; }

            Vector3 stoppedPosition = movement.transform.position;
            Quaternion stoppedRotation = movement.transform.rotation;
            for (int i = 0; i < 8; i++) yield return null;
            CheckPose(movement.transform, stoppedPosition, stoppedRotation, "Expired command resumed when time scale was restored.");

            // Let a command age on the socket queue while the main thread is stalled.
            count = receiver.ReceivedCount;
            WriteWire(right);
            System.Threading.Thread.Sleep(2400);
            foreach (var item in WaitFor(() => receiver.ReceivedCount > count, "Queued command was not received")) yield return item;
            Check(receiver.CurrentCommand == "STOP", "Old queued command resumed movement.");
            CheckPose(movement.transform, stoppedPosition, stoppedRotation, "Old queued command changed the wheelchair pose.");

            WriteWire(forward);
            foreach (var item in WaitFor(() => receiver.CurrentCommand == "FORWARD" && movement.IsMoving,
                "Fresh command did not resume movement on the same connection")) yield return item;
            foreach (var item in WaitFor(() => receiver.CurrentCommand == "STOP", "Forward command did not expire")) yield return item;
            Check(receiver.IsConnected && !movement.IsMoving, "Timeout did not clear forward motion.");
            stoppedPosition = movement.transform.position;
            stoppedRotation = movement.transform.rotation;
            for (int i = 0; i < 8; i++) yield return null;
            CheckPose(movement.transform, stoppedPosition, stoppedRotation, "Wheelchair moved after the forward command expired.");
            Debug.Log("PYTHON_COMMAND_TIMEOUT_OK: rotation and forward stop, real-time expiry, malformed and queued packets, same-connection recovery.");
        }

        private static IEnumerator RunCommandTimeoutChecks()
        {
            var simulation = UnityEngine.Object.FindFirstObjectByType<SimulationController>();
            var receiver = UnityEngine.Object.FindFirstObjectByType<PythonWheelchairReceiver>();
            var movement = receiver.GetComponent<WheelchairMovement>();
            simulation.SetControlSource(WheelchairControlSource.Python);
            simulation.StartSimulation();
            foreach (var item in WaitFor(() => receiver.IsListening, "Timeout test listener did not start")) yield return item;
            wire = new System.Net.Sockets.TcpClient();
            var connection = wire.ConnectAsync("127.0.0.1", 5055);
            foreach (var item in WaitFor(() => connection.IsCompleted && receiver.IsConnected,
                "Timeout test client could not connect")) yield return item;
            foreach (var item in CommandTimeoutChecks(simulation, movement, receiver)) yield return item;
            string telemetryPath = receiver.TelemetryPath;
            Check(!string.IsNullOrEmpty(telemetryPath) && File.Exists(telemetryPath), "Replay telemetry was not created.");
            string[] telemetry;
            using (var stream = new FileStream(telemetryPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream))
                telemetry = reader.ReadToEnd().Split('\n');
            Check(telemetry.Any(line => line.StartsWith("timeout,") && line.Split(',')[7] == "STOP"),
                "Timeout STOP is missing from the telemetry.");
            Check(telemetry.Any(line => line.StartsWith("motion,")), "Motion samples are missing from telemetry.");
            var hud = UnityEngine.Object.FindFirstObjectByType<WheelchairStatusUI>();
            hud.RefreshDisplay();
            Canvas.ForceUpdateCanvases();
            var label = hud.transform.Find("StatusPanel/ConnectionText").GetComponent<Text>();
            Check(label.text.Contains("TIMEOUT STOP"), "Timeout state is missing from HUD.");
            Check(label.preferredWidth <= label.rectTransform.rect.width && label.preferredHeight <= label.rectTransform.rect.height,
                "Timeout connection HUD text does not fit.");
            var sourceButton = hud.transform.Find("StatusPanel/ControlText").GetComponent<Button>();
            Check(sourceButton != null, "Built-player control source button is missing.");
            sourceButton.onClick.Invoke();
            Check(simulation.ControlSource == WheelchairControlSource.Keyboard && !simulation.IsRunning,
                "Source switch must stop playback and select Keyboard.");
            sourceButton.onClick.Invoke();
            Check(simulation.ControlSource == WheelchairControlSource.Python && !simulation.IsRunning,
                "Source switch must select Python in the stopped state.");
            Debug.Log("REPLAY_TELEMETRY_UI_OK: motion log, timeout STOP, HUD and runtime source selection.");
            Check(runtimeError == null, "Unexpected runtime error: " + runtimeError);
        }

        private static void Keys(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        }

        private static IEnumerator Click(Button button)
        {
            Check(button.interactable, "Test attempted to click disabled button: " + button.name);
            Canvas.ForceUpdateCanvases();
            var rect = button.transform as RectTransform;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            // Actual InputSystem events go through EventSystem raycasting and persistent Button.onClick.
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            for (int i = 0; i < 2; i++) yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 });
            for (int i = 0; i < 2; i++) yield return null;
            LogPointer(button, point, "pressed");
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            for (int i = 0; i < 3; i++) yield return null;
            LogPointer(button, point, "released");
        }

        private static void LogPointer(Button button, Vector2 point, string phase)
        {
            var system = EventSystem.current;
            var module = system.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            var hits = new System.Collections.Generic.List<RaycastResult>();
            system.RaycastAll(new PointerEventData(system) { position = point }, hits);
            Debug.Log($"STEP07_POINTER {phase}: target={button.name} point={point} screen={Screen.width}x{Screen.height} device={mouse.position.ReadValue()} pressed={mouse.leftButton.isPressed} module={system.currentInputModule} focused={Application.isFocused} pointEnabled={module.point.action.enabled} clickEnabled={module.leftClick.action.enabled} actionPoint={module.point.action.ReadValue<Vector2>()} actionClick={module.leftClick.action.ReadValue<float>()} hits={string.Join(",", hits.Select(hit => hit.gameObject.name))}");
        }

        private static void CheckCustomInitialPose()
        {
            var go = new GameObject("Step07CustomPoseCheck");
            go.SetActive(false);
            try
            {
                go.transform.SetPositionAndRotation(new Vector3(3f, 0.75f, -2f), Quaternion.Euler(0f, 37f, 0f));
                var movement = go.AddComponent<WheelchairMovement>();
                var simulation = go.AddComponent<SimulationController>();
                var movementData = new SerializedObject(movement);
                movementData.FindProperty("simulation").objectReferenceValue = simulation;
                movementData.ApplyModifiedPropertiesWithoutUndo();
                var simulationData = new SerializedObject(simulation);
                simulationData.FindProperty("movement").objectReferenceValue = movement;
                simulationData.ApplyModifiedPropertiesWithoutUndo();
                go.SetActive(true);
                simulation.StartSimulation();
                movement.ApplyInput(true, -1f, 2f);
                simulation.ResetSimulation();
                CheckPose(go.transform, new Vector3(3f, 0.75f, -2f), Quaternion.Euler(0f, 37f, 0f), "Reset used a hardcoded pose.");
                Check(!simulation.IsRunning, "Custom pose reset must stop simulation.");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        private static void CheckPose(Transform target, Vector3 position, Quaternion rotation, string message)
        {
            Check(Vector3.Distance(target.position, position) < 0.001f && Quaternion.Angle(target.rotation, rotation) < 0.05f, message);
        }

        private static void Check(bool passed, string message)
        {
            if (!passed) throw new InvalidOperationException(message);
        }
    }
}



