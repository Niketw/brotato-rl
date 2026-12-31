using TMPro;
using Unity.MLAgents;
using Unity.MLAgents.Policies;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// On-screen controls: switch between the trained agent and keyboard play, or restart.
// Creates itself at startup, so the scene needs no setup. Switching restarts the run,
// so a run is never a mix of two controllers.
public class DemoController : MonoBehaviour
{
    // Saves power on high-refresh screens. It has no effect on the web, where Unity assumes
    // a 60 Hz screen and draws on every refresh. Movement is time-based, so speeds don't change.
    const int TargetFrameRate = 60;

    static readonly Color ButtonColor = new Color(0.12f, 0.12f, 0.14f, 0.85f);

    bool keyboardPlay;

    TextMeshProUGUI modeLabel;
    TextMeshProUGUI hintLabel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        // Leave the game alone when there is no agent or a Python trainer is connected.
        if (FindBehavior() == null || Academy.Instance.IsCommunicatorOn) return;

        var go = new GameObject("DemoController");
        DontDestroyOnLoad(go);
        go.AddComponent<DemoController>().Setup();
    }

    static BehaviorParameters FindBehavior()
    {
        var agent = FindFirstObjectByType<BrotatoAgent>();
        return agent != null ? agent.GetComponent<BehaviorParameters>() : null;
    }

    void Setup()
    {
        // In the Editor this would edit the project's quality settings, so only do it in builds
        if (!Application.isEditor)
            QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = TargetFrameRate;

        BuildUI();
        ApplyToScene();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyToScene();
    }

    // Runs after the scene's Awake/OnEnable and before its first physics step.
    void ApplyToScene()
    {
        var behavior = FindBehavior();
        if (behavior == null) return;

        var type = keyboardPlay ? BehaviorType.HeuristicOnly : BehaviorType.InferenceOnly;
        if (behavior.BehaviorType != type)
            behavior.BehaviorType = type;

        RefreshLabels();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T)) TogglePlayer();
        else if (Input.GetKeyDown(KeyCode.R)) Restart();
    }

    public void TogglePlayer()
    {
        keyboardPlay = !keyboardPlay;
        Restart();
    }

    public void Restart()
    {
        // Drop focus so Space/Enter/WASD never operate a button during play
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        if (GameManager.instance != null)
            GameManager.instance.RestartGame();
    }

    void RefreshLabels()
    {
        modeLabel.text = keyboardPlay ? "[T] Player: You (keyboard)" : "[T] Player: Trained agent";
        hintLabel.text = keyboardPlay
            ? "Move with WASD or the arrow keys. Guns aim and fire on their own."
            : "The neural network is choosing every move.";
    }

    void BuildUI()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        AddButton("ModeButton", 16, 300, TogglePlayer, out modeLabel);
        AddButton("RestartRunButton", 324, 130, Restart, out var restartLabel);
        restartLabel.text = "[R] Restart";

        hintLabel = AddText("Hint", transform, 18);
        hintLabel.alignment = TextAlignmentOptions.BottomLeft;
        Place(hintLabel.rectTransform, 18, 60, 760, 26);
    }

    void AddButton(string name, float x, float width, UnityEngine.Events.UnityAction onClick, out TextMeshProUGUI label)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var rect = (RectTransform)go.transform;
        Place(rect, x, 16, width, 40);

        go.AddComponent<Image>().color = ButtonColor;
        var button = go.AddComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(onClick);

        label = AddText("Label", rect, 20);
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI AddText(string name, Transform parent, float size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.color = Color.white;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    // Anchored to the bottom-left corner of the screen
    static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }
}
