using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace jlinkdev.UnityUtilities.WaterSystem.Editor
{
    [CustomEditor(typeof(WaterBody))]
    [CanEditMultipleObjects]
    internal sealed class WaterBodyEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var body = (WaterBody)target;
            var wallMode = serializedObject.FindProperty("wallCausticsMode");
            if (!wallMode.hasMultipleDifferentValues && body.WallCausticsMode == WallCausticsMode.ArtDirected)
                DrawWallPatches(body);
            if (serializedObject.FindProperty("profile").objectReferenceValue == null)
                EditorGUILayout.HelpBox("Assign a Water Profile to customize the water. Presets are available under Assets > Create > jlinkdev > Water System.", MessageType.Info);
            if (Quaternion.Angle(body.transform.rotation, Quaternion.identity) > 0.01f || (body.transform.lossyScale - Vector3.one).sqrMagnitude > 0.0001f)
                EditorGUILayout.HelpBox("Water bodies support translation only. Reset world rotation and scale, and use Size/Depth to set the bounds. Rotated or scaled water is not supported.", MessageType.Warning);
            if (!(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
                EditorGUILayout.HelpBox("Use a Universal Render Pipeline asset with Render Graph enabled and a Water Renderer Feature on the camera's renderer.", MessageType.Warning);
            var profile = body.Profile;
            float minimumWavelength = float.PositiveInfinity;
            if (profile.Waves != null)
            {
                for (int i = 0; i < Mathf.Min(profile.Waves.Length, WaterProfile.MaximumWaves); i++)
                {
                    if (profile.Waves[i].Amplitude > 0f)
                        minimumWavelength = Mathf.Min(minimumWavelength, Mathf.Max(0.1f, profile.Waves[i].Wavelength));
                }
            }
            float cellSize = Mathf.Max(body.Size.x, body.Size.y) / body.Resolution;
            if (minimumWavelength / cellSize < 4f)
                EditorGUILayout.HelpBox("The shortest wave has fewer than four grid cells per wavelength. Increase Resolution, reduce Size, or lengthen that wave to improve the waterline silhouette.", MessageType.Warning);
            if (body.Depth <= profile.MaximumDisplacement)
                EditorGUILayout.HelpBox("Depth is smaller than the maximum wave displacement. Troughs can cross the volume bottom; increase Depth or reduce wave amplitudes.", MessageType.Warning);
            EditorGUILayout.HelpBox("The waterline and underwater atmosphere require Water Renderer Feature. Select your Universal Renderer Data, then Tools > jlinkdev > Water System > Add Feature to Selected Renderer.", MessageType.Info);
            if (GUILayout.Button("Rebuild Surface Mesh"))
            {
                foreach (var selected in targets)
                {
                    var selectedBody = (WaterBody)selected;
                    Undo.RecordObject(selectedBody, "Rebuild Water Surface");
                    selectedBody.Rebuild();
                    EditorUtility.SetDirty(selectedBody);
                }
            }
        }

        void DrawWallPatches(WaterBody body)
        {
            serializedObject.Update();
            var patches = serializedObject.FindProperty("wallCausticPatches");
            EditorGUILayout.PropertyField(patches, true);
            if (patches.arraySize == 0)
                EditorGUILayout.HelpBox("Place a patch on a wall with its blue (+Z) axis facing the pool. Its size sets the illuminated area.", MessageType.Info);
            else if (patches.arraySize > WaterBody.MaximumWallCausticPatches)
                EditorGUILayout.HelpBox("Rendering uses the first eight enabled patches with positive size and strength.", MessageType.Info);
            serializedObject.ApplyModifiedProperties();

            if (targets.Length != 1 || EditorUtility.IsPersistent(body) || !GUILayout.Button("Add Wall Caustic Patch")) return;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Add Wall Caustic Patch");
            var go = new GameObject("Wall Caustic Patch");
            Undo.RegisterCreatedObjectUndo(go, "Create Wall Caustic Patch");
            Undo.SetTransformParent(go.transform, body.transform, "Parent Wall Caustic Patch");
            Undo.RecordObject(go.transform, "Place Wall Caustic Patch");
            go.transform.SetLocalPositionAndRotation(new Vector3(0f, 1.5f, .5f * body.Size.y), Quaternion.Euler(0f, 180f, 0f));
            var patch = Undo.AddComponent<WaterCausticPatch>(go);
            serializedObject.Update();
            // Fill the first empty reference so removals and prefab overrides retain their order.
            int index = 0;
            while (index < patches.arraySize && patches.GetArrayElementAtIndex(index).objectReferenceValue != null) index++;
            if (index == patches.arraySize) patches.arraySize++;
            patches.GetArrayElementAtIndex(index).objectReferenceValue = patch;
            serializedObject.ApplyModifiedProperties();
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = go;
        }

        [DrawGizmo(GizmoType.Selected | GizmoType.Active)]
        private static void DrawBounds(WaterBody body, GizmoType gizmoType)
        {
            Gizmos.color = new Color(0.08f, 0.78f, 0.92f, 0.75f);
            Bounds bounds = body.WorldBounds;
            Gizmos.DrawWireCube(bounds.center, bounds.size);
        }
    }

    [CustomEditor(typeof(WaterProfile))]
    internal sealed class WaterProfileEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var profile = (WaterProfile)target;
            if (profile.Waves != null && profile.Waves.Length > WaterProfile.MaximumWaves)
                EditorGUILayout.HelpBox("Only the first eight waves are used by rendering and physics. Remove extra entries to avoid ambiguous authoring.", MessageType.Warning);
            EditorGUILayout.LabelField("Maximum vertical displacement", profile.MaximumDisplacement.ToString("0.###") + " m");
            EditorGUILayout.HelpBox("Broad waves affect the geometry, waterline, queries, and buoyancy. Detail normals and caustics are decorative. Waterline Width is measured in render-target pixels.", MessageType.Info);
        }
    }
}
