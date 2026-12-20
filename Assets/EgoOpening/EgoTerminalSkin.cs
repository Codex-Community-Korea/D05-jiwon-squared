using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class EgoTerminalSkin
{
    public static readonly Color Steel=new Color32(142,171,177,255);
    public static readonly Color Copper=new Color32(203,131,88,255);
    public static readonly Color Warning=new Color32(237,105,81,255);
    static Texture2D worn, precise;

    // Cached two-tone edge art; fully transparent through the reading area.
    static Texture2D EdgeTexture(bool clean)
    {
        if(clean&&precise)return precise;
        if(!clean&&worn)return worn;
        const int w=512,h=256;
        var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){name=clean?"EGO terminal rails":"Oxidized terminal frame",
            filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
        var px=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            int dx=Mathf.Min(x,w-1-x),dy=Mathf.Min(y,h-1-y);
            if(dx>12&&dy>9)continue;
            uint n=unchecked((uint)(x*73856093)^(uint)(y*19349663)^1877u);
            n=unchecked((n^(n>>13))*1274126177u);
            int grain=(int)((n^(n>>16))&255);
            bool joints=(dx<3&&dy<24)||(dy<3&&dx<37);
            bool machining=(dx==4||dy==4)&&(clean||grain>95);
            bool scar=!clean&&((dy<7&&((x+7*y)%41<9)&&grain>105)||(dx<7&&((y+5*x)%23<5)&&grain>120));
            int metal=170+grain%78;
            if(joints||machining)px[y*w+x]=new Color32((byte)metal,(byte)metal,(byte)metal,(byte)(joints?225:clean?162:125));
            else if(scar)px[y*w+x]=new Color32(233,172,115,(byte)(45+grain%105));
            else if(!clean&&(dx<3||dy<3)&&grain>180)px[y*w+x]=new Color32(101,75,68,(byte)(70+grain%90));
        }
        texture.SetPixels32(px);texture.Apply(false,true);
        if(clean)precise=texture;else worn=texture;
        return texture;
    }

    public static RawImage Edge(RectTransform parent,Color accent,bool clean=false,float opacity=.84f)
    {
        if(!parent)return null;
        var existing=parent.Find("EGO terminal finish");
        if(existing)return existing.GetComponent<RawImage>();
        var rt=(RectTransform)new GameObject("EGO terminal finish",typeof(RectTransform)).transform;
        rt.SetParent(parent,false);
        rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
        var img=rt.gameObject.AddComponent<RawImage>();
        img.raycastTarget=false;
        img.texture=EdgeTexture(clean);
        Tint(img,accent,opacity);
        return img;
    }
    public static void Tint(RawImage image,Color accent,float opacity=.84f)
    {
        if(image){accent.a=opacity;image.color=accent;}
    }
    public static void Surface(RawImage image,bool clean)
    {
        if(image)image.texture=EdgeTexture(clean);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=DecorateGame;SceneManager.sceneLoaded+=DecorateGame;}

    static Transform Find(Scene scene,string name)
    {
        foreach(var root in scene.GetRootGameObjects())
            foreach(var item in root.GetComponentsInChildren<Transform>(true))
                if(item.name==name)return item;
        return null;
    }
    static void Named(Scene scene,Color tint,float opacity,params string[] names)
    {
        foreach(var label in names)
            if(Find(scene,label) is RectTransform panel)Edge(panel,tint,false,opacity);
    }
    static void GroupPanel(Scene scene,string group,Color tint)
    {
        var root=Find(scene,group);
        if(!root)return;
        for(int i=0;i<root.childCount;i++)
            if(root.GetChild(i).name=="Panel" && root.GetChild(i) is RectTransform panel)
            {Edge(panel,tint,false,.74f);return;}
    }

    static void DecorateGame(Scene scene,LoadSceneMode mode)
    {
        if(mode!=LoadSceneMode.Single)return;
        switch(scene.name)
        {
            case "Game1_memory":
                Named(scene,Steel,.60f,"SharedInputConsole","SharedResultConsole","Game1RoundDisplay");
                Named(scene,Copper,.62f,"StartButton","RetryButton","Game1TitlePlate");
                break;
            case "Game2_codebreaker":
                Named(scene,Steel,.55f,"InputPanel","LogPanel");
                Named(scene,Copper,.54f,"DeleteButton","SubmitButton");
                break;
            case "Game3_midnight":
                GroupPanel(scene,"01 Header",Copper);
                GroupPanel(scene,"04 Commands",Copper);
                var controls=Find(scene,"06 Buttons");
                if(controls)
                    foreach(var button in controls.GetComponentsInChildren<Button>(true))
                        Edge(button.transform as RectTransform,Steel,false,.67f);
                break;
            case "Game4_blackout":
                Named(scene,Copper,.62f,"01 · Header","02 · City skyline","03 · EGO transmission","Mission report","Mission briefing");
                Named(scene,Steel,.62f,"Circuit A","Circuit B","System warnings","06 · Charge, Battery & Transmit","Hospital","Shelter","Tower");
                break;
        }
    }
}

// Non-interactive polygon: darkens only the land of a sealed district.
public sealed class EgoDistrictVeil:MaskableGraphic
{
    Vector2[] polygon;
    public void Configure(Vector2[] points,Color tint)
    {polygon=points;color=tint;raycastTarget=false;SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();if(polygon==null||polygon.Length<3)return;
        var live=new System.Collections.Generic.List<int>(polygon.Length);
        float area=0;
        for(int i=0;i<polygon.Length;i++)
        {
            var a=polygon[i];var b=polygon[(i+1)%polygon.Length];
            area+=(a.x*b.y-b.x*a.y);
            vh.AddVert(new Vector3(a.x,-a.y,0),color,Vector2.zero);
            live.Add(i);
        }
        float dir=area>=0?1f:-1f;
        float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
        while(live.Count>2)
        {
            bool found=false;
            for(int i=0;i<live.Count;i++)
            {
                int p=live[(i+live.Count-1)%live.Count],q=live[i],r=live[(i+1)%live.Count];
                var a=polygon[p];var b=polygon[q];var c=polygon[r];
                if(Cross(a,b,c)*dir<.001f)continue;
                bool blocked=false;
                for(int j=0;j<live.Count;j++)
                {
                    int k=live[j];if(k==p||k==q||k==r)continue;var t=polygon[k];
                    if(Cross(a,b,t)*dir>=0&&Cross(b,c,t)*dir>=0&&Cross(c,a,t)*dir>=0){blocked=true;break;}
                }
                if(blocked)continue;
                if(dir>0)vh.AddTriangle(p,q,r);else vh.AddTriangle(r,q,p);
                live.RemoveAt(i);found=true;break;
            }
            if(!found)break;
        }
    }
}
