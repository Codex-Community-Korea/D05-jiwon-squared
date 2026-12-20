using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static BlackoutSimulation;

public static class BlackoutSceneBuilder
{
    const string ScenePath="Assets/Scenes/Game4_blackout.unity";
    const string ArtPath="Assets/Game4Blackout/Art/";
    static Color amber=new Color32(249,199,121,255), mint=new Color32(112,239,196,255),
        white=new Color32(221,231,229,255), soft=new Color32(149,174,171,255), red=new Color32(255,116,99,255),
        dark=new Color32(10,18,20,247), inset=new Color32(22,34,36,252), line=new Color32(62,93,91,255),
        ink=new Color32(16,22,20,255);
    static TMP_FontAsset body, display;
    static Sprite fillSprite;
    static RectTransform Place(Transform parent,string name,float x,float y,float w,float h)
    {
        var obj=new GameObject(name,typeof(RectTransform));
        var r=(RectTransform)obj.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(0,1);
        r.pivot=new Vector2(0,1);r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,-y);return r;
    }
    static Image Block(Transform parent,string name,float x,float y,float w,float h,Color color)
    {
        var i=Place(parent,name,x,y,w,h).gameObject.AddComponent<Image>();i.color=color;i.raycastTarget=false;return i;
    }
    static RawImage Raw(Transform parent,string name,float x,float y,float w,float h,Texture2D texture)
    {
        var i=Place(parent,name,x,y,w,h).gameObject.AddComponent<RawImage>();i.texture=texture;i.raycastTarget=false;return i;
    }
    static TMP_Text Words(Transform parent,string name,string value,float x,float y,float w,float h,int size,Color color,bool centered=false,bool title=false)
    {
        var text=Place(parent,name,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        text.font=title?display:body;text.fontSize=size;text.text=value;text.color=color;text.raycastTarget=false;
        text.alignment=centered?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode=TextWrappingModes.Normal;return text;
    }
    static Button Key(Transform parent,string name,string caption,float x,float y,float w,float h,Color bg,Color fg,out TMP_Text text)
    {
        var i=Block(parent,name,x,y,w,h,bg);i.raycastTarget=true;
        var b=i.gameObject.AddComponent<Button>();b.targetGraphic=i;b.transition=Selectable.Transition.ColorTint;
        var tint=b.colors;tint.highlightedColor=new Color(.88f,1,1,1);tint.pressedColor=new Color(.67f,.83f,.82f,1);
        tint.disabledColor=new Color(.53f,.62f,.63f,1);b.colors=tint;b.navigation=new Navigation{mode=Navigation.Mode.None};
        text=Words(i.transform,"Label",caption,5,0,w-10,h,26,fg,true);return b;
    }
    static Image Meter(Transform parent,string name,float x,float y,float w,float h)
    {
        var track=Block(parent,name,x,y,w,h,new Color32(40,55,55,255));
        var fill=Block(track.transform,"Fill",0,0,w,h,mint);fill.sprite=fillSprite;fill.type=Image.Type.Filled;
        fill.fillMethod=Image.FillMethod.Horizontal;fill.fillAmount=0;return fill;
    }
    static RectTransform Plate(Transform parent,string name,float x,float y,float w,float h,Color border)
    {
        var p=Block(parent,name,x,y,w,h,border).rectTransform;
        Block(p,"Panel inset",2,2,w-4,h-4,dark);return p;
    }
    static Texture2D Art(string name)
    {
        string path=ArtPath+name+".png";
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;
        if(importer==null)throw new Exception("Missing "+path);
        bool hasAlpha=name.Contains("Hospital")||name.Contains("Shelter")||name.Contains("Tower");
        if(importer.mipmapEnabled||importer.alphaIsTransparency!=hasAlpha||importer.maxTextureSize!=2048)
        {
            importer.mipmapEnabled=false;importer.alphaIsTransparency=hasAlpha;importer.maxTextureSize=2048;importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    [MenuItem("EGO/Game4/Open BLACKOUT")]
    public static void Open(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);}
    [MenuItem("EGO/Game4/Build BLACKOUT Scene")]
    public static void Bake()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Exit Play before building.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        if(GameObject.FindAnyObjectByType<BlackoutController>())throw new Exception("BLACKOUT is already baked; existing Hierarchy left untouched.");
        body=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Game2Typography/Pretendard SDF.asset");
        display=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Game1Terminal/Galmuri11 SDF.asset");
        fillSprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if(!body||!display||!fillSprite)throw new Exception("Missing UI font or fill sprite.");
        var logicObject=new GameObject("BLACKOUT · Controller");
        var ui=logicObject.AddComponent<BlackoutController>();
        var es=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        var canvasGo=new GameObject("BLACKOUT · Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var canvas=canvasGo.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=canvasGo.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var layout=Place(canvas.transform,"1920 × 1080",0,0,1920,1080);
        layout.anchorMin=layout.anchorMax=layout.pivot=new Vector2(.5f,.5f);layout.anchoredPosition=Vector2.zero;
        var backdrop=Block(canvas.transform,"Letterbox",0,0,0,0,new Color32(2,5,7,255)).rectTransform;
        backdrop.anchorMin=Vector2.zero;backdrop.anchorMax=Vector2.one;backdrop.offsetMin=backdrop.offsetMax=Vector2.zero;
        backdrop.SetAsFirstSibling();
        Raw(layout,"00 · Metal console",0,0,1920,1080,Art("Panel"));
        var header=Place(layout,"01 · Header",102,25,1716,90);
        Words(header,"Sector","04   /   연결의 도시",2,5,450,31,25,soft);
        Words(header,"Title","BLACKOUT",0,30,770,63,60,amber,false,true);
        Words(header,"System ID","EMERGENCY GRID   /   MUNICIPAL CONTROL",720,34,520,46,23,soft);
        Words(header,"Countdown label","발전기 정지까지",1330,21,224,48,28,white);
        ui.clock=Words(header,"Countdown",ClockText(Limit),1520,9,190,72,54,mint,true,true);

        var skyline=Plate(layout,"02 · City skyline",102,128,1716,260,line);
        var image=Raw(skyline,"City · Blackout",3,3,1710,254,Art("City_Off"));image.uvRect=new Rect(0,.15f,1,.56f);
        var viewport=Place(skyline,"Restoration area",3,3,1710,254);
        ui.cityRestored=Raw(viewport,"City · Lights restored",0,0,0,254,Art("City_On"));
        ui.cityRestored.uvRect=new Rect(0,.15f,0,.56f);
        ui.signalNoise=Raw(skyline,"Signal interference",3,3,1710,254,null);ui.signalNoise.color=new Color(1,.25f,.16f,0);
        Block(skyline,"Feed label background",18,15,257,42,new Color32(3,12,13,220));
        Words(skyline,"Feed label","LIVE  /  도시 감시 영상",33,15,236,42,22,mint);

        var ticker=Plate(layout,"03 · EGO transmission",102,402,1716,60,new Color32(99,56,48,255));
        Block(ticker,"Alert edge",0,0,6,60,red);
        ui.ego=Words(ticker,"EGO dialogue","EGO  /  주 전력망 차단 완료.",20,0,1665,60,27,new Color32(255,162,144,255));
        string[] title={"중앙 병원","시민 대피소","방송탑"};string[] assets={"Hospital","Shelter","Tower"};
        var facilities=Place(layout,"04 · Facility Controls",102,478,1716,214);
        for(int i=0;i<3;i++){
            var panel=Plate(facilities,assets[i],i*578,0,560,214,line);
            ui.poweredArt[i]=Art(assets[i]+"_On");ui.darkArt[i]=Art(assets[i]+"_Off");
            ui.facilityIcon[i]=Raw(panel,"Facility illustration",384,3,158,145,ui.poweredArt[i]);
            Words(panel,"Facility label",title[i],24,12,340,49,36,white);
            ui.facility[i]=Words(panel,"Power & routing","대기",25,60,350,39,25,mint);
            if(i==Shelter){
                ui.safety=Words(panel,"Shelter safety","대피소 안전도  100%",25,99,340,32,22,mint);
                ui.safetyFill=Meter(panel,"Safety meter",25,135,298,7);ui.safetyFill.fillAmount=1;
            }else Words(panel,"Mission role",i==Hospital?"전력 차단 시 작전 종료":"충전 완료 후 3초간 송출",25,112,351,32,22,soft);
            for(int j=0;j<3;j++){
                string caption=j==0?"A 회선":j==1?"B 회선":"OFF";
                bool selected=(i==Tower?B:A)==j;
                ui.routes[i*3+j]=Key(panel,"Route "+caption,caption,23+j*175,155,163,45,selected?mint:inset,selected?ink:white,out _);
            }
        }
        var circuits=Place(layout,"05 · Circuits and Warning",102,706,1716,150);
        for(int i=0;i<2;i++){
            var circuit=Plate(circuits,i==A?"Circuit A":"Circuit B",i*865,0,851,82,line);
            ui.load[i]=Words(circuit,"Load and capacity",i==A?"회선 A    60 / 70 kW":"회선 B    35 / 60 kW",21,5,810,47,27,white);
            ui.circuitFill[i]=Meter(circuit,"Load meter",23,57,804,9);
        }
        var alert=Plate(circuits,"System warnings",0,95,1716,55,line);
        ui.notice=Words(alert,"Warnings","병원 전력을 유지하면서 방송탑을 충전하세요.",21,0,1665,55,25,amber);
        var bottom=Plate(layout,"06 · Charge, Battery & Transmit",102,871,1716,124,line);
        ui.charge=Words(bottom,"Tower charge","방송탑 충전  0%",23,17,610,48,31,mint);
        ui.chargeFill=Meter(bottom,"Charge meter",24,78,573,12);
        ui.battery=Key(bottom,"Emergency battery","비상 배터리 ×1  /  +30 kW",625,27,444,68,inset,white,out ui.batteryLabel);
        ui.send=Key(bottom,"Hold to transmit","제어권 반환 신호  /  대기",1103,27,589,68,amber,ink,out ui.sendLabel);
        ui.sendFill=Block(ui.send.transform,"Transmission progress",0,60,589,8,mint);ui.sendFill.sprite=fillSprite;
        ui.sendFill.type=Image.Type.Filled;ui.sendFill.fillMethod=Image.FillMethod.Horizontal;ui.sendFill.fillAmount=0;
        ui.send.gameObject.AddComponent<BlackoutHoldInput>().console=ui;

        var intro=Block(layout,"07 · Intro",0,0,1920,1080,new Color32(1,6,8,226));
        intro.raycastTarget=true;ui.intro=intro.gameObject;
        var mission=Plate(intro.transform,"Mission briefing",407,294,1106,477,amber);
        Words(mission,"Operation","04   /   연결의 도시",42,26,1022,44,27,amber,true);
        Words(mission,"Mission title","BLACKOUT",42,70,1022,89,68,amber,true,true);
        Words(mission,"Instructions",$"EGO가 주 전력망을 차단했다. 발전기는 {Limit:0}초 버틴다.\n{CrisisCount}번의 위기를 넘기고 병원 전력을 유지하라.\n과부하는 {TripTime:0}초 안에 해소하고 방송탑을 {ChargeTime:0}초 충전하라.\n충전 후 {SendTime:0}초간 눌러 반환 신호를 송출한다.",45,167,1016,181,30,white,true);
        ui.start=Key(mission,"Start mission","배전 시작",323,367,460,72,mint,ink,out _);
        var result=Block(layout,"08 · Result / Ending Hooks",0,0,1920,1080,new Color32(2,7,9,159));
        result.raycastTarget=true;ui.result=result.gameObject;
        var report=Plate(result.transform,"Mission report",432,433,1056,444,amber);
        Words(report,"Report tag","EGO  /  FINAL TRANSMISSION",30,27,996,42,24,soft,true);
        ui.resultTitle=Words(report,"Outcome title","제어권 반환 완료",30,74,996,93,56,mint,true);
        ui.report=Words(report,"Outcome details","도시의 불빛이 돌아왔다.",50,177,956,151,33,white,true);
        ui.ending=Key(report,"Continue to ending","계속",334,344,388,65,mint,ink,out ui.endingLabel);
        result.gameObject.SetActive(false);
        intro.gameObject.SetActive(false);
        EditorUtility.SetDirty(ui);EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Game4 scene failed to save.");
        if(!Application.isBatchMode)Selection.activeGameObject=canvasGo;
        Verify();
    }

    static void Check(bool ok,string name){if(!ok)throw new Exception("BLACKOUT test failed: "+name);}
    public static void Verify()
    {
        BlackoutSimulation.VerifyBalance();
        var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        var view=GameObject.FindAnyObjectByType<BlackoutController>();
        Check(view&&view.start&&view.send&&view.result&&view.routes.Length==9&&scene.GetRootGameObjects().Length>=4,"baked Hierarchy references");
        foreach(var button in view.routes)Check(button,"route button reference");
        foreach(var art in view.poweredArt)Check(art,"powered art reference");
        foreach(var art in view.darkArt)Check(art,"dark art reference");
        Debug.Log("BLACKOUT VERIFIED: seven crises, 90-second scenario, no-battery S win, power interruption, timeout, hierarchy.");
    }
}