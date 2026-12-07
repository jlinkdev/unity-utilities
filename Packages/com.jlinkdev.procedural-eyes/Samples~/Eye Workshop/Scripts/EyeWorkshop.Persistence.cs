using System;
using System.Globalization;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace JLink.Eyes.Workshop
{
    public sealed partial class EyeWorkshop
    {
        [Serializable]
        sealed class SavedDesign
        {
            public int version;
            public EyeSettings design;
        }

        static string DesignFolder => Path.Combine(Application.persistentDataPath, "Eye Workshop");

        void SaveDesign()
        {
#if UNITY_EDITOR
            string path = EditorUtility.SaveFilePanelInProject("Save eye design", state.design.species + " Eye",
                "asset", "Choose where to store the reusable Eye Design.");
            if (string.IsNullOrEmpty(path)) return;
            var existing = AssetDatabase.LoadMainAssetAtPath(path);
            if (existing && !(existing is EyeDesign))
            {
                ShowNotice("Choose an Eye Design asset or a new file.");
                return;
            }
            var asset = existing as EyeDesign;
            var draft = ScriptableObject.CreateInstance<EyeDesign>();
            draft.settings = state.design.Clone();
            if (asset)
            {
                try
                {
                    using var source = new SerializedObject(draft);
                    using var destination = new SerializedObject(asset);
                    destination.CopyFromSerializedProperty(source.FindProperty(nameof(EyeDesign.settings)));
                    destination.ApplyModifiedProperties();
                }
                finally { DestroyImmediate(draft); }
            }
            else
            {
                asset = draft;
                AssetDatabase.CreateAsset(asset, path);
            }
            AssetDatabase.SaveAssetIfDirty(asset);
            ShowNotice("Saved " + Path.GetFileName(path));
#else
            try
            {
                Directory.CreateDirectory(DesignFolder);
                string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
                string filename = state.design.species + "-" + stamp + "-" + Guid.NewGuid().ToString("N").Substring(0,6) + ".json";
                string path = Path.Combine(DesignFolder, filename);
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(new SavedDesign { version = 1, design = state.design }, true));
                File.Move(temp, path);
                ShowNotice("Saved " + state.design.species + " · open it in Form");
                if (tab == 0) RefreshPanel();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                ShowNotice("Could not save the design: " + e.Message);
            }
#endif
        }

        void SavedDesignControls()
        {
#if UNITY_EDITOR
            ActionButton(panel, "Open saved design…", "OpenDesign", () => {
                string picked = EditorUtility.OpenFilePanel("Open eye design", Application.dataPath, "asset");
                if (string.IsNullOrEmpty(picked)) return;
                string path = FileUtil.GetProjectRelativePath(picked);
                var asset = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<EyeDesign>(path);
                if (asset == null || asset.settings == null)
                {
                    ShowNotice("Choose an Eye Design inside the Unity project.");
                    return;
                }
                SelectDesign(asset.settings);
                ShowNotice("Opened " + asset.name);
            });
#else
            try
            {
                if (!Directory.Exists(DesignFolder))
                {
                    Text(panel, "Save a design to reopen it here.", "description");
                    return;
                }
                var files = Directory.GetFiles(DesignFolder, "*.json");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                foreach (string path in files)
                {
                    string name = Path.GetFileNameWithoutExtension(path);
                    string label = SavedDesignLabel(name);
                    ActionButton(panel, label, "Saved-" + name, () => OpenPlayerDesign(path, label), "design-entry")
                        .tooltip = Path.GetFileName(path);
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                ShowNotice("Could not list saved designs: " + e.Message);
            }
#endif
        }

#if !UNITY_EDITOR
        static string SavedDesignLabel(string name)
        {
            string[] parts = name.Split('-');
            if (parts.Length != 5 || !Enum.TryParse(parts[0], out EyeSpecies species)) return name;
            string timestamp = string.Join("-", parts, 1, 3);
            if (!DateTime.TryParseExact(timestamp, "yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var utc)) return name;
            return $"{species} · {utc.ToLocalTime():MMM d, yyyy HH:mm:ss}";
        }

        void OpenPlayerDesign(string path, string label)
        {
            try
            {
                var saved = JsonUtility.FromJson<SavedDesign>(File.ReadAllText(path));
                if (saved == null || saved.version != 1 || saved.design == null)
                {
                    ShowNotice("This file does not contain a supported eye design.");
                    return;
                }
                SelectDesign(saved.design);
                ShowNotice("Opened " + label);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                ShowNotice("Could not open the design: " + e.Message);
            }
        }
#endif
    }
}
