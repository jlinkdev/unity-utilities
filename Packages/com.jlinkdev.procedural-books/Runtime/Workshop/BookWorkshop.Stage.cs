using UnityEngine;
using UnityEngine.Rendering;

namespace JLink.Books
{
    public sealed partial class BookWorkshop
    {
        [SerializeField] GameObject studioPlinth, studioGrid;
        GameObject plinth, floor;
        Material plinthFinish, floorFinish;
        Texture2D floorTile;
        bool initializedStage;
        float groundHeight;

        void BuildStage()
        {
            initializedStage=true;
            plinth=studioPlinth ? Instantiate(studioPlinth,transform,false) : GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plinth.name="Binding turntable"; plinth.transform.SetParent(transform,false);
            plinth.hideFlags=HideFlags.DontSave;
            var baseCollider=plinth.GetComponent<Collider>();
            if (baseCollider) baseCollider.enabled=false;
            bool builtin=GraphicsSettings.currentRenderPipeline==null;
            if (builtin || !studioPlinth)
            {
                plinthFinish=BookMaterials.Create("Turntable slate",new Color(.31f,.35f,.37f));
                if (plinthFinish.HasProperty("_Glossiness")) plinthFinish.SetFloat("_Glossiness",.31f);
                foreach (var renderer in plinth.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial=plinthFinish;
            }
            // Keep the package's shared grid in SRP and provide a lit studio floor in built-in projects.
            if (builtin || !studioGrid)
            {
                floor=GameObject.CreatePrimitive(PrimitiveType.Plane);
                floor.name="Studio floor"; floor.hideFlags=HideFlags.DontSave;
                floor.GetComponent<Collider>().enabled=false;
                floor.transform.SetParent(transform,false);
                floor.transform.localScale=new Vector3(.8f,1,.8f);
                floorFinish=BookMaterials.Create("Studio floor",Color.white);
                floorTile=StudioTile();
                floorFinish.mainTexture=floorTile;
                floorFinish.mainTextureScale=new Vector2(100,100);
                if (floorFinish.HasProperty("_Glossiness")) floorFinish.SetFloat("_Glossiness",.12f);
                floor.GetComponent<Renderer>().sharedMaterial=floorFinish;
                view.clearFlags=CameraClearFlags.SolidColor;
                view.backgroundColor=new Color(.17f,.205f,.235f);
            }
            else
            {
                floor=Instantiate(studioGrid,transform,false);
                floor.name="Studio grid"; floor.hideFlags=HideFlags.DontSave;
                floor.transform.localScale=new Vector3(7,1,7);
            }
        }

        static Texture2D StudioTile()
        {
            const int size=64;
            var pixels=new Color32[size*size];
            var fill=new Color(.29f,.33f,.355f);
            var line=new Color(.40f,.44f,.45f);
            for (int y=0;y<size;y++)
                for (int x=0;x<size;x++)
                {
                    float width=Mathf.Min(x,y,size-1-x,size-1-y);
                    float coverage=1-Mathf.Clamp01(width);
                    float grain=Mathf.PerlinNoise(x*.43f,y*.43f)*.016f;
                    pixels[y*size+x]=Color.Lerp(fill,line,coverage*.55f)+new Color(grain,grain,grain,0);
                }
            var tile=new Texture2D(size,size,TextureFormat.RGB24,true) {name="Slate grid",hideFlags=HideFlags.DontSave,anisoLevel=8};
            tile.SetPixels32(pixels);tile.Apply(true,true);return tile;
        }

        void FitStage(Bounds bounds,bool onShelf)
        {
            if(!initializedStage || !plinth) return;
            float diameter=onShelf ? Mathf.Max(bounds.size.x,bounds.size.z)*1.5f :
                Mathf.Max(R.pageWidth*2.60f,bounds.size.z*1.35f,bounds.size.x*1.3f);
            float halfHeight=Mathf.Clamp(diameter*.026f,.003f,.035f);
            float surface=bounds.min.y-.001f;
            if (!onShelf && R.placement==BookPlacement.MusicRest) surface=Book.transform.position.y-R.coverOverhang;
            plinth.transform.position=new Vector3(bounds.center.x,surface-halfHeight,bounds.center.z);
            plinth.transform.localScale=new Vector3(diameter,halfHeight,diameter);
            groundHeight=surface-2*halfHeight;
            if(floor) floor.transform.position=new Vector3(bounds.center.x,groundHeight-.0004f,bounds.center.z);
        }

        void ReleaseStage()
        {
            if (plinth) { plinth.SetActive(false); Destroy(plinth); }
            if (floor) { floor.SetActive(false); Destroy(floor); }
            if (plinthFinish) Destroy(plinthFinish);
            if (floorFinish) Destroy(floorFinish);
            if (floorTile) Destroy(floorTile);
            initializedStage=false;
        }
    }
}
