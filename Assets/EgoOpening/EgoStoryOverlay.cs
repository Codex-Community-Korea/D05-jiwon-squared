using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class EgoStoryOverlay : MonoBehaviour
{
    [Serializable] public sealed class Line { public string speaker,text,cue; }
    [Serializable] public sealed class Chapter { public string scene,headline; public Line[] lines; }
    [Serializable] public sealed class Script { public Chapter[] chapters; }
    static readonly string[] CityScenes={"Game1_memory","Game2_codebreaker","Game3_midnight","Game4_blackout"};
    static readonly string[] Villains={"기억의 지배자","확률의 지배자","저주의 지배자","연결의 지배자"};
    static readonly Color Ink=new Color32(9,14,22,255), Amber=new Color32(241,194,122,255),
        Ice=new Color32(231,239,248,255), Red=new Color32(247,125,109,255), Cyan=new Color32(130,210,224,255);
    public static EgoStoryArt Art=>Resources.Load<EgoStoryArt>("EgoStoryArt");
    public static Chapter FindChapter(string scene)
    {
        var file=Resources.Load<TextAsset>("EgoStoryScript");
        if(!file)return null;
        var parsed=JsonUtility.FromJson<Script>(file.text);
        return Array.Find(parsed?.chapters??Array.Empty<Chapter>(),c=>c.scene==scene);
    }
    public static bool TryPortrait(string name,out Texture2D image,out Rect uv)
    {
        var art=Art;image=null;uv=new Rect(0,0,1,1);
        if(!art)return false;
        if(name=="EGO AI"){image=art.ego;uv=new Rect(.20f,.48f,.61f,.51f);}
        if(name.StartsWith("저항군"))
        {
            image=art.resistance;
            if(name.EndsWith("1"))uv=new Rect(.111f,.43f,.28f,.57f);
            else if(name.EndsWith("2"))uv=new Rect(.398f,.399f,.28f,.57f);
            else uv=new Rect(.66f,.43f,.28f,.57f);
        }
        int i=Array.IndexOf(Villains,name);
        if(i>=0&&art.villains!=null&&i<art.villains.Length)
        {
            image=art.villains[i];
            if(image)uv=new Rect(.12f,.40f,.76f,.60f);
        }
        return image;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook(){SceneManager.sceneLoaded-=OnScene;SceneManager.sceneLoaded+=OnScene;}
    static void OnScene(Scene scene,LoadSceneMode mode)
    {
        if(scene.name=="MainMenu"||mode!=LoadSceneMode.Single)return;
        var chapter=FindChapter(scene.name);
        if(chapter==null||chapter.lines==null||chapter.lines.Length==0)return;
        var art=Art;if(!art||!art.korean){Debug.LogWarning("EGO dialogue art/font is unassigned.");return;}
        var obj=new GameObject("EGO · Story Dialogue",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(obj,scene);
        obj.AddComponent<EgoStoryOverlay>().Build(chapter,art);
    }
    static readonly string[] CityNames={"기억의 도시","확률의 도시","저주의 도시","연결의 도시"};
    const string BadEndingChapter="BadEnding";

    public static bool ShowFailure(Scene scene)
    {
        int city=Array.IndexOf(CityScenes,scene.name);
        if(city<0 || !scene.IsValid() || !scene.isLoaded)return false;
        foreach(var root in scene.GetRootGameObjects())
            if(root.TryGetComponent(out EgoStoryOverlay other) && other.badEnding)return true;

        var chapter=FindChapter(BadEndingChapter);
        var visuals=Art;
        if(chapter?.lines==null || chapter.lines.Length==0 || !visuals || !visuals.korean)
        {
            Debug.LogError("EGO bad ending is missing its dialogue or font.");
            return false;
        }
        var obj=new GameObject("EGO · Bad Ending",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(obj,scene);
        obj.AddComponent<EgoStoryOverlay>().Build(chapter,visuals,city);
        return true;
    }

    public static bool HasMissionBriefing(Scene scene)
    {
        if(Array.IndexOf(CityScenes,scene.name)<0 || !scene.IsValid() || !scene.isLoaded)return false;
        foreach(var root in scene.GetRootGameObjects())
            if(root.TryGetComponent(out EgoStoryOverlay overlay) && !overlay.badEnding &&
                !overlay.ending && overlay.gameObject.activeInHierarchy)return true;
        return false;
    }

    T FindStage<T>() where T:Component
    {
        foreach(var root in gameObject.scene.GetRootGameObjects())
        {
            var stage=root.GetComponentInChildren<T>(true);
            if(stage)return stage;
        }
        return null;
    }

    static readonly string[] MissionNames={"망각의 카드","CODE BREAKER","자정의 저주","BLACKOUT"};
    static readonly Color32[] MissionColors={new(104,195,243,255),new(190,147,255,255),new(255,136,115,255),new(114,234,187,255)};
    Chapter story; EgoStoryArt art;
    int index; bool ending, badEnding, credits;
    RectTransform dialoguePlate, layoutRoot;
    Image cityShade,dialogueBacking,channelBacking;
    RawImage dialogueWear;
    TMP_Text channelTag;
    Color badAccent;
    RawImage portrait; Transform emblem; TMP_Text nameText, caption, stepText, nextCaption, chapterLabel;
    Button next;
    RawImage sceneBackdrop;
    bool briefing, finalBad;
    float finalStarted;
    CanvasGroup finalCard;
    Image[] finalMarks;
    Image finalVeil;
    RectTransform finalSweep;
    RectTransform takeoverSweep;
    Image takeoverVeil;
    float takeoverStarted;
    static RectTransform Box(Transform p,string n,float x,float y,float w,float h)
    {
        var rt=(RectTransform)new GameObject(n,typeof(RectTransform)).transform;rt.SetParent(p,false);
        rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);rt.sizeDelta=new Vector2(w,h);rt.anchoredPosition=new Vector2(x,-y);return rt;
    }
    static Image Fill(Transform p,string n,float x,float y,float w,float h,Color color)
    {
        var i=Box(p,n,x,y,w,h).gameObject.AddComponent<Image>();i.color=color;i.raycastTarget=false;return i;
    }
    static RawImage Texture(Transform p,string n,float x,float y,float w,float h,Texture2D t)
    {
        var i=Box(p,n,x,y,w,h).gameObject.AddComponent<RawImage>();i.texture=t;i.raycastTarget=false;return i;
    }
    TMP_Text Text(Transform p,string n,string text,float x,float y,float w,float h,int size,Color color,bool centered=false)
    {
        var t=Box(p,n,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();t.font=art.korean;t.fontSize=size;
        t.text=text;t.color=color;t.richText=false;t.raycastTarget=false;t.alignment=centered?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
        t.textWrappingMode=TextWrappingModes.Normal;return t;
    }
    void Build(Chapter chapter,EgoStoryArt visuals,int failedCity=-1)
    {
        story=chapter;art=visuals;ending=chapter.scene=="Ending";badEnding=failedCity>=0;
        badAccent=new Color32(255,131,117,255);
        if(!FindAnyObjectByType<EventSystem>())
        {
            var input=new GameObject("Story EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            SceneManager.MoveGameObjectToScene(input,gameObject.scene);
            // InputSystemUIInputModule binds the default actions on enable.
        }
        var canvas=GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=badEnding?2100:2000;
        var scale=GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;scale.referenceResolution=new Vector2(1920,1080);
        var blocker=Fill(transform,"Full screen input blocker",0,0,0,0,Ink);
        var screen=blocker.rectTransform;screen.anchorMin=Vector2.zero;screen.anchorMax=Vector2.one;
        screen.offsetMin=screen.offsetMax=Vector2.zero;blocker.raycastTarget=true;
        var layout=Box(transform,"Dialogue layout",0,0,1920,1080);
        layout.anchorMin=layout.anchorMax=layout.pivot=new Vector2(.5f,.5f);layout.anchoredPosition=Vector2.zero;
        layoutRoot=layout;
        int city=badEnding?failedCity:Array.IndexOf(CityScenes,chapter.scene);
        Texture2D cityArt=city>=0&&art.cityBackgrounds!=null&&city<art.cityBackgrounds.Length?art.cityBackgrounds[city]:null;
        Texture2D ruins=badEnding&&art.ruinedCityAtlas?art.ruinedCityAtlas:null;
        var backdrop=sceneBackdrop=Texture(layout,"Backdrop",0,0,1920,1080,ending?art.restoredCity:ruins?ruins:cityArt?cityArt:art.metal);
        if(ruins)
        {
            // ImageGen atlas is top-left Memory, top-right Probability, bottom-left Curse, bottom-right Connection.
            var ruinTile=RuinsTile(city);
            float relativeAspect=(ruins.width*ruinTile.width)/(ruins.height*ruinTile.height)/(1920f/1080f);
            if(relativeAspect>1){float w=ruinTile.width/relativeAspect;ruinTile.x+=(ruinTile.width-w)*.5f;ruinTile.width=w;}
            else{float h=ruinTile.height*relativeAspect;ruinTile.y+=(ruinTile.height-h)*.5f;ruinTile.height=h;}
            backdrop.uvRect=ruinTile;
        }
        backdrop.color=badEnding?(ruins?Color.white:new Color(.62f,.63f,.67f,1)):
            ending?new Color(.70f,.71f,.76f,1):cityArt?new Color(.93f,.93f,.93f,1):new Color(.45f,.50f,.54f,1);
        cityShade=Fill(layout,"Backdrop contrast",0,0,1920,1080,new Color(.015f,.025f,.055f,badEnding?.17f:cityArt?.24f:.45f));
        Fill(layout,"Signal title backing",88,52,660,104,new Color(.015f,.035f,.065f,.76f));
        string header=badEnding?"EGO  /  "+CityNames[city]:ending?"EGO  /  제어권 반환 이후":"EGO  /  "+chapter.headline;
        chapterLabel=Text(layout,"Signal title",header,105,57,1300,92,47,badEnding?badAccent:Amber);
        Fill(layout,"Rule",105,150,1710,2,badEnding?badAccent:Cyan);
        portrait=Texture(layout,"Portrait",1117,149,570,703,null);
        emblem=Box(layout,"Temporary villain emblem",1238,272,335,335);
        var tile=Fill(emblem,"Outer diamond",167,167,226,226,Cyan).rectTransform;tile.pivot=new Vector2(.5f,.5f);tile.localRotation=Quaternion.Euler(0,0,45);
        var inner=Fill(emblem,"Inner diamond",167,167,211,211,Ink).rectTransform;inner.pivot=new Vector2(.5f,.5f);inner.localRotation=Quaternion.Euler(0,0,45);
        var mark=Text(emblem,"Symbol","01",0,98,335,136,84,Cyan,true);
        takeoverVeil=Fill(layout,"EGO takeover signal",0,0,1920,744,Color.clear);
        takeoverSweep=Fill(layout,"EGO takeover sweep",0,0,1920,45,Color.clear).rectTransform;
        takeoverVeil.gameObject.SetActive(false);takeoverSweep.gameObject.SetActive(false);
        var plate=Fill(layout,"Subtitles frame",105,744,1710,275,badEnding?badAccent:Amber).rectTransform;
        dialoguePlate=plate;
        dialogueBacking=Fill(plate,"Subtitles background",2,2,1706,271,Ink);
        dialogueWear=EgoTerminalSkin.Edge(plate,EgoTerminalSkin.Copper);
        nameText=Text(plate,"Speaker","",35,10,1050,63,38,Amber);
        channelBacking=Fill(plate,"Channel stamp",1256,19,416,43,new Color32(20,31,41,255));
        channelTag=Text(channelBacking.transform,"Channel type","",0,0,416,43,22,Cyan,true);
        EgoTerminalSkin.Edge(channelBacking.rectTransform,EgoTerminalSkin.Steel,true,.64f);
        Fill(plate,"Transmission divider",35,197,1640,1,new Color32(129,114,101,150));
        caption=Text(plate,"Line","",35,76,1640,117,38,Ice);
        stepText=Text(plate,"Progress","",35,211,385,46,27,Cyan);
        var bg=Fill(plate,"Next",1365,204,310,53,new Color32(27,71,85,255));bg.raycastTarget=true;
        next=bg.gameObject.AddComponent<Button>();next.targetGraphic=bg;next.onClick.AddListener(Advance);
        EgoTerminalSkin.Edge(bg.rectTransform,EgoTerminalSkin.Steel,false,.61f);
        nextCaption=Text(bg.transform,"Next caption","",0,0,310,53,28,Ice,true);
        symbol=mark;Show();
        if(EventSystem.current)EventSystem.current.SetSelectedGameObject(next.gameObject);
    }
    TMP_Text symbol;
    void Show()
    {
        var line=story.lines[index];
        nameText.text=line.speaker;caption.text=line.text;
        int villain=Array.IndexOf(Villains,line.speaker);
        bool takeover=line.cue=="ego_takeover";
        bool control=line.speaker=="EGO AI"||takeover;
        nameText.color=badEnding?badAccent:villain>=0||takeover?Red:control?Cyan:Amber;
        channelTag.text=control?"EGO  //  감시 방송":villain>=0?"구역 통제 채널":"저항군  //  비인가 무전";
        channelTag.color=control?(badEnding?badAccent:Cyan):Amber;
        dialogueBacking.color=control?new Color32(10,19,29,255):new Color32(27,24,27,255);
        channelBacking.color=control?new Color32(23,40,52,255):new Color32(57,39,30,255);
        EgoTerminalSkin.Surface(dialogueWear,control);
        EgoTerminalSkin.Tint(dialogueWear,control?(badEnding?badAccent:EgoTerminalSkin.Steel):EgoTerminalSkin.Copper);
        takeoverVeil.gameObject.SetActive(takeover);
        takeoverSweep.gameObject.SetActive(takeover);
        if(takeover){takeoverStarted=Time.unscaledTime;PaintTakeover(0);}
        bool hasPic=TryPortrait(line.speaker,out var image,out var uv);
        portrait.enabled=hasPic;portrait.texture=image;portrait.uvRect=uv;
        if(hasPic)
        {
            float aspect=(image.width*uv.width)/(image.height*uv.height);
            float height=Mathf.Min(703f,660f/Mathf.Max(aspect,.01f));
            float width=height*aspect;
            portrait.rectTransform.sizeDelta=new Vector2(width,height);
            portrait.rectTransform.anchoredPosition=new Vector2(1402-width*.5f,-(149+(703-height)));
        }
        emblem.gameObject.SetActive(!hasPic&&villain>=0);
        if(villain>=0)symbol.text=(villain+1).ToString("00");
        stepText.text=(index+1).ToString("00")+" / "+story.lines.Length.ToString("00");
        nextCaption.text=index+1<story.lines.Length?"다음  >":(ending||badEnding)?"대화 마치기":"게임 방법  >";
    }
    static Rect RuinsTile(int city) => new Rect((city%2)*.5f+.002f,city<2?.502f:.002f,.496f,.496f);

    void RevealBriefing(int city)
    {
        briefing=true;
        portrait.enabled=false;emblem.gameObject.SetActive(false);
        dialoguePlate.gameObject.SetActive(false);
        cityShade.color=new Color(.014f,.028f,.052f,.57f);
        Color tint=MissionColors[city];
        string[][] rows=MissionRules(city);
        var panel=Fill(layoutRoot,"Mission Briefing",318,224,1284,677,new Color32(24,25,29,255)).rectTransform;
        EgoTerminalSkin.Edge(panel,EgoTerminalSkin.Copper,false,.64f);
        Fill(panel,"Top accent",0,0,1284,4,tint);
        Fill(panel,"Bottom accent",0,674,1284,3,tint);
        Text(panel,"Briefing eyebrow",$"{city+1:00}  /  {CityNames[city]}  /  게임 방법",58,24,1170,39,27,tint);
        Text(panel,"Briefing title",MissionNames[city],58,70,1170,75,56,Ice);
        for(int i=0;i<rows.Length;i++)
        {
            float y=169+i*126;
            var band=Fill(panel,"Rule band",58,y,1168,108,new Color32(32,34,39,255)).rectTransform;
            Fill(band,"Rule edge",0,0,3,108,Color.Lerp(EgoTerminalSkin.Copper,tint,.39f));
            Fill(band,"Rule divider",18,91,30,2,new Color32(181,138,105,125));
            Text(panel,"Rule number",$"{i+1:00}",81,y+11,61,81,28,tint);
            Text(panel,"Rule heading",rows[i][0],154,y+6,1040,41,31,Ice);
            Text(panel,"Rule detail",rows[i][1],154,y+45,1036,57,26,Ice);
        }
        var start=Fill(panel,"Start mission",911,578,315,65,Color.Lerp(new Color32(14,23,35,255),tint,.29f));
        start.raycastTarget=true;
        EgoTerminalSkin.Edge(start.rectTransform,tint,false,.76f);
        var button=start.gameObject.AddComponent<Button>();button.targetGraphic=start;
        button.onClick.AddListener(()=>StartMission(city));
        Text(start.transform,"Start mission caption","임무 시작  >",0,0,315,65,32,Ice,true);
        if(EventSystem.current)EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    string[][] MissionRules(int city)
    {
        if(city==0)
        {
            var stage=FindStage<MemoryGameManager>();
            int rounds=stage?Mathf.Max(1,stage.targetRounds):4;
            int length=stage?Mathf.Max(1,stage.startingLength):4;
            return new[]{
                new[]{"신호를 기억하세요",$"처음엔 색 버튼이 {length}번 켜집니다. 불이 들어오는 순서를 기억하세요."},
                new[]{"같은 순서로 누르세요","신호가 모두 끝난 뒤 버튼을 순서대로 누르세요. 하나라도 틀리면 실패합니다."},
                new[]{"모든 신호에 응답하세요",rounds>1?$"라운드마다 신호가 1개씩 늘어납니다. {rounds}라운드를 모두 완료하세요.":"신호를 끝까지 맞히면 기억의 도시가 해방됩니다."}};
        }
        if(city==1)
            return new[]{
                new[]{"서로 다른 색 4개를 고르세요","6가지 색 중 4개를 골라 순서대로 놓고 SUBMIT을 누르세요."},
                new[]{"기록에서 단서를 읽으세요","‘색 + 위치’는 색과 자리가 모두 맞은 수, ‘색만’은 색은 맞지만 자리가 다른 수입니다."},
                new[]{"8번 안에 해독하세요","제출 전에 DELETE로 마지막 색을 지울 수 있습니다. 네 자리 모두 맞히면 성공입니다."}};
        if(city==2)
            return new[]{
                new[]{"이동 카드 6장을 예약하세요","3분 안에 카드를 순서대로 골라 실행하세요. 양수는 시계, 음수는 반시계 방향입니다."},
                new[]{"봉인 4곳에 정확히 도착하세요","잠금 칸에 내려야 봉인이 풀립니다. 붉은 저주 칸은 지나갈 수 있지만, 도착하면 실패합니다."},
                new[]{"12시로 돌아오세요","이동 합계가 +12 또는 -12여야 합니다. 봉인 4곳을 모두 풀고 한 바퀴를 완성하세요."}};
        return new[]{
            new[]{"병원 전력을 지키세요",$"발전기는 {BlackoutSimulation.Limit:0}초 버팁니다. 과부하가 {BlackoutSimulation.TripTime:0}초 지속되면 회선이 차단됩니다."},
            new[]{"위기에 맞춰 배선을 바꾸세요",$"위기 {BlackoutSimulation.CrisisCount}번은 발생 {BlackoutSimulation.WarningTime:0}초 전에 예고됩니다. 비상 배터리는 한 번만 쓸 수 있습니다."},
            new[]{"제어권 반환 신호를 보내세요",$"방송탑에 전력을 {BlackoutSimulation.ChargeTime:0}초 공급한 뒤, 버튼 또는 스페이스바를 {BlackoutSimulation.SendTime:0}초간 누르세요."}};
    }

    void StartMission(int city)
    {
        if(!briefing)return;
        briefing=false;
        if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
        gameObject.SetActive(false);
        switch(city)
        {
            case 0: FindStage<MemoryGameManager>()?.Begin();break;
            case 1: FindStage<CodeBreaker>()?.BeginFromBriefing();break;
            case 2: FindStage<MidnightPuzzle>()?.BeginFromBriefing();break;
            case 3: FindStage<BlackoutController>()?.BeginFromBriefing();break;
        }
        Destroy(gameObject);
    }

    void RevealFinal(bool failed)
    {
        credits=true;finalBad=failed;
        finalStarted=Time.unscaledTime;
        portrait.enabled=false;emblem.gameObject.SetActive(false);
        dialoguePlate.gameObject.SetActive(false);
        chapterLabel.text=failed?"EGO  /  통제권 유지":"EGO  /  인간의 반격";
        Color tint=failed?badAccent:new Color32(255,209,139,255);
        var fx=Box(layoutRoot,failed?"Red signal interruption":"City lights returning",0,0,1920,1080);
        finalVeil=Fill(fx,"Atmosphere",0,0,1920,1080,Color.clear);
        finalSweep=Fill(fx,"Signal sweep",0,0,1920,66,Color.clear).rectTransform;
        finalMarks=new Image[failed?9:24];
        for(int i=0;i<finalMarks.Length;i++)
        {
            float w=failed?122+(i*79)%455:2+i%4;
            finalMarks[i]=Fill(fx,failed?"Signal fragment":"Returning light",0,0,w,failed?2+i%5:w,Color.clear);
        }

        var plate=Fill(layoutRoot,"Ending plate",349,333,1222,414,failed?new Color(.034f,.018f,.026f,.91f):new Color(.025f,.041f,.060f,.89f)).rectTransform;
        finalCard=plate.gameObject.AddComponent<CanvasGroup>();finalCard.alpha=0;finalCard.interactable=false;
        EgoTerminalSkin.Edge(plate,failed?EgoTerminalSkin.Warning:EgoTerminalSkin.Copper,failed,.70f);
        Fill(plate,"Ending top line",0,0,1222,3,tint);
        Fill(plate,"Ending bottom line",0,411,1222,3,tint);
        Text(plate,"Ending signal",failed?"EGO  /  END OF TRANSMISSION":"RESISTANCE  /  CONTROL RESTORED",0,32,1222,53,30,tint,true);
        Text(plate,"Ending title",failed?"배드 엔딩":"굿 엔딩",0,103,1222,120,96,Ice,true);
        Text(plate,"Ending result",failed?"도시의 통제권은 EGO에 남았다.":"네 도시가 통제권을 되찾았다.",0,236,1222,43,31,Ice,true);
        var bg=Fill(plate,"Return to title",441,312,340,65,failed?new Color32(116,41,50,255):new Color32(44,90,90,255));
        bg.raycastTarget=true;
        var button=bg.gameObject.AddComponent<Button>();button.targetGraphic=bg;button.onClick.AddListener(Advance);
        Text(bg.transform,"Return caption","타이틀로",0,0,340,65,31,Ice,true);
        if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
        ApplyFinalEffects(0);
    }

    void Update()
    {
        if(finalCard)ApplyFinalEffects(Time.unscaledTime-finalStarted);
        if(takeoverVeil&&takeoverVeil.gameObject.activeSelf)PaintTakeover(Time.unscaledTime-takeoverStarted);
    }

    void PaintTakeover(float t)
    {
        float fade=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.72f));
        takeoverVeil.color=new Color(.43f,.014f,.058f,Mathf.Lerp(.44f,.11f,fade));
        takeoverSweep.anchoredPosition=new Vector2(0,-700*fade);
        takeoverSweep.GetComponent<Image>().color=new Color(1f,.19f,.23f,.3f*(1-fade));
    }

    void ApplyFinalEffects(float t)
    {
        float eased=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/(finalBad?1.4f:2.8f)));
        finalCard.alpha=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-(finalBad?.45f:.68f))/.75f));
        if(!finalCard.interactable&&finalCard.alpha>=.99f)
        {
            finalCard.interactable=true;
            EgoWorldMap.RecordEndingSeen();
            var button=finalCard.GetComponentInChildren<Button>();
            if(button&&EventSystem.current)EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
        var sweep=finalSweep.GetComponent<Image>();
        if(finalBad)
        {
            cityShade.color=new Color(.025f,.012f,.022f,Mathf.Lerp(.17f,.54f,eased));
            finalVeil.color=new Color(.34f,.025f,.065f,.14f*(1-eased));
            finalSweep.anchoredPosition=new Vector2(0,66-1150*eased);
            sweep.color=new Color(.76f,.095f,.15f,.28f*Mathf.Sin(eased*Mathf.PI));
            for(int i=0;i<finalMarks.Length;i++)
            {
                float local=Mathf.Clamp01((t-i*.074f)/.62f);
                finalMarks[i].rectTransform.anchoredPosition=new Vector2((i*283)%1450+Mathf.Sin(t*16+i)*17,-(110+(i*127)%870));
                finalMarks[i].color=new Color(.80f,.12f,.19f,.24f*Mathf.Sin(local*Mathf.PI));
            }
        }
        else
        {
            sceneBackdrop.color=Color.Lerp(new Color(.70f,.71f,.76f,1),Color.white,eased);
            cityShade.color=new Color(.018f,.039f,.064f,Mathf.Lerp(.43f,.04f,eased));
            finalVeil.color=new Color(1f,.67f,.33f,.10f*eased);
            finalSweep.anchoredPosition=new Vector2(0,-1060+720*eased);
            sweep.color=new Color(1,.82f,.47f,.13f*Mathf.Sin(eased*Mathf.PI));
            for(int i=0;i<finalMarks.Length;i++)
            {
                float local=Mathf.Clamp01((t-i*.045f)/2.2f);
                finalMarks[i].rectTransform.anchoredPosition=new Vector2((i*223)%1860+10*Mathf.Sin(i+t),-(550+(i*61)%495)+local*(120+i%7*22));
                finalMarks[i].color=new Color(1f,.81f,.46f,.58f*Mathf.Sin(local*Mathf.PI));
            }
        }
    }

    void Advance()
    {
        if(credits)
        {
            if(finalCard&&finalCard.interactable&&Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                EgoWorldMap.ResetAfterCompletedEnding();
                SceneManager.LoadScene("MainMenu");
            }
            return;
        }
        if(briefing)return;
        if(index+1<story.lines.Length){index++;Show();return;}
        if(badEnding||ending){RevealFinal(badEnding);return;}
        int city=Array.IndexOf(CityScenes,story.scene);
        if(city>=0){RevealBriefing(city);return;}
        gameObject.SetActive(false);Destroy(gameObject);
    }
}