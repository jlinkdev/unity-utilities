using UnityEditor;
using UnityEngine;

namespace JLink.Eyes.Editor
{
    [CustomPropertyDrawer(typeof(HumanIrisRangeAttribute))]
    internal sealed class HumanIrisRangeDrawer : PropertyDrawer
    {
        // The same drawer serves reusable assets, inline eye components and nested designs.
        static bool IsHuman(SerializedProperty property)
        {
            int fieldStart = property.propertyPath.LastIndexOf('.') + 1;
            var path = property.propertyPath.Substring(0, fieldStart) + nameof(EyeSettings.species);
            var species = property.serializedObject.FindProperty(path);
            return species != null && !species.hasMultipleDifferentValues && species.enumValueIndex == (int)EyeSpecies.Human;
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            IsHuman(property) ? EditorGUIUtility.singleLineHeight : -EditorGUIUtility.standardVerticalSpacing;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (IsHuman(property)) EditorGUI.Slider(position, property, 0f, 1f, label);
        }
    }

    [CustomEditor(typeof(EyeDesign))]
    internal sealed class EyeDesignEditor : UnityEditor.Editor
    {
        private EyeSpecies preset;

        private void OnEnable()
        {
            var design = (EyeDesign)target;
            preset = design.settings?.species ?? EyeSpecies.Human;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var settings = serializedObject.FindProperty("settings");
            preset = (EyeSpecies)EditorGUILayout.EnumPopup("Starting preset", preset);
            if (GUILayout.Button("Use preset"))
            {
                settings.boxedValue = EyeSettings.Preset(preset);
                settings.isExpanded = true;
            }

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(settings, true);
            serializedObject.ApplyModifiedProperties();
        }
    }
}
