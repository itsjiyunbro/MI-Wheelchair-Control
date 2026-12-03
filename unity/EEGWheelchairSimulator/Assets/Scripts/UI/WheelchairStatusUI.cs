using UnityEngine;
using UnityEngine.UI;
using System.Globalization;

namespace EEGWheelchairSimulator
{
    [DisallowMultipleComponent]
    public sealed class WheelchairStatusUI : MonoBehaviour
    {
        [SerializeField] private WheelchairMovement movement;
        [SerializeField] private SimulationController simulation;
        [SerializeField] private Text simulationText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button stopButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Text controlText;
        [SerializeField] private Text moveText;
        [SerializeField] private Text steeringText;
        [SerializeField] private Text headingText;
        [SerializeField] private PythonWheelchairReceiver receiver;
        [SerializeField] private Text connectionText;
        [SerializeField] private Text predictionText;
        [SerializeField] private Text confidenceText;

        private bool hasDisplayed;
        private string lastControl;
        private int lastMoveDirection;
        private int lastSteering;
        private int lastHeading;
        private bool lastRunning;
        private string lastConnection, lastPrediction;
        private int lastConfidenceTenths = -1;
        private int baseConnectionFontSize = -1;
        private Button sourceButton;

        private void OnEnable()
        {
            hasDisplayed = false;
            if (connectionText != null && baseConnectionFontSize < 0)
                baseConnectionFontSize = connectionText.fontSize;
            if (controlText != null)
            {
                sourceButton = controlText.GetComponent<Button>();
                if (sourceButton == null) sourceButton = controlText.gameObject.AddComponent<Button>();
                sourceButton.targetGraphic = controlText;
                var colors = sourceButton.colors;
                colors.highlightedColor = new Color(0.55f, 0.95f, 0.90f, 1f);
                colors.pressedColor = new Color(0.35f, 0.80f, 0.75f, 1f);
                sourceButton.colors = colors;
                sourceButton.navigation = new Navigation { mode = Navigation.Mode.None };
                controlText.raycastTarget = true;
                sourceButton.onClick.AddListener(SwitchControlSource);
            }
        }

        private void OnDisable()
        {
            if (sourceButton != null) sourceButton.onClick.RemoveListener(SwitchControlSource);
        }

        private void SwitchControlSource()
        {
            if (simulation == null || simulation.MovementLocked) return;
            simulation.StopSimulation();
            simulation.SetControlSource(simulation.ControlSource == WheelchairControlSource.Python
                ? WheelchairControlSource.Keyboard : WheelchairControlSource.Python);
            RefreshDisplay();
        }

        private void LateUpdate()
        {
            RefreshDisplay();
        }

        // Also used by the optional Editor setup to populate the saved initial labels.
        public void RefreshDisplay()
        {
            if (controlText == null || moveText == null || steeringText == null || headingText == null)
                return;

            int moveDirection = movement != null ? movement.MoveDirection : 0;
            float turn = movement != null ? movement.TurnInput : 0f;
            int steering = turn < 0f ? -1 : turn > 0f ? 1 : 0;
            // Rounding 359.9 degrees must wrap to 0, never display 360.
            int heading = movement != null ? Mathf.RoundToInt(movement.HeadingDegrees) % 360 : -1;
            bool running = simulation != null && simulation.IsRunning;
            string controlSourceLabel = simulation != null && simulation.ControlSource == WheelchairControlSource.Python
                ? "PYTHON" : "KEYBOARD";

            if (simulationText != null && (!hasDisplayed || lastRunning != running))
                simulationText.text = running ? "SIMULATION: RUNNING" : "SIMULATION: STOPPED";
            bool controllerAvailable = simulation != null && simulation.isActiveAndEnabled;
            if (startButton != null) startButton.interactable = controllerAvailable && !running;
            if (stopButton != null) stopButton.interactable = controllerAvailable && running;
            if (resetButton != null) resetButton.interactable = controllerAvailable;

            if (!hasDisplayed || lastControl != controlSourceLabel)
                controlText.text = "CONTROL: " + controlSourceLabel;
            if (!hasDisplayed || lastMoveDirection != moveDirection)
                moveText.text = moveDirection>0?"MOVE: FORWARD":moveDirection<0?"MOVE: BACKWARD":"MOVE: STOPPED";
            if (!hasDisplayed || lastSteering != steering)
                steeringText.text = steering < 0 ? "STEERING: LEFT" : steering > 0 ? "STEERING: RIGHT" : "STEERING: STRAIGHT";
            if (!hasDisplayed || lastHeading != heading)
                headingText.text = heading >= 0 ? "HEADING: " + heading + "\u00B0" : "HEADING: --";

            bool python = simulation != null && simulation.ControlSource == WheelchairControlSource.Python;
            bool connected = python && receiver != null && receiver.IsConnected;
            bool timedOut = connected && receiver.CommandTimedOut;
            bool hasPrediction = connected && receiver.HasPrediction;
            string connection = !python ? "-" : connected ? (timedOut ? "CONNECTED / TIMEOUT STOP" : "CONNECTED") : "WAITING";
            string prediction = hasPrediction ? receiver.LastReceivedCommand : "-";
            int confidenceTenths = hasPrediction ? (int)System.Math.Round(receiver.LastConfidence * 1000) : -1;
            if (connectionText != null && (!hasDisplayed || lastConnection != connection))
            {
                if (baseConnectionFontSize > 0)
                    connectionText.fontSize = timedOut ? Mathf.Min(baseConnectionFontSize, 12) : baseConnectionFontSize;
                connectionText.text = "CONNECTION: " + connection;
            }
            if (predictionText != null && (!hasDisplayed || lastPrediction != prediction))
                predictionText.text = "PREDICTION: " + prediction;
            if (confidenceText != null && (!hasDisplayed || lastConfidenceTenths != confidenceTenths))
                confidenceText.text = confidenceTenths < 0 ? "CONFIDENCE: -"
                    : "CONFIDENCE: " + (confidenceTenths / 10.0).ToString("F1", CultureInfo.InvariantCulture) + "%";
            lastConnection = connection;
            lastPrediction = prediction;
            lastConfidenceTenths = confidenceTenths;

            hasDisplayed = true;
            lastControl = controlSourceLabel;
            lastMoveDirection = moveDirection;
            lastSteering = steering;
            lastHeading = heading;
            lastRunning = running;
        }
    }
}
