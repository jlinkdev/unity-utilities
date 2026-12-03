using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JLink.Books
{
    /// <summary>Durable recipe slot. Unity instance IDs in JsonUtility are valid for one process only.</summary>
    public static class BookShelfSlot
    {
        [Serializable] sealed class Slot
        {
            public int version = 1;
            public BookRecipe recipe;
            public List<Link> links = new List<Link>();
        }
        [Serializable] sealed class Link
        {
            public string field, catalog, guid;
            public long fileId;
        }

        static void Visit(object owner,string path,Action<string,object,FieldInfo> visit)
        {
            if (owner == null) return;
            foreach (var field in owner.GetType().GetFields(BindingFlags.Public|BindingFlags.Instance))
            {
                string key=path+"."+field.Name;
                if (typeof(Object).IsAssignableFrom(field.FieldType)) { visit(key,owner,field); continue; }
                var value=field.GetValue(owner);
                if (value is IList list)
                {
                    for (int i=0;i<list.Count;i++)
                        if (list[i]?.GetType().Namespace==typeof(BookRecipe).Namespace) Visit(list[i],key+"["+i+"]",visit);
                }
                else if (value != null && field.FieldType.IsClass && field.FieldType.Namespace==typeof(BookRecipe).Namespace)
                    Visit(value,key,visit);
            }
        }

        static Dictionary<string,Object> Catalog(BookRecipe source,Texture2D[] artwork)
        {
            var result=new Dictionary<string,Object>();
            if (artwork!=null)
                for(int i=0;i<artwork.Length;i++)
                    if (artwork[i]) result["library/"+i+"/"+artwork[i].name]=artwork[i];
            foreach(BookFamily family in Enum.GetValues(typeof(BookFamily)))
            {
                var preset=BookRecipe.Preset(family);
                Visit(preset,"preset/"+family,(key,owner,field)=>{
                    if(field.GetValue(owner) is Object asset && asset) result[key+"/"+asset.name]=asset;
                });
            }
            Visit(source,"start",(key,owner,field)=>{
                if (field.GetValue(owner) is Object asset && asset) result[key+"/"+asset.name]=asset;
            });
            return result;
        }

        public static string Pack(BookRecipe recipe,BookRecipe startingRecipe,Texture2D[] artwork)
        {
            var slot=new Slot { recipe=recipe };
            var catalog=Catalog(startingRecipe,artwork);
            Visit(recipe,"recipe",(key,owner,field)=>{
                if (!(field.GetValue(owner) is Object asset) || !asset) return;
                var link=new Link { field=key };
                foreach (var item in catalog) if (item.Value==asset) { link.catalog=item.Key; break; }
#if UNITY_EDITOR
                if (UnityEditor.AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset,out string guid,out long id))
                { link.guid=guid; link.fileId=id; }
#endif
                if (string.IsNullOrEmpty(link.catalog) && string.IsNullOrEmpty(link.guid))
                    throw new InvalidOperationException("Assign "+asset.name+" to the starting design or artwork library to keep it on this device.");
                slot.links.Add(link);
            });
            return JsonUtility.ToJson(slot);
        }

        public static BookRecipe Unpack(string json,BookRecipe startingRecipe,Texture2D[] artwork)
        {
            var slot=JsonUtility.FromJson<Slot>(json);
            if (slot==null || slot.version!=1 || slot.recipe==null || slot.links==null) throw new ArgumentException("Invalid book design.");
            var catalog=Catalog(startingRecipe,artwork);
            var fields=new Dictionary<string,Link>();
            foreach (var link in slot.links)
                if (link!=null && !string.IsNullOrEmpty(link.field)) fields[link.field]=link;
            Visit(slot.recipe,"recipe",(key,owner,field)=>{
                Object value=null;
                if(fields.TryGetValue(key,out var link))
                {
#if UNITY_EDITOR
                    if(!string.IsNullOrEmpty(link.guid))
                    {
                        string path=UnityEditor.AssetDatabase.GUIDToAssetPath(link.guid);
                        if(!string.IsNullOrEmpty(path))
                            foreach(var asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
                                if (asset && UnityEditor.AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset,out string _,out long id) && id==link.fileId)
                                { value=asset; break; }
                    }
#endif
                    if (!value && !string.IsNullOrEmpty(link.catalog)) catalog.TryGetValue(link.catalog,out value);
                    if (!value || !field.FieldType.IsInstanceOfType(value)) throw new ArgumentException("The saved artwork or material for "+key+" is unavailable.");
                }
                field.SetValue(owner,value);
            });
            return slot.recipe;
        }
    }
}
