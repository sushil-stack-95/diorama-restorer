using DioramaRestorer.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace DioramaRestorer.Diorama
{
    /// <summary>
    /// Starter-scene pointer interaction: raycasts the workshop camera onto configured
    /// restoration surfaces and forwards hit UVs to their MaskPainter.
    /// Number keys 1-4 select the restoration tool; Shift boosts brush strength/radius.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorkshopRestorationInput : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField, Min(0.1f)] private float raycastDistance = 20f;
        [SerializeField, Range(0.01f, 1f)] private float brushStrength = 0.22f;
        [SerializeField] private RestorationTool selectedTool = RestorationTool.SoftBrush;
        [SerializeField] private bool showRuntimeToolbar = true;

        private string _lastHitPart = "Tap or click a scooter panel to restore it";
        private int _paintedFrames;
        private MaskPainter _observedPainter;
        private float _dustProgress;
        private float _rustProgress;
        private float _polishProgress;
        private float _paintProgress;

        private static readonly RestorationTool[] Tools =
        {
            RestorationTool.SoftBrush,
            RestorationTool.RustScraper,
            RestorationTool.SpongePolish,
            RestorationTool.PaintTouchUp
        };

        public void Configure(Camera camera)
        {
            targetCamera = camera;
        }

        private void Awake()
        {
            if (targetCamera == null) targetCamera = Camera.main;
        }

        private void OnDisable()
        {
            if (_observedPainter != null)
                _observedPainter.OnStageProgressChanged -= HandleStageProgressChanged;
            _observedPainter = null;
        }

        private void Update()
        {
            if (targetCamera == null) return;
            ReadToolHotkeys();

            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                Vector2 position = Mouse.current.position.ReadValue();
                if (!IsPointerOverUi(-1, position))
                    PaintAt(position);
            }

            if (Touchscreen.current != null)
            {
                var touch = Touchscreen.current.primaryTouch;
                if (touch.press.isPressed)
                {
                    int pointerId = touch.touchId.ReadValue();
                    Vector2 position = touch.position.ReadValue();
                    if (!IsPointerOverUi(pointerId, position))
                        PaintAt(position);
                }
            }
        }

        private void ReadToolHotkeys()
        {
            if (Keyboard.current == null) return;
            if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame)
                selectedTool = Tools[0];
            else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame)
                selectedTool = Tools[1];
            else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame)
                selectedTool = Tools[2];
            else if (Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.numpad4Key.wasPressedThisFrame)
                selectedTool = Tools[3];
        }

        private bool IsPointerOverUi(int pointerId, Vector2 screenPosition)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(pointerId))
                return true;

            Vector2 guiPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            return showRuntimeToolbar && new Rect(16f, 16f, 430f, 190f).Contains(guiPosition);
        }

        private void PaintAt(Vector2 screenPosition)
        {
            Ray ray = targetCamera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, raycastDistance, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
                return;

            var bootstrap = hit.collider.GetComponent<StarterWorkshopPartBootstrap>();
            if (bootstrap == null) return;

            var painter = hit.collider.GetComponent<MaskPainter>();
            if (painter == null) return;

            ObservePainter(painter);
            bool boost = Keyboard.current != null
                && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
            painter.PaintUV(hit.textureCoord, selectedTool, brushStrength, boost);
            _lastHitPart = bootstrap.name;
            _paintedFrames++;
        }

        private void ObservePainter(MaskPainter painter)
        {
            if (_observedPainter == painter) return;
            if (_observedPainter != null)
                _observedPainter.OnStageProgressChanged -= HandleStageProgressChanged;

            _observedPainter = painter;
            _dustProgress = painter.ComputeStageCompletion("dust");
            _rustProgress = painter.ComputeStageCompletion("rust");
            _polishProgress = painter.ComputeStageCompletion("polish");
            _paintProgress = painter.ComputeStageCompletion("paint");
            painter.OnStageProgressChanged += HandleStageProgressChanged;
        }

        private void HandleStageProgressChanged(string stage, float progress)
        {
            switch (stage)
            {
                case "dust": _dustProgress = progress; break;
                case "rust": _rustProgress = progress; break;
                case "polish": _polishProgress = progress; break;
                case "paint": _paintProgress = progress; break;
            }
        }

        private void OnGUI()
        {
            if (!showRuntimeToolbar) return;

            const float width = 430f;
            const float height = 190f;
            GUILayout.BeginArea(new Rect(16f, 16f, width, height), GUI.skin.box);
            GUILayout.Label("DIORAMA RESTORER  |  WORKSHOP TOOLS");
            GUILayout.BeginHorizontal();
            DrawToolButton("1 Dust", RestorationTool.SoftBrush);
            DrawToolButton("2 Rust", RestorationTool.RustScraper);
            DrawToolButton("3 Polish", RestorationTool.SpongePolish);
            DrawToolButton("4 Paint", RestorationTool.PaintTouchUp);
            GUILayout.EndHorizontal();
            GUILayout.Label("Selected: " + selectedTool + "   |   Hold Shift for boost");
            GUILayout.Label(_lastHitPart + "   |   Brush samples: " + _paintedFrames);
            DrawProgressRow("Dust removal", _dustProgress);
            DrawProgressRow("Rust removal", _rustProgress);
            DrawProgressRow("Polishing", _polishProgress);
            DrawProgressRow("Paint repair", _paintProgress);
            GUILayout.EndArea();
        }

        private void DrawProgressRow(string label, float progress)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(92f));
            GUILayout.HorizontalSlider(progress, 0f, 1f);
            GUILayout.Label(Mathf.RoundToInt(progress * 100f) + "%", GUILayout.Width(38f));
            GUILayout.EndHorizontal();
        }

        private void DrawToolButton(string label, RestorationTool tool)
        {
            bool wasEnabled = GUI.enabled;
            GUI.enabled = selectedTool != tool;
            if (GUILayout.Button(label, GUILayout.Height(28f)))
                selectedTool = tool;
            GUI.enabled = wasEnabled;
        }
    }
}
