using System;
using UnityEngine;
using UnityEngine.UIElements;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace jlinkdev.UnityUtilities.Beams.EditableSamples
{
    [ExecuteAlways]
    public sealed class BeamLaboratorySelector : MonoBehaviour
    {
        [SerializeField] private GameObject[] styles;
        [SerializeField] private UIDocument document;
        [SerializeField] private StyleSheet sharedIdentityStyle;
        [SerializeField] private StyleSheet sharedControlStyle;
        [SerializeField, Range(0, 4)] private int selected = 4;

        private static readonly string[] ButtonNames =
            { "trip-laser", "mining-plasma", "golden-tether", "branching-lightning", "tractor-stream" };
        private readonly Button[] buttons = new Button[ButtonNames.Length];
        private readonly Action[] callbacks = new Action[ButtonNames.Length];
        private VisualElement root;

        private void OnEnable()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                callbacks[i] = () =>
                {
                    if (Application.IsPlaying(gameObject)) Select(index);
                };
            }
            Bind(document ? document.rootVisualElement : null);
            if (Application.IsPlaying(gameObject)) Select(selected);
        }

        private void OnDisable() => Bind(null);

        private void Update()
        {
            var tree = document && document.panelSettings ? document.rootVisualElement : null;
            if (tree != root) Bind(tree);
            if (!Application.IsPlaying(gameObject)) return;
            for (int index = 0; index < buttons.Length; index++)
            {
#if ENABLE_INPUT_SYSTEM
                if (Keyboard.current != null && Keyboard.current[(Key)((int)Key.Digit1 + index)].wasPressedThisFrame)
                    Select(index);
#elif ENABLE_LEGACY_INPUT_MANAGER
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + index)))
                    Select(index);
#endif
            }
        }

        public void Select(int index)
        {
            if (styles == null || index < 0 || index >= styles.Length) return;
            selected = index;
            for (int i = 0; i < styles.Length; i++)
                if (styles[i]) styles[i].SetActive(i == selected);
            UpdateButtons();
        }

        private void Bind(VisualElement tree)
        {
            root = tree;
            if (root != null && sharedIdentityStyle && sharedControlStyle)
            {
                if (!root.styleSheets.Contains(sharedIdentityStyle)) root.styleSheets.Add(sharedIdentityStyle);
                if (!root.styleSheets.Contains(sharedControlStyle)) root.styleSheets.Add(sharedControlStyle);
                var symbol = root.Q<Label>(className: "sample-symbol");
                if (symbol != null) symbol.text = "\ue3e4";
            }
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null) buttons[i].clicked -= callbacks[i];
                buttons[i] = root?.Q<Button>(ButtonNames[i]);
                if (buttons[i] != null) buttons[i].clicked += callbacks[i];
            }
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            for (int i = 0; i < buttons.Length; i++)
                buttons[i]?.EnableInClassList("selected", i == selected);
        }

    }
}
