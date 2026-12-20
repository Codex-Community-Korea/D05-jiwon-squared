using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public sealed class CodeBreaker : MonoBehaviour
{
    [SerializeField] Button[] slots, keys;
    [SerializeField] Image[] lamps, history;
    [SerializeField] TMP_Text[] clues;
    [SerializeField] TMP_Text remaining, status, actionLabel, undoLabel;
    [SerializeField] Button submit, undo;
    const int Limit=8;
    readonly int[] secret=new int[4], guess=new int[4];
    readonly string[] colors={"FF3546","369BFF","32F588","C06AFF","FFEA17","FF790B"};
    int count,tries;
    bool ended,won,ready;
    static Color Hex(string s)
    {
        ColorUtility.TryParseHtmlString("#"+s,out var c);
        return c;
    }

    void Start()
    {
        for(int i=0;i<keys.Length;i++)
        {
            int k=i;
            keys[i].onClick.AddListener(()=>Choose(k));
        }
        for(int i=0;i<slots.Length;i++)
        {
            int k=i;
            slots[i].onClick.AddListener(()=>Remove(k));
        }
        undo.onClick.AddListener(()=>{if(ended) ResetGame(); else Remove(count-1);});
        submit.onClick.AddListener(()=>{
            if(won) EgoWorldMap.ReturnToMap("Game3_midnight");
            else Check();
        });
        ResetGame();
        if(!EgoStoryOverlay.HasMissionBriefing(gameObject.scene))BeginFromBriefing();
    }

    public void BeginFromBriefing()
    {
        ready=true;
        Refresh();
    }

    void ResetGame()
    {
        int[] pool={0,1,2,3,4,5};
        for(int i=0;i<4;i++)
        {
            int j=UnityEngine.Random.Range(i,6);
            secret[i]=pool[j];
            pool[j]=pool[i];
        }
        count=tries=0;
        ended=won=false;
        foreach(var t in history)t.color=Hex("343E47");
        foreach(var t in clues)t.text="-";
        status.text="서로 다른 색 4개를 선택하세요";
        status.color=Hex("E4F3FF");
        actionLabel.text="SUBMIT";
        undoLabel.text="DELETE";
        Refresh();
    }

    void Choose(int k)
    {
        if(!ready || ended || count==4 || Array.IndexOf(guess,k,0,count)>=0)return;
        guess[count++]=k;
        Refresh();
    }

    void Remove(int k)
    {
        if(!ready || ended || k<0 || k>=count)return;
        for(int i=k;i<count-1;i++)guess[i]=guess[i+1];
        count--;
        Refresh();
    }

    void Refresh()
    {
        remaining.text=$"남은 시도   {Limit-tries:00} / 08";
        for(int i=0;i<4;i++)
        {
            lamps[i].enabled=i<count;
            if(i<count)lamps[i].color=Hex(colors[guess[i]]);
            slots[i].image.raycastTarget=ready && !ended && i<count;
        }
        for(int i=0;i<6;i++)
            keys[i].interactable=ready && !ended && count<4 && Array.IndexOf(guess,i,0,count)<0;
        undo.interactable=ready && (ended || count>0);
        submit.gameObject.SetActive(!ended || won);
        submit.interactable=ready && (won || (!ended && count==4));
    }
    public static (int exact,int misplaced) Score(int[] code,int[] input)
    {
        int exact=0, misplaced=0;
        for(int i=0;i<4;i++)
            if(input[i]==code[i])exact++;
            else if(Array.IndexOf(code,input[i])>=0)misplaced++;
        return (exact,misplaced);
    }


    void Check()
    {
        if(!ready || ended || count!=4)return;
        var (exact,misplaced)=Score(secret,guess);
        for(int i=0;i<4;i++)history[tries*4+i].color=Hex(colors[guess[i]]);
        clues[2*tries].text=exact.ToString();
        clues[2*tries+1].text=misplaced.ToString();
        tries++;
        won=exact==4;
        ended=won || tries==Limit;
        if(ended && !won && EgoStoryOverlay.ShowFailure(gameObject.scene)){Refresh();return;}
        if(ended)
        {
            Array.Copy(secret,guess,4);
            undoLabel.text="RETRY";
            actionLabel.text=won&&EgoWorldMap.Available?"도시 지도":"NEXT";
            status.text=won?"확률의 도시 해방":"시도 종료  /  아래에 정답 공개";
            status.color=Hex(won?"68FFDD":"FF9282");
            if(won){PlayerPrefs.SetInt("Game2Cleared",1);EgoWorldMap.MarkLiberated(1);PlayerPrefs.Save();}
        }
        else
        {
            count=0;
            status.text=$"색과 위치 일치  {exact}     색만 일치  {misplaced}";
        }
        Refresh();
    }
}
