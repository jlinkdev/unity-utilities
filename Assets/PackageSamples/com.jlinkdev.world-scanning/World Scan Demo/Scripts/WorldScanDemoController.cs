using jlinkdev.UnityUtilities.WorldScanning;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace jlinkdev.UnityUtilities.WorldScanning.EditableSamples
{
    public sealed class WorldScanDemoController : MonoBehaviour
    {
        [SerializeField] private ScanEmitter emitter;
        [SerializeField] private ScanProfile[] profiles;
        [SerializeField, Min(0f)] private float automaticInterval = 5f;
        [SerializeField] private GUISkin sampleSkin;

        private int profileIndex;
        private float nextAutomaticScan;
        private bool controlsOpen;

        private void Start()
        {
            ApplyProfile();
            if (automaticInterval > 0f)
                EmitPulse();
        }

        private void Update()
        {
            ReadShortcuts();
            if (automaticInterval > 0f && Time.unscaledTime >= nextAutomaticScan)
                EmitPulse();
        }

        private void ReadShortcuts()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.spaceKey.wasPressedThisFrame) EmitPulse();
            if (keyboard.nKey.wasPressedThisFrame) NextProfile();
            if (keyboard.cKey.wasPressedThisFrame) controlsOpen = !controlsOpen;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Space)) EmitPulse();
            if (Input.GetKeyDown(KeyCode.N)) NextProfile();
            if (Input.GetKeyDown(KeyCode.C)) controlsOpen = !controlsOpen;
#endif
        }

        private void OnGUI()
        {
            float width = Mathf.Min(250f, Screen.width - 24f);
            Rect card = new Rect(12f, Screen.height - 84f, width, 72f);
            Event input = Event.current;
            if (input.type == EventType.MouseDown && input.button == 0 &&
                (!controlsOpen || !card.Contains(input.mousePosition)))
            {
                controlsOpen = !controlsOpen;
                input.Use();
            }

            if (!controlsOpen) return;

            GUISkin previous = GUI.skin;
            if (sampleSkin != null) GUI.skin = sampleSkin;
            GUI.BeginGroup(card, GUI.skin.box);
            try
            {
                string profileName = emitter != null && emitter.Profile != null ? emitter.Profile.name : "None";
                GUI.Label(new Rect(10f, 5f, width - 20f, 24f), $"Profile   {profileName}");
                float buttonWidth = (width - 26f) * 0.5f;
                if (GUI.Button(new Rect(9f, 34f, buttonWidth, 28f), "Emit Pulse")) EmitPulse();
                if (GUI.Button(new Rect(17f + buttonWidth, 34f, buttonWidth, 28f), "Next Profile")) NextProfile();
            }
            finally
            {
                GUI.EndGroup();
                GUI.skin = previous;
            }
        }

        private void EmitPulse()
        {
            if (emitter != null)
            {
                emitter.CancelLast();
                emitter.Emit();
            }
            nextAutomaticScan = Time.unscaledTime + automaticInterval;
        }

        private void NextProfile()
        {
            if (profiles == null || profiles.Length == 0)
                return;
            profileIndex = (profileIndex + 1) % profiles.Length;
            ApplyProfile();
            EmitPulse();
        }

        private void ApplyProfile()
        {
            if (emitter != null && profiles != null && profiles.Length > 0)
                emitter.Profile = profiles[profileIndex];
        }
    }
}
