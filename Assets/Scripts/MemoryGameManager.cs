using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MemoryGameManager : MonoBehaviour
{
    [Min(1)] public int startingLength = 4;
    [Min(1)] public int targetRounds = 4;
    [Min(0.05f)] public float flashSeconds = 0.36f;
    [Min(0.05f)] public float gapSeconds = 0.14f;
    public UnityEvent onSuccess = new UnityEvent();

    readonly List<int> pattern = new List<int>();
    readonly Button[] keys = new Button[4];
    readonly Color[] original = new Color[4];
    readonly float[] litUntil = new float[4];
    Button startButton, retryButton;
    TMP_Text status, roundText, result, progress;
    GameObject panel;
    int round, index;
    bool accepting;

    // The existing scene has an empty manager object. Also support manual attachment.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
    }

    static void Attach(Scene scene, LoadSceneMode mode)
    {
        if (!string.Equals(scene.name, "Game1_memory", System.StringComparison.OrdinalIgnoreCase)) return;
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "MemoryGameManager" && !root.GetComponent<MemoryGameManager>())
                root.AddComponent<MemoryGameManager>();
    }

    void Start()
    {
        var ui = new Dictionary<string, Transform>();
        foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                ui[child.name] = child;

        T FindUI<T>(string id) where T : Component
        {
            if (ui.TryGetValue(id, out var item) && item.TryGetComponent<T>(out var component))
                return component;
            throw new MissingReferenceException($"MemoryGameManager needs {id} ({typeof(T).Name})");
        }

        status = FindUI<TMP_Text>("StatusText");
        roundText = FindUI<TMP_Text>("RoundText");
        result = FindUI<TMP_Text>("ResultText");
        if (ui.TryGetValue("ProgressText", out var counter)) progress = counter.GetComponent<TMP_Text>();
        panel = FindUI<Transform>("ResultPanel").gameObject;
        startButton = FindUI<Button>("StartButton");
        retryButton = FindUI<Button>("RetryButton");
        string[] names = { "RedButton", "BlueButton", "GreenButton", "PurpleButton" };
        for (int i = 0; i < keys.Length; i++)
        {
            int key = i;
            Button b = keys[i] = FindUI<Button>(names[i]);
            original[i] = b.image.color;
            b.transition = Selectable.Transition.None;
            b.image.canvasRenderer.SetColor(Color.white);
            b.onClick.AddListener(() => Press(key));
        }
        startButton.onClick.AddListener(Begin);
        retryButton.onClick.AddListener(Begin);
        panel.SetActive(false);
        startButton.gameObject.SetActive(true);
        roundText.text = $"ROUND 1 / {targetRounds}";
        status.text = "Press START to connect.";
        if (progress) progress.text = "";
        SetInput(false);
        ResetLights();
    }

    void SetInput(bool enabledNow)
    {
        accepting = enabledNow;
        foreach (var b in keys) b.interactable = enabledNow;
    }

    void Light(int key, bool on)
    {
        Color c = original[key];
        if (!on) c = new Color(c.r * .36f, c.g * .36f, c.b * .36f, c.a);
        keys[key].image.color = c;
    }

    void ResetLights()
    {
        for (int i = 0; i < keys.Length; i++)
        {
            litUntil[i] = 0;
            Light(i, false);
        }
    }

    void Update()
    {
        for (int i = 0; i < keys.Length; i++)
            if (litUntil[i] > 0 && Time.unscaledTime >= litUntil[i])
            {
                litUntil[i] = 0;
                Light(i, false);
            }
    }

    public void Begin()
    {
        StopAllCoroutines();
        panel.SetActive(false);
        startButton.gameObject.SetActive(false);
        pattern.Clear();
        round = 0;
        StartCoroutine(ShowRound());
    }

    IEnumerator ShowRound()
    {
        SetInput(false);
        ResetLights();
        round++;
        index = 0;
        int count = round == 1 ? Mathf.Max(1, startingLength) : 1;
        for (int i = 0; i < count; i++) pattern.Add(Random.Range(0, keys.Length));
        float pace = Mathf.Lerp(1f, .7f, (round - 1f) / Mathf.Max(1, targetRounds - 1));
        roundText.text = $"ROUND {round} / {targetRounds}";
        status.text = "Watch the signal.";
        if (progress) progress.text = "";
        yield return new WaitForSecondsRealtime(.65f);
        foreach (int key in pattern)
        {
            Light(key, true);
            yield return new WaitForSecondsRealtime(flashSeconds * pace);
            Light(key, false);
            yield return new WaitForSecondsRealtime(gapSeconds * pace);
        }
        ShowCount();
        SetInput(true);
    }

    void ShowCount()
    {
        string count = $"{index} / {pattern.Count}";
        status.text = progress ? "Your turn" : "Your turn   " + count;
        if (progress) progress.text = count;
    }

    void Press(int key)
    {
        if (!accepting) return;
        Light(key, true);
        litUntil[key] = Time.unscaledTime + .14f;
        if (key != pattern[index])
        {
            Finish(false);
            return;
        }
        index++;
        ShowCount();
        if (index == pattern.Count)
        {
            SetInput(false);
            StartCoroutine(CompleteRound());
        }
    }

    IEnumerator CompleteRound()
    {
        status.text = "Signal matched.";
        yield return new WaitForSecondsRealtime(.45f);
        if (round >= targetRounds) Finish(true);
        else yield return ShowRound();
    }

    void ContinueToProbabilityCity() => EgoWorldMap.ReturnToMap("Game2_codebreaker");

    void Finish(bool won)
    {
        SetInput(false);
        ResetLights();
        if (!won && EgoStoryOverlay.ShowFailure(gameObject.scene)) return;
        status.text = result.text = won ? "ACCESS GRANTED" : "ACCESS DENIED";
        panel.SetActive(true);
        retryButton.gameObject.SetActive(true);
        if (won)
        {
            EgoWorldMap.MarkLiberated(0);
            if (onSuccess.GetPersistentEventCount() == 0 && (EgoWorldMap.Available || Application.CanStreamedLevelBeLoaded("Game2_codebreaker")))
            {
                retryButton.onClick.RemoveListener(Begin);
                retryButton.onClick.AddListener(ContinueToProbabilityCity);
                var label = retryButton.GetComponentInChildren<TMP_Text>();
                if (label) label.text = EgoWorldMap.Available?"도시 지도로":"확률의 도시로";
            }
            onSuccess.Invoke();
        }
    }
}

