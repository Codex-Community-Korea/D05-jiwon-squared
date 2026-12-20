using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class EgoWorldMap : MonoBehaviour
{
    public const string SceneName = "WorldMap";
    const string ProgressKey = "EGO.WorldMap.LiberatedMask";
    const string EndSeenKey = "EGO.WorldMap.EndingSeen";
    const int CityCount = 4;
    static readonly string[] Scenes = {"Game1_memory", "Game2_codebreaker", "Game3_midnight", "Game4_blackout"};
    static readonly string[] Names = {"기억의 도시", "확률의 도시", "저주의 도시", "연결의 도시"};
    static readonly string[] Descriptions =
    {
        "시민의 기억이 EGO의 기록으로 바뀐 곳. 나타나는 신호를 기억해 같은 순서로 입력하세요.",
        "모든 선택이 확률로 계산되는 곳. 시도별 단서를 모아 네 가지 색의 순서를 알아내세요.",
        "시민의 시간이 EGO에 묶인 곳. 저주를 피해 봉인을 풀고 12시로 돌아오세요.",
        "도시 전체가 하나의 전력망에 연결된 곳. 병원 전력을 지키고 방송탑에서 제어권 반환 신호를 보내세요."
    };
    static readonly Color[] Accent =
    {
        new Color32(87,186,240,255), new Color32(181,130,240,255),
        new Color32(240,99,79,255), new Color32(61,207,166,255)
    };
    static readonly Color Background=new Color32(13,20,26,255), Ink=new Color32(15,24,31,255);
    static readonly Color White=new Color32(235,244,250,255), Subtle=new Color32(169,193,203,255);
    static readonly Vector2[] Markers = {new(725,342),new(1445,310),new(1510,718),new(811,752)};
    static readonly Vector2[] CardPositions = {new(564,75),new(1270,59),new(1330,820),new(623,854)};
    // Vertices measured against the original 1920 x 1080 map, including the river and cross-town avenue.
    static readonly Vector2[][] Districts =
    {
        Points(414,438, 425,313, 505,206, 641,158, 739,173, 842,132, 1023,165, 1031,217,
               1040,252, 1060,306, 1077,350, 1088,396, 1090,434, 1081,469, 1059,518,
               1004,524, 924,527, 780,524, 638,517, 545,513, 464,514),
        Points(1066,150, 1147,121, 1304,154, 1430,121, 1609,174, 1758,231, 1825,344,
               1789,438, 1822,493, 1743,505, 1630,510, 1511,510, 1381,506, 1248,499,
               1170,503, 1114,512, 1125,482, 1131,444, 1132,404, 1123,361, 1107,316,
               1087,266, 1074,219, 1068,183),
        Points(1097,536, 1174,521, 1255,515, 1350,517, 1473,524, 1602,528, 1718,525,
               1828,514, 1850,542, 1810,640, 1849,768, 1762,877, 1626,922, 1513,896,
               1383,955, 1240,934, 1215,895, 1197,852, 1188,818, 1183,783, 1167,736,
               1148,698, 1124,650, 1106,608, 1096,574),
        Points(472,532, 557,530, 647,533, 761,539, 883,543, 971,542, 1053,537, 1052,575,
               1059,616, 1079,664, 1102,711, 1121,751, 1136,789, 1144,825, 1150,857,
               1171,904, 1195,940, 1083,970, 952,928, 814,946, 689,868, 561,838, 511,739, 442,657)
    };

    [SerializeField] Texture2D[] unlockLayers = new Texture2D[CityCount];
    [SerializeField] TMP_FontAsset korean;
    RectTransform layout, popup;
    Image card, cardRule, cardBadge;
    RawImage mapCardFinish;
    TMP_Text title, info, state, action;
    int progress, hover = -1, keyCity = -1;
    bool entering;
    Vector2 lastMouse=new Vector2(float.NegativeInfinity,float.NegativeInfinity);

    public static bool Available => Application.CanStreamedLevelBeLoaded(SceneName);
    public static void ReturnToMap(string fallback)
    {
        if (Available) SceneManager.LoadScene(SceneName);
        else if (Application.CanStreamedLevelBeLoaded(fallback)) SceneManager.LoadScene(fallback);
    }

    // Mark only once the final ending card has fully appeared, not during the dialogue.
    public static void RecordEndingSeen()
    {
        if(PlayerPrefs.GetInt(EndSeenKey,0)!=0)return;
        PlayerPrefs.SetInt(EndSeenKey,1);
        PlayerPrefs.Save();
    }

    public static void ResetAfterCompletedEnding()
    {
        if(PlayerPrefs.GetInt(EndSeenKey,0)==0)return;
        PlayerPrefs.DeleteKey(ProgressKey);
        PlayerPrefs.DeleteKey(EndSeenKey);
        PlayerPrefs.Save();
    }

    public static void MarkLiberated(int city)
    {
        if (city < 0 || city >= CityCount) return;
        int recorded = PlayerPrefs.GetInt(ProgressKey, 0);
        SaveIfChanged(recorded, NormalizeProgress(recorded | (1 << city)));
    }

    // The campaign is linear. A later confirmed victory closes missing earlier flags in old saves.
    // Deliberately use only the campaign save: older standalone minigame test flags are unrelated.
    static int RestoreProgress()
    {
        int recorded = PlayerPrefs.GetInt(ProgressKey, 0);
        int restored = NormalizeProgress(recorded);
        SaveIfChanged(recorded, restored);
        return restored;
    }

    static int NormalizeProgress(int mask)
    {
        mask &= (1 << CityCount) - 1;
        for (int city = CityCount - 1; city >= 0; city--)
            if ((mask & (1 << city)) != 0)
                return (1 << (city + 1)) - 1;
        return 0;
    }

    static void SaveIfChanged(int recorded, int progress)
    {
        if (recorded == progress) return;
        PlayerPrefs.SetInt(ProgressKey, progress);
        PlayerPrefs.Save();
    }
    static bool Liberated(int mask, int city) => (mask & (1 << city)) != 0;
    static bool Unlocked(int mask, int city) => city >= 0 && city < CityCount && (mask & ((1 << city)-1)) == ((1 << city)-1);
    static int UnlockedCount(int mask)
    {
        int n=1;
        while(n<CityCount && Unlocked(mask,n)) n++;
        return n;
    }
    static Vector2[] Points(params int[] coords)
    {
        var result=new Vector2[coords.Length/2];
        for(int i=0;i<result.Length;i++) result[i]=new Vector2(coords[2*i],coords[2*i+1]);
        return result;
    }
    static bool Inside(Vector2 p, Vector2[] shape)
    {
        bool hit=false;
        for(int i=0,j=shape.Length-1;i<shape.Length;j=i++)
        {
            var a=shape[i];var b=shape[j];
            if((a.y>p.y)!=(b.y>p.y) && p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x) hit=!hit;
        }
        return hit;
    }
    static int Hit(Vector2 p)
    {
        // The route list doubles as a compact selection area.
        if(p.x>=44 && p.x<=328 && p.y>=320 && p.y<590) return Mathf.Clamp((int)((p.y-320)/70),0,3);
        for(int i=0;i<CityCount;i++) if(Inside(p,Districts[i])) return i;
        return -1;
    }

    void Awake()
    {
        progress=RestoreProgress();
        if(!korean){var art=EgoStoryOverlay.Art;if(art)korean=art.korean;}
        var cameraRoot=new GameObject("World Map Camera",typeof(Camera));
        cameraRoot.transform.SetParent(transform,false);
        var camera=cameraRoot.GetComponent<Camera>();
        camera.orthographic=true;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Background;
        camera.cullingMask=0;
        Build();
    }
    void Build()
    {
        var canvasObj=new GameObject("World Map Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        canvasObj.transform.SetParent(transform,false);
        canvasObj.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution=new Vector2(1920,1080);
        var backdrop=Fill(canvasObj.transform,"Screen backing",0,0,0,0,Background).rectTransform;
        backdrop.anchorMin=Vector2.zero;backdrop.anchorMax=Vector2.one;backdrop.offsetMin=Vector2.zero;backdrop.offsetMax=Vector2.zero;

        layout=Box(canvasObj.transform,"Map Overview",0,0,1920,1080);
        layout.anchorMin=layout.anchorMax=layout.pivot=new Vector2(.5f,.5f);
        layout.anchoredPosition=Vector2.zero;
        var map=Box(layout,"City Map · Source Artwork",0,0,1920,1080).gameObject.AddComponent<RawImage>();
        int stage=UnlockedCount(progress)-1;
        if(unlockLayers!=null && stage<unlockLayers.Length) map.texture=unlockLayers[stage];
        map.raycastTarget=false;
        for(int i=0;i<CityCount;i++)
        {
            bool unlocked=Unlocked(progress,i),done=Liberated(progress,i)&&unlocked;
            if(!unlocked)
            {
                var shade=Box(layout,"Sealed district "+(i+1),0,0,1920,1080).gameObject.AddComponent<EgoDistrictVeil>();
                shade.Configure(Districts[i],new Color32(10,12,17,56));
            }
            var dot=Markers[i];
            Color sealColor=done?Accent[i]:unlocked?new Color32(236,186,121,255):new Color32(201,128,118,255);
            var tag=Fill(layout,"District access stamp",dot.x+46,dot.y-15,145,30,new Color32(20,24,29,244)).rectTransform;
            Fill(tag,"Stamp ruler",2,2,2,26,sealColor);
            Label(tag,"District access state",done?"EGO 통제 해제":unlocked?"출입 허가":"구역 봉쇄",8,0,129,30,17,sealColor,true);
            EgoTerminalSkin.Edge(tag,sealColor,false,.66f);
        }
        Fill(layout,"Weathered partition",390,104,5,870,new Color32(100,78,65,150));
        Fill(layout,"Partition edge",395,104,1,870,new Color32(150,123,98,137));
        EgoTerminalSkin.Edge(layout,EgoTerminalSkin.Steel,false,.50f);

        var bar=Fill(layout,"Progress panel",32,744,312,145,new Color32(23,22,25,250)).rectTransform;
        EgoTerminalSkin.Edge(bar,EgoTerminalSkin.Copper,false,.69f);
        int total=0;
        for(int i=0;i<UnlockedCount(progress);i++)
        {
            if(!Liberated(progress,i)) continue;
            total++;
            var marker=Markers[i];
            Check(layout,marker.x+30,marker.y-24,Accent[i]);
            Check(layout,307,345+70*i,Accent[i]);
        }
        Label(bar,"Liberation count",$"해방 완료   {total:00} / 04",14,4,290,40,22,White);
        for(int i=0;i<CityCount;i++)
            Fill(bar,"Progress segment",14+i*70,51,62,4,Liberated(progress,i) && Unlocked(progress,i)?Accent[i]:new Color32(42,56,64,255));
        Label(bar,"Control hint","열린 구역에 커서를 올려 보세요.",14,70,288,48,18,Subtle);
        var seal=Fill(layout,"Terminal serial plate",32,911,312,56,new Color32(29,24,23,230)).rectTransform;
        EgoTerminalSkin.Edge(seal,EgoTerminalSkin.Copper,false,.62f);
        Label(seal,"Terminal serial","격리망  /  EGO CONTROL 04",14,0,286,54,18,new Color32(219,173,133,255));

        card=Fill(layout,"Unlocked City Details",0,0,460,156,Ink);
        popup=card.rectTransform;
        mapCardFinish=EgoTerminalSkin.Edge(popup,EgoTerminalSkin.Steel);
        cardRule=Fill(popup,"District accent",0,0,4,156,White);
        title=Label(popup,"City Name","",20,11,270,37,25,White);
        cardBadge=Fill(popup,"Status Background",313,13,128,32,Ink);
        state=Label(cardBadge.transform,"Liberation Status","",0,0,128,32,17,White,true);
        info=Label(popup,"City Description","",20,55,420,55,20,White);
        action=Label(popup,"Selection Hint","",20,117,420,26,16,White);
        popup.gameObject.SetActive(false);
    }
    void Check(Transform parent,float x,float y,Color color)
    {
        var tile=Fill(parent,"Liberated marker",x-12,y-12,24,24,Ink).rectTransform;
        var a=Fill(tile,"Check left",7,12,7,3,color).rectTransform;
        a.localRotation=Quaternion.Euler(0,0,-43);
        var b=Fill(tile,"Check right",11,16,11,3,color).rectTransform;
        b.localRotation=Quaternion.Euler(0,0,46);
    }

    void Show(int city)
    {
        city=Unlocked(progress,city)?city:-1;
        if(city==hover)return;
        hover=city;
        popup.gameObject.SetActive(city>=0);
        if(city<0)return;
        var t=Accent[city];var p=CardPositions[city];
        popup.anchoredPosition=new Vector2(p.x,-p.y); // The card uses the map layout's top-left anchor.
        card.color=Color.Lerp(new Color32(19,23,28,255),t,.19f);
        EgoTerminalSkin.Tint(mapCardFinish,t,.84f);
        cardRule.color=t;
        cardBadge.color=Color.Lerp(Ink,t,.48f);
        title.text=Names[city];
        info.text=Descriptions[city];
        bool done=Liberated(progress,city);
        state.text=done?"해방 완료":"해방 필요";
        action.text=done?"클릭하여 다시 플레이  >":"클릭하여 임무 시작  >";
        action.color=Color.Lerp(t,White,.42f);
    }
    int Pointed(Vector2 screen)
    {
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(layout,screen,null,out var p))return -1;
        return Hit(new Vector2(p.x+960,540-p.y));
    }
    void Update()
    {
        var mouse=Mouse.current;
        if(mouse!=null && layout)
        {
            var point=mouse.position.ReadValue();
            if(point!=lastMouse)
            {
                lastMouse=point;keyCity=-1;Show(Pointed(point));
            }
            if (mouse.leftButton.wasPressedThisFrame && Application.isFocused)
                Enter(Pointed(point));
        }
        var touch=Touchscreen.current;
        if(touch!=null && touch.primaryTouch.press.wasReleasedThisFrame && Application.isFocused)
        {
            var city=Pointed(touch.primaryTouch.position.ReadValue());
            if(city>=0){Show(city);Enter(city);}
        }
        var keys=Keyboard.current;
        if(keys==null||entering)return;
        int dir=keys.rightArrowKey.wasPressedThisFrame||keys.downArrowKey.wasPressedThisFrame?1:
            keys.leftArrowKey.wasPressedThisFrame||keys.upArrowKey.wasPressedThisFrame?-1:0;
        if(dir!=0)
        {
            int n=UnlockedCount(progress);
            keyCity=keyCity<0?(dir>0?0:n-1):(keyCity+dir+n)%n;
            Show(keyCity);
        }
        if(keyCity>=0 && (keys.enterKey.wasPressedThisFrame||keys.numpadEnterKey.wasPressedThisFrame)) Enter(keyCity);
    }
    void Enter(int city)
    {
        if(entering || !Unlocked(progress,city) || !Application.CanStreamedLevelBeLoaded(Scenes[city]))return;
        entering=true;
        SceneManager.LoadScene(Scenes[city]);
    }
    static RectTransform Box(Transform parent,string n,float x,float y,float w,float h)
    {
        var rt=(RectTransform)new GameObject(n,typeof(RectTransform)).transform;
        rt.SetParent(parent,false);
        rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);
        rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(w,h);
        return rt;
    }
    static Image Fill(Transform parent,string n,float x,float y,float w,float h,Color color)
    {
        var i=Box(parent,n,x,y,w,h).gameObject.AddComponent<Image>();
        i.raycastTarget=false;i.color=color;return i;
    }
    TMP_Text Label(Transform parent,string n,string value,float x,float y,float w,float h,int size,Color color,bool centered=false)
    {
        var t=Box(parent,n,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        if(korean)t.font=korean;
        t.text=value;t.color=color;t.fontSize=size;t.raycastTarget=false;t.richText=false;
        t.alignment=centered?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
        t.textWrappingMode=TextWrappingModes.Normal;
        return t;
    }
}
