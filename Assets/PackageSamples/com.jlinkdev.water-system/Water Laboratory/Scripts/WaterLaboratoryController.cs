using UnityEngine;
using UnityEngine.UIElements;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace jlinkdev.UnityUtilities.WaterSystem.EditableSamples
{
    /// <summary>Moves one camera between three views of the same floating cases.</summary>
    public sealed class WaterLaboratoryController : MonoBehaviour
    {
        public WaterBody Water;
        public Camera ViewCamera;
        public WaterProfile[] Presets;
        public Rigidbody[] FloatingProps;

        public UIDocument Document;
        public Transform AboveView;
        public Transform WaterlineView;
        public Transform BelowView;
        [SerializeField, Min(0.05f)] private float transitionSeconds = 1.1f;

        private enum Station { Above, Waterline, Below }
        private Station station = Station.Waterline;
        private float progress = 1f;
        private Pose startPose;
        private VisualElement root;
        private Button aboveButton;
        private Button waterlineButton;
        private Button belowButton;

        private void OnEnable()
        {
            if (!ViewCamera) return;
            progress = 1f;
            startPose = new Pose(ViewCamera.transform.position, ViewCamera.transform.rotation);
            UpdateCamera();
        }

        private void Update()
        {
            var currentRoot = Document ? Document.rootVisualElement : null;
            if (currentRoot != root) Bind(currentRoot);

#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) ShowAbove();
            if (keyboard.digit2Key.wasPressedThisFrame) ShowWaterline();
            if (keyboard.digit3Key.wasPressedThisFrame) ShowBelow();
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Alpha1)) ShowAbove();
            if (Input.GetKeyDown(KeyCode.Alpha2)) ShowWaterline();
            if (Input.GetKeyDown(KeyCode.Alpha3)) ShowBelow();
#endif
        }

        private void LateUpdate()
        {
            progress = Mathf.Min(1f, progress + Time.unscaledDeltaTime / Mathf.Max(0.05f, transitionSeconds));
            UpdateCamera();
        }

        public void ShowAbove() => Select(Station.Above);
        public void ShowWaterline() => Select(Station.Waterline);
        public void ShowBelow() => Select(Station.Below);

        private void Select(Station next)
        {
            if (!ViewCamera || station == next) return;
            startPose = new Pose(ViewCamera.transform.position, ViewCamera.transform.rotation);
            progress = 0f;
            station = next;
            UpdateButtons();
        }

        private void UpdateCamera()
        {
            if (!ViewCamera) return;
            var anchor = station == Station.Above ? AboveView : station == Station.Below ? BelowView : WaterlineView;
            if (!anchor) return;
            var position = anchor.position;
            if (station == Station.Waterline && Water)
            {
                // Keep both media visible at the centre of the near plane throughout the wave cycle.
                var nearOffset = anchor.forward * ViewCamera.nearClipPlane;
                var wave = Water.Sample(position + nearOffset, Water.SurfaceTime);
                position.y += wave.Height - Water.transform.position.y - nearOffset.y;
            }

            float blend = Mathf.SmoothStep(0f, 1f, progress);
            ViewCamera.transform.SetPositionAndRotation(
                Vector3.Lerp(startPose.position, position, blend),
                Quaternion.Slerp(startPose.rotation, anchor.rotation, blend));
        }

        private void OnDisable() => Bind(null);

        private void Bind(VisualElement tree)
        {
            if (aboveButton != null) aboveButton.clicked -= ShowAbove;
            if (waterlineButton != null) waterlineButton.clicked -= ShowWaterline;
            if (belowButton != null) belowButton.clicked -= ShowBelow;

            root = tree;
            aboveButton = root?.Q<Button>("above-station");
            waterlineButton = root?.Q<Button>("waterline-station");
            belowButton = root?.Q<Button>("below-station");
            if (aboveButton != null) aboveButton.clicked += ShowAbove;
            if (waterlineButton != null) waterlineButton.clicked += ShowWaterline;
            if (belowButton != null) belowButton.clicked += ShowBelow;
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            aboveButton?.EnableInClassList("selected", station == Station.Above);
            waterlineButton?.EnableInClassList("selected", station == Station.Waterline);
            belowButton?.EnableInClassList("selected", station == Station.Below);
        }
    }
}
