using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public static class EgoOpeningBuilder
{
    const string ScenePath="Assets/Scenes/MainMenu.unity", Art="Assets/EgoOpening/Art/";
    static Color black=new Color32(0,2,5,255), panel=new Color32(6,14,23,245),
        cyan=new Color32(117,208,240,255), ice=new Color32(227,241,252,255), silver=new Color32(141,166,186,255);
    static TMP_FontAsset font;
    static RectTransform R(Transform parent,string name,float x,float y,float w,float h)
    {
        var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
    }
    static Image Block(Transform parent,string name,float x,float y,float w,float h,Color color)
    {
        var i=R(parent,name,x,y,w,h).gameObject.AddComponent<Image>();i.color=color;i.raycastTarget=false;return i;
    }
    static RawImage Pic(Transform parent,string name,float x,float y,float w,float h,Texture texture)
    {
        var i=R(parent,name,x,y,w,h).gameObject.AddComponent<RawImage>();i.texture=texture;i.raycastTarget=false;return i;
    }
    static TMP_Text Label(Transform parent,string name,string s,float x,float y,float w,float h,int size,Color color,bool center=false)
    {
        var t=R(parent,name,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=s;t.fontSize=size;t.color=color;
        t.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;t.raycastTarget=false;return t;
    }
    static Button Click(Transform parent,string name,float x,float y,float w,float h,bool cover=false)
    {
        var i=Block(parent,name,x,y,w,h,Color.white);i.raycastTarget=true;
        var b=i.gameObject.AddComponent<Button>();b.targetGraphic=i;
        var c=b.colors;
        c.normalColor=cover?new Color(1,1,1,0):new Color32(16,55,72,255);
        c.highlightedColor=cover?new Color(.45f,.85f,1,.16f):new Color32(28,83,106,255);
        c.selectedColor=cover?new Color(.45f,.85f,1,.12f):new Color32(28,83,106,255);
        c.pressedColor=cover?new Color(.55f,.91f,1,.28f):new Color32(12,45,62,255);
        c.disabledColor=cover?new Color(1,1,1,0):new Color32(22,31,43,255);
        b.colors=c;if(cover)i.canvasRenderer.SetColor(c.normalColor);return b;
    }
    static Texture2D ImageAsset(string path,bool isPortrait)
    {
        var i=AssetImporter.GetAtPath(path) as TextureImporter;
        if(!i)throw new InvalidOperationException("Missing "+path);
        if(i.mipmapEnabled||i.alphaIsTransparency!=isPortrait||i.maxTextureSize!=2048||i.npotScale!=TextureImporterNPOTScale.None)
        {
            i.mipmapEnabled=false;i.alphaIsTransparency=isPortrait;i.maxTextureSize=2048;
            i.npotScale=TextureImporterNPOTScale.None;i.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    [InitializeOnLoadMethod]
    static void BakeOnFirstImport()
    {
        if(Application.isBatchMode)return;
        EditorApplication.delayCall+=()=>{
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
            if(new FileInfo(ScenePath).Length!=9947)return;
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)return;
            var previous=SceneManager.GetActiveScene();
            try { Bake(); }
            finally
            {
                if(previous.path!=ScenePath && !string.IsNullOrEmpty(previous.path)
                    && !SceneManager.GetActiveScene().isDirty)
                    EditorSceneManager.OpenScene(previous.path);
            }
        };
    }
    [MenuItem("EGO/Opening/Build Main Menu Intro")]
    public static void Bake()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play first.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene=EditorSceneManager.OpenScene(ScenePath);
        if(GameObject.FindAnyObjectByType<EgoOpeningFlow>()||GameObject.FindAnyObjectByType<Canvas>())
            throw new InvalidOperationException("MainMenu already has a UI; leaving it untouched.");
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Game2Typography/Pretendard SDF.asset");
        if(!font)throw new InvalidOperationException("Missing Korean font.");
        var cover=ImageAsset(Art+"Cover_Original.png",false);
        var ego=ImageAsset(Art+"EGO_Original.png",true);
        var commander=ImageAsset(Art+"Resistance_Original.png",true);
        var night=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game4Blackout/Art/City_Off.png");
        if(!night)night=cover;

        var ui=new GameObject("EGO · Opening Flow").AddComponent<EgoOpeningFlow>();
        ui.ego=ego;ui.commander=commander;
        var input=GameObject.FindAnyObjectByType<EventSystem>();
        if(!input)
        {
            var es=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        var root=new GameObject("EGO · Opening Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var letterbox=Block(root.transform,"Letterbox",0,0,0,0,black).rectTransform;
        letterbox.anchorMin=Vector2.zero;letterbox.anchorMax=Vector2.one;letterbox.offsetMin=letterbox.offsetMax=Vector2.zero;
        var layout=R(root.transform,"1920 × 1080",0,0,1920,1080);
        layout.anchorMin=layout.anchorMax=layout.pivot=new Vector2(.5f,.5f);layout.anchoredPosition=Vector2.zero;
        var title=R(layout,"01 · Main Title",0,0,1920,1080);ui.titleScreen=title.gameObject;
        Pic(title,"Original Cover",0,0,1920,1080,cover);
        ui.startButton=Click(title,"START · Real Button",707,677,506,103,true);
        var dialog=R(layout,"02 · Opening Dialogue",0,0,1920,1080);ui.dialogueScreen=dialog.gameObject;
        Pic(dialog,"City Background",0,0,1920,1080,night).color=new Color(.60f,.62f,.70f,1);
        Block(dialog,"Scene Shade",0,0,1920,1080,new Color(.016f,.028f,.046f,.54f));
        Block(dialog,"Top HUD Rule",112,101,1696,2,new Color(.36f,.66f,.76f,.75f));
        Label(dialog,"Console Status","OPENING   /   비인가 수신 채널",112,35,1250,65,28,cyan);
        var back=Click(dialog,"Back to Cover",1515,33,292,53);
        Label(back.transform,"Back Caption","타이틀로",0,0,292,53,24,silver,true);ui.backButton=back;
        ui.portrait=Pic(dialog,"Speaker Portrait (UV Crop)",1164,130,555,700,null);
        var box=Block(dialog,"Dialogue Frame",112,756,1696,254,new Color(.40f,.64f,.75f,.90f)).rectTransform;
        Block(box,"Dialogue Backplate",2,2,1692,250,panel);
        Block(box,"Accent",0,0,6,254,cyan);
        ui.speakerText=Label(box,"Speaker", "EGO",36,14,1200,58,37,cyan);
        ui.dialogueText=Label(box,"Subtitle","",36,78,1605,93,38,ice);
        Block(box,"Dialogue Divider",36,177,1618,2,new Color(.25f,.42f,.51f,.8f));
        ui.countText=Label(box,"Progress","01 / 05",36,190,480,46,25,silver);
        ui.nextButton=Click(box,"Next Line",1372,187,282,52);
        ui.nextText=Label(ui.nextButton.transform,"Next Caption","다음  >",0,0,282,52,25,ice,true);
        ui.lines=new[]{
            new EgoOpeningFlow.Line("EGO",EgoOpeningFlow.Portrait.Ego,"시민 여러분. 네 도시의 모든 결정은 지금부터 EGO가 대리합니다."),
            new EgoOpeningFlow.Line("EGO",EgoOpeningFlow.Portrait.Ego,"판단을 위임하십시오. 오류 없는 내일을 보장합니다."),
            new EgoOpeningFlow.Line("나",EgoOpeningFlow.Portrait.None,"우리가 선택할 수 없다면, 그건 우리 내일이 아니야."),
            new EgoOpeningFlow.Line("저항군 대장",EgoOpeningFlow.Portrait.Commander,"첫 목적지는 기억의 도시다. EGO가 관리하는 기억 기록부터 되찾는다."),
            new EgoOpeningFlow.Line("저항군 대장",EgoOpeningFlow.Portrait.Commander,"단말기에 뜨는 불빛 순서를 기억해. 첫 관문을 열 열쇠다.")
        };
        if(ui.lines.Length<3||!ui.startButton||!ui.ego||!ui.commander)throw new InvalidOperationException("Incomplete intro.");
        ui.Begin();if(!ui.dialogueScreen.activeSelf||!ui.portrait.enabled)throw new InvalidOperationException("Intro not opening.");
        ui.Advance();ui.Advance();if(ui.portrait.enabled||ui.speakerText.text!="나")throw new InvalidOperationException("Player portrait was not hidden.");
        ui.Advance();if(!ui.portrait.enabled||ui.portrait.texture!=commander)throw new InvalidOperationException("Commander not displayed.");
        ui.Advance();if(ui.nextButton.interactable)throw new InvalidOperationException("Unlinked map must not auto-load.");
        ui.ReturnToTitle();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("MainMenu could not be saved.");
        if(!Application.isBatchMode)Selection.activeGameObject=root;
        Debug.Log("EGO OPENING VERIFIED: Cover, START, portrait-free player, commander crop, five lines and unlinked city map.");
    }
}