using System.IO;
using jlinkdev.UnityUtilities.Beams.EditableSamples;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace jlinkdev.UnityUtilities.Beams.Development
{
    internal static class BeamLaboratoryPresentation
    {
        private const string SharedUI = "Packages/com.jlinkdev.sample-framework/Runtime/Presentation/UI/";

        public static void Bind(string sampleRoot, BeamLaboratorySelector selector)
        {
            string ui = sampleRoot + "/UI/";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(ui + "Laboratory Panel.asset");
            var identity = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ui + "Sample Identity.uxml");
            if (!panel || !identity) throw new InvalidDataException("Missing Beam Laboratory panel or visual tree in " + ui);

            var document = new GameObject("Sample Identity").AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = identity;
            var fields = new SerializedObject(selector);
            fields.FindProperty("document").objectReferenceValue = document;
            fields.FindProperty("sharedIdentityStyle").objectReferenceValue = AssetDatabase.LoadAssetAtPath<StyleSheet>(SharedUI + "Sample Identity.uss");
            fields.FindProperty("sharedControlStyle").objectReferenceValue = AssetDatabase.LoadAssetAtPath<StyleSheet>(SharedUI + "Sample Controls.uss");
            fields.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
