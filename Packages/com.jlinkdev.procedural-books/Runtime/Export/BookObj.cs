using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace JLink.Books
{
    public static class BookObj
    {
        static string N(float value) => value.ToString("R",CultureInfo.InvariantCulture);

        /// <summary>Writes the current pose together with its material library and diffuse artwork.</summary>
        public static void Export(ProceduralBook book,string path)
        {
            var mesh = BookMeshBake.Capture(book,out var materials);
            try { Export(mesh,materials,path); }
            finally
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(mesh); else UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        public static void Export(Mesh mesh,Material[] materials,string path)
        {
            if (!mesh || materials == null || materials.Length != mesh.subMeshCount)
                throw new ArgumentException("The export needs a mesh with one material per submesh.");
            path = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(path);
            Directory.CreateDirectory(directory);
            string id = Guid.NewGuid().ToString("N").Substring(0,10);
            string library = "Book_"+id;
            string temp = path+"."+id+".tmp";
            var created = new System.Collections.Generic.List<string>();
            try
            {
                var mtl = new StringBuilder();
                for (int i=0;i<materials.Length;i++)
                {
                    var m = materials[i];
                    var c = m ? m.color : Color.white;
                    mtl.AppendLine("newmtl Surface"+i);
                    mtl.AppendLine($"Kd {N(c.r)} {N(c.g)} {N(c.b)}");
                    if (m && m.mainTexture)
                    {
                        string name = library+"_"+i+".png";
                        string texPath = Path.Combine(directory,name);
                        created.Add(texPath);
                        File.WriteAllBytes(texPath,Png(m.mainTexture));
                        var scale = m.mainTextureScale;
                        var offset = m.mainTextureOffset;
                        mtl.AppendLine($"map_Kd -s {N(scale.x)} {N(scale.y)} 1 -o {N(offset.x)} {N(offset.y)} 0 {name}");
                    }
                }
                string materialPath = Path.Combine(directory,library+".mtl");
                created.Add(materialPath);
                File.WriteAllText(materialPath,mtl.ToString(),new UTF8Encoding(false));
                using (var file = new StreamWriter(temp,false,new UTF8Encoding(false)))
                {
                    file.WriteLine("mtllib "+library+".mtl"); file.WriteLine("o Book");
                    foreach (var p in mesh.vertices) file.WriteLine($"v {N(-p.x)} {N(p.y)} {N(p.z)}");
                    foreach (var uv in mesh.uv) file.WriteLine($"vt {N(uv.x)} {N(uv.y)}");
                    foreach (var n in mesh.normals) file.WriteLine($"vn {N(-n.x)} {N(n.y)} {N(n.z)}");
                    for (int i=0;i<mesh.subMeshCount;i++)
                    {
                        file.WriteLine("usemtl Surface"+i);
                        var tri = mesh.GetTriangles(i);
                        for (int j=0;j<tri.Length;j+=3)
                        {
                            int a=tri[j]+1, b=tri[j+2]+1, c=tri[j+1]+1;
                            file.WriteLine($"f {a}/{a}/{a} {b}/{b}/{b} {c}/{c}/{c}");
                        }
                    }
                }
                if (File.Exists(path)) File.Replace(temp,path,null); else File.Move(temp,path);
                created.Clear();
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
                foreach (string file in created) if (File.Exists(file)) File.Delete(file);
            }
        }

        static byte[] Png(Texture source)
        {
            if (source is Texture2D tex && tex.isReadable &&
                (tex.format == TextureFormat.RGBA32 || tex.format == TextureFormat.RGB24)) return tex.EncodeToPNG();
            var rt = RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var old = RenderTexture.active;
            var readable = new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);
            try
            {
                Graphics.Blit(source,rt);
                RenderTexture.active = rt;
                readable.ReadPixels(new Rect(0,0,source.width,source.height),0,0);
                readable.Apply();
                return readable.EncodeToPNG();
            }
            finally
            {
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(rt);
                if (Application.isPlaying) UnityEngine.Object.Destroy(readable); else UnityEngine.Object.DestroyImmediate(readable);
            }
        }
    }
}
