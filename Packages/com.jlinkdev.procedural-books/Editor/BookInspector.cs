using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JLink.Books.Editor
{
    [InitializeOnLoad, CustomEditor(typeof(ProceduralBook))]
    public sealed class BookInspector : UnityEditor.Editor
    {
        BookDesign source;
        float previewTime;
        float startPosition, endPosition, startOpen;
        int action;
        double lastTime;
        bool playing;
        bool changedPose;

        static BookInspector()
        {
            BookWorkshop.SaveDesignRequested += SaveDesign;
            BookWorkshop.SaveMeshRequested += SaveMesh;
            BookWorkshop.SavePrefabRequested += SavePrefab;
        }

        [MenuItem("GameObject/JLink/Procedural Book",false,10)]
        static void Create(MenuCommand command)
        {
            var go = new GameObject("Procedural book");
            GameObjectUtility.SetParentAndAlign(go,command.context as GameObject);
            go.AddComponent<ProceduralBook>();
            Undo.RegisterCreatedObjectUndo(go,"Create procedural book");
            Selection.activeGameObject = go;
        }

        void OnEnable() { EditorApplication.update += Advance; Undo.undoRedoPerformed += AfterUndo; }
        void OnDisable()
        {
            EditorApplication.update -= Advance;
            Undo.undoRedoPerformed -= AfterUndo;
            if (changedPose && !Application.isPlaying && target is ProceduralBook book && book)
                book.PreviewPose(book.recipe.initialOpenness,book.recipe.initialPosition);
        }

        void AfterUndo() { if (target is ProceduralBook book && book) book.Rebuild(); }

        public override void OnInspectorGUI()
        {
            var book = (ProceduralBook)target;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Starting book"))
                {
                    var menu = new GenericMenu();
                    foreach (BookFamily family in Enum.GetValues(typeof(BookFamily)))
                        menu.AddItem(new GUIContent(ObjectNames.NicifyVariableName(family.ToString())),family==book.recipe.family,
                            () => Change(book,() => book.recipe = BookRecipe.Preset(family)));
                    menu.ShowAsContext();
                }
                if (GUILayout.Button("Cover tooling"))
                {
                    var menu = new GenericMenu();
                    foreach (BookCoverStyle style in Enum.GetValues(typeof(BookCoverStyle)))
                        menu.AddItem(new GUIContent(ObjectNames.NicifyVariableName(style.ToString())),style==book.recipe.cover?.style,
                            () => Change(book,() => book.recipe.cover = BookCoverDesign.Preset(style)));
                    menu.ShowAsContext();
                }
            }
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject,"m_Script");
            if (serializedObject.ApplyModifiedProperties()) { playing=false; book.Rebuild(); }
            source = (BookDesign)EditorGUILayout.ObjectField("Saved design",source,typeof(BookDesign),false);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!source))
                    if (GUILayout.Button("Load design")) Change(book,() => book.recipe = source.recipe.Copy());
                if (GUILayout.Button("Save design")) SaveDesign(book);
            }
            if (book.recipe.output == BookOutput.Interactive && !Application.isPlaying) DrawPreview(book);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Bake mesh")) SaveMesh(book);
                if (GUILayout.Button("Bake static prefab")) SavePrefab(book);
                if (GUILayout.Button("Export OBJ"))
                {
                    string path = EditorUtility.SaveFilePanel("Export book pose",Application.dataPath,book.name,"obj");
                    if (!string.IsNullOrEmpty(path)) { BookObj.Export(book,path); AssetDatabase.Refresh(); }
                }
            }
            if (GUILayout.Button("Export paintable OBJ"))
            {
                string path = EditorUtility.SaveFilePanel("Export unique paint atlas",Application.dataPath,book.name+" Paint","obj");
                if (!string.IsNullOrEmpty(path)) ExportPaintable(book,path);
            }
        }

        public static void ExportPaintable(ProceduralBook book,string path)
        {
            var mesh=BookMeshBake.Capture(book,out var slots);
            Material paint=null;
            Texture2D atlas=null;
            try
            {
                Unwrapping.GenerateSecondaryUVSet(mesh);
                atlas=BookPaintAtlas.Transfer(mesh,slots);
                var triangles=mesh.triangles;
                mesh.subMeshCount=1;
                mesh.SetTriangles(triangles,0);
                mesh.uv=mesh.uv2;
                paint=BookMaterials.Create("Book paint",Color.white);
                paint.mainTexture=atlas;
                BookObj.Export(mesh,new[]{paint},path);
            }
            finally { DestroyImmediate(mesh); DestroyImmediate(paint); DestroyImmediate(atlas); }
        }

        void DrawPreview(ProceduralBook book)
        {
            EditorGUILayout.LabelField("Motion preview",EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Open")) StartPreview(book,1);
                if (GUILayout.Button("Close")) StartPreview(book,2);
                if (GUILayout.Button("Previous")) StartPreview(book,3);
                if (GUILayout.Button("Next")) StartPreview(book,4);
                if (GUILayout.Button("Thumb")) StartPreview(book,5);
            }
            if (action == 0) return;
            EditorGUI.BeginChangeCheck();
            float time = EditorGUILayout.Slider("Preview time",previewTime,0,Duration(book));
            if (EditorGUI.EndChangeCheck()) { playing = false; Seek(book,time); }
            if (GUILayout.Button(playing ? "Pause" : "Replay")) { playing = !playing; if (playing) Seek(book,0); lastTime = EditorApplication.timeSinceStartup; }
        }

        void StartPreview(ProceduralBook book,int requested)
        {
            if (book.Motion == null) return;
            action=requested; changedPose=true; playing=true;
            startPosition=book.Motion.Position; startOpen=book.Motion.Openness;
            float step = 1f/book.recipe.leafCount;
            endPosition = action==5 ? (startPosition<.5f ? 1 : 0) : Mathf.Clamp01(startPosition+(action==4?step:-step));
            lastTime=EditorApplication.timeSinceStartup;
            Seek(book,0);
        }
        float Duration(ProceduralBook b) => action<3 ? b.recipe.coverDuration : b.recipe.pageDuration*(action==5?1+4*b.recipe.thumbStagger:1);
        void Seek(ProceduralBook b,float time)
        {
            previewTime=time;
            b.PreviewPose(action<3?startOpen:1,startPosition);
            if (action==1) b.Open(); else if (action==2) b.Close(); else b.TurnTo(endPosition,action==5?5:1);
            b.Tick(time);
            SceneView.RepaintAll();
        }
        void Advance()
        {
            if (!playing || Application.isPlaying || !(target is ProceduralBook b) || !b) return;
            double now=EditorApplication.timeSinceStartup;
            float dt=(float)(now-lastTime);
            lastTime=now;
            previewTime=Mathf.Min(previewTime+dt,Duration(b));
            b.Tick(dt);
            playing=previewTime<Duration(b);
            Repaint(); SceneView.RepaintAll();
        }

        void OnSceneGUI()
        {
            var book = (ProceduralBook)target;
            var r = book.recipe;
            if (r == null) return;
            bool top = r.hinge == BookHinge.Top;
            float w=top?r.pageHeight:r.pageWidth, h=top?r.pageWidth:r.pageHeight;
            using (new Handles.DrawingScope(new Color(.99f,.71f,.33f),book.transform.localToWorldMatrix))
            {
                Slider(book,"Trim width",new Vector3(-w,h*.5f,0),Vector3.left,d => { if(top) r.pageHeight += d; else r.pageWidth += d; });
                Slider(book,"Trim height",new Vector3(-w*.5f,h,0),Vector3.up,d => { if(top) r.pageWidth += d; else r.pageHeight += d; });
                Slider(book,"Page block",new Vector3(-w*.8f,h*.7f,r.PaperThickness),Vector3.forward,d =>
                { if(r.useLeafThickness) r.leafThickness += d/r.leafCount; else r.paperThickness += d; });
            }
        }

        static void Slider(ProceduralBook b,string label,Vector3 point,Vector3 axis,Action<float> adjust)
        {
            var p = b.ProjectDesignPoint(point);
            var offset = b.ProjectDesignPoint(point+axis)-p;
            Handles.Label(p,label);
            float size = HandleUtility.GetHandleSize(b.transform.TransformPoint(p))*.045f;
            EditorGUI.BeginChangeCheck();
            var moved = Handles.Slider(p,offset.normalized,size,Handles.DotHandleCap,0);
            if (EditorGUI.EndChangeCheck()) Change(b,() => adjust(Vector3.Dot(moved-p,offset)/offset.sqrMagnitude));
        }

        static void Change(ProceduralBook book,Action change)
        {
            Undo.RecordObject(book,"Edit book"); change(); book.Rebuild();
            EditorUtility.SetDirty(book); PrefabUtility.RecordPrefabInstancePropertyModifications(book);
        }

        static void SaveDesign(ProceduralBook book)
        {
            string path=EditorUtility.SaveFilePanelInProject("Save book design",book.name,"asset","Choose a book design asset.");
            if (string.IsNullOrEmpty(path)) return;
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (asset && !(asset is BookDesign)) throw new InvalidOperationException("Choose a Book Design or a new filename.");
            var design = asset as BookDesign;
            if (!design) design=CreateInstance<BookDesign>();
            else Undo.RecordObject(design,"Save book design");
            design.recipe=book.recipe.Copy();
            if (!asset) AssetDatabase.CreateAsset(design,path);
            EditorUtility.SetDirty(design); AssetDatabase.SaveAssets();
        }

        static void SaveMesh(ProceduralBook book)
        {
            string path=EditorUtility.SaveFilePanelInProject("Bake mesh and artwork",book.name,"asset","Choose a folder for a new mesh.");
            if (string.IsNullOrEmpty(path)) return;
            Bake(book,AssetDatabase.GenerateUniqueAssetPath(path),out _);
        }

        static void SavePrefab(ProceduralBook book)
        {
            string path=EditorUtility.SaveFilePanelInProject("Bake shelf prefab",book.name,"prefab","Save this pose with its materials and textures.");
            if (string.IsNullOrEmpty(path)) return;
            path=AssetDatabase.GenerateUniqueAssetPath(path);
            string meshPath=AssetDatabase.GenerateUniqueAssetPath(Path.ChangeExtension(path,"asset"));
            var mesh=Bake(book,meshPath,out var slots);
            var go=new GameObject(book.name);
            try
            {
                go.AddComponent<MeshFilter>().sharedMesh=mesh; go.AddComponent<MeshRenderer>().sharedMaterials=slots;
                if (book.recipe.addCollider) { var collider=go.AddComponent<BoxCollider>(); collider.center=mesh.bounds.center; collider.size=mesh.bounds.size; }
                PrefabUtility.SaveAsPrefabAsset(go,path);
            }
            finally { DestroyImmediate(go); }
        }

        public static Mesh Bake(ProceduralBook book,string path,out Material[] slots)
        {
            if (AssetDatabase.LoadMainAssetAtPath(path)) throw new IOException("The bake destination already exists.");
            var mesh=BookMeshBake.Capture(book,out slots);
            Unwrapping.GenerateSecondaryUVSet(mesh);
            AssetDatabase.CreateAsset(mesh,path);
            var textures=new Dictionary<Texture,Texture>();
            try
            {
                for (int i=0;i<slots.Length;i++)
                {
                    var m=slots[i];
                    if (!m || AssetDatabase.Contains(m)) continue;
                    var clone=new Material(m) { name=m.name, hideFlags=HideFlags.None };
                    AssetDatabase.AddObjectToAsset(clone,path);
                    foreach (var key in clone.GetTexturePropertyNames())
                    {
                        Texture source=clone.GetTexture(key);
                        if (!source || AssetDatabase.Contains(source)) continue;
                        if (!textures.TryGetValue(source,out var baked))
                        {
                            baked=Instantiate(source); baked.hideFlags=HideFlags.None; baked.name=source.name;
                            AssetDatabase.AddObjectToAsset(baked,path); textures.Add(source,baked);
                        }
                        clone.SetTexture(key,baked);
                    }
                    slots[i]=clone; EditorUtility.SetDirty(clone);
                }
                AssetDatabase.SaveAssets();
                return mesh;
            }
            catch { AssetDatabase.DeleteAsset(path); throw; }
        }
    }
}
