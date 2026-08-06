using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// AfkManager: Detecta inatividade (jogador AFK) fora do menu.
///
/// Se o jogador ficar SEM mexer o mouse (nem teclar/clicar) por mais de 180s em
/// qualquer cena que não seja o MainMenu, abre um quadro perguntando se ainda está
/// presente, com um cronômetro visível de 20 → 0 segundos. Se o cronômetro zerar,
/// volta ao menu. O quadro tem um botão de fechar (ícone "exit") para o jogador
/// confirmar que continua ali e voltar ao jogo.
///
/// É um singleton persistente, criado automaticamente no início do jogo
/// (RuntimeInitializeOnLoadMethod) — não depende de configuração de cena. Mantém o
/// próprio Canvas (sortingOrder alto) para aparecer por cima de qualquer tela.
/// </summary>
public class AfkManager : MonoBehaviour
{
    public static AfkManager Instance { get; private set; }

    private const float IdleLimitSeconds = 180f;  // tempo sem atividade até abrir o aviso
    private const float CountdownSeconds = 20f;    // contagem regressiva até voltar ao menu
    private const string MenuSceneName   = "MainMenu";

    private float idleTimer;
    private bool  warningActive;
    private float countdownRemaining;
    private Vector3 lastMousePosition;

    private Canvas canvas;
    private GameObject panel;
    private TMP_Text countdownText;

    // ─────────────────────────────────────────────────────────────
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("AfkManager");
        go.AddComponent<AfkManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        lastMousePosition = Input.mousePosition;
    }

    private void Start()
    {
        BuildUI();
    }

    private void Update()
    {
        // No menu o AFK não vale — apenas reinicia o estado.
        if (SceneManager.GetActiveScene().name == MenuSceneName)
        {
            if (warningActive) HidePanel();
            warningActive = false;
            idleTimer = 0f;
            lastMousePosition = Input.mousePosition;
            return;
        }

        if (warningActive)
        {
            // Durante o aviso só o botão de fechar (ou o fim da contagem) reagem.
            countdownRemaining -= Time.unscaledDeltaTime;
            UpdateCountdownText();
            if (countdownRemaining <= 0f) ReturnToMenu();
            return;
        }

        if (HasActivity())
            idleTimer = 0f;
        else
        {
            idleTimer += Time.unscaledDeltaTime;
            if (idleTimer >= IdleLimitSeconds) ShowWarning();
        }

        lastMousePosition = Input.mousePosition;
    }

    /// <summary>Houve atividade: mouse mexeu, alguma tecla/botão ou toque na tela.</summary>
    private bool HasActivity()
    {
        if ((Input.mousePosition - lastMousePosition).sqrMagnitude > 4f) return true; // > 2px
        if (Input.anyKey) return true;            // teclas e botões do mouse
        if (Input.touchCount > 0) return true;    // toque (touchscreen)
        return false;
    }

    // ── Aviso ────────────────────────────────────────────────────

    private void ShowWarning()
    {
        warningActive = true;
        countdownRemaining = CountdownSeconds;
        UpdateCountdownText();
        if (panel != null)
        {
            panel.SetActive(true);
            canvas.transform.SetAsLastSibling();
        }
    }

    private void UpdateCountdownText()
    {
        if (countdownText != null)
            countdownText.text = Mathf.CeilToInt(Mathf.Max(0f, countdownRemaining)).ToString();
    }

    /// <summary>Botão de fechar: o jogador confirma que está presente e volta ao jogo.</summary>
    private void OnDismissPressed()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        warningActive = false;
        idleTimer = 0f;
        lastMousePosition = Input.mousePosition;
        HidePanel();
    }

    private void HidePanel()
    {
        if (panel != null) panel.SetActive(false);
    }

    private void ReturnToMenu()
    {
        warningActive = false;
        idleTimer = 0f;
        HidePanel();
        ScoreManager.Instance?.PauseTimer();
        GameManager.Instance?.GoToMainMenu();
    }

    // ── Construção da UI ─────────────────────────────────────────

    private void BuildUI()
    {
        var canvasGO = new GameObject("AfkCanvas");
        canvasGO.transform.SetParent(transform, false);
        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;   // acima de tudo, inclusive do quadro de vídeo

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        // Fundo escuro que bloqueia cliques atrás
        panel = new GameObject("AfkPanel", typeof(RectTransform));
        panel.transform.SetParent(canvasGO.transform, false);
        var bg = panel.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.85f);
        bg.raycastTarget = true;
        Stretch(panel);

        // Quadro central
        var box = new GameObject("AfkBox", typeof(RectTransform));
        box.transform.SetParent(panel.transform, false);
        var boxImg = box.AddComponent<Image>();
        boxImg.sprite = UIShapes.GetRoundedRectWithBorderSprite();
        boxImg.type   = Image.Type.Sliced;
        boxImg.color  = new Color(0.10f, 0.16f, 0.26f, 1f);
        Center(box, Vector2.zero, new Vector2(760f, 480f));

        MakeText(box.transform, "Title", "VOCÊ AINDA ESTÁ AÍ?", 46f,
            new Vector2(0f, 165f), new Vector2(700f, 80f));

        MakeText(box.transform, "Sub", "Voltando ao menu em", 30f,
            new Vector2(0f, 70f), new Vector2(700f, 50f));

        countdownText = MakeText(box.transform, "Countdown",
            Mathf.CeilToInt(CountdownSeconds).ToString(), 110f,
            new Vector2(0f, -30f), new Vector2(400f, 150f));
        countdownText.color = new Color(1f, 0.85f, 0.2f);

        MakeText(box.transform, "Hint", "Feche este aviso para continuar jogando", 24f,
            new Vector2(0f, -150f), new Vector2(700f, 50f));

        // Botão de fechar (mesmo ícone "exit" dos demais), canto superior direito
        var closeBtn = MakeIconButton(box.transform, "BtnCloseAfk", "UISprites/exit",
            new Vector2(72f, 72f), OnDismissPressed);
        var crt = (RectTransform)closeBtn.transform;
        crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot     = new Vector2(1f, 1f);
        crt.anchoredPosition = new Vector2(-14f, -14f);
        NarrationTrigger.Attach(closeBtn, NarrationKey.Back);

        panel.SetActive(false);
    }

    // ── Helpers de UI ────────────────────────────────────────────

    private static TMP_Text MakeText(Transform parent, string name, string text, float size,
        Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        return tmp;
    }

    private static GameObject MakeIconButton(Transform parent, string name, string spritePath,
        Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        var img = go.GetComponent<Image>();
        var sprite = Resources.Load<Sprite>(spritePath);
        if (sprite != null) { img.sprite = sprite; img.color = Color.white; }
        else img.color = new Color(0.6f, 0.1f, 0.1f, 1f);
        img.preserveAspect = true;

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        return go;
    }

    private static void Stretch(GameObject go)
    {
        var r = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    private static void Center(GameObject go, Vector2 pos, Vector2 size)
    {
        var r = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }
}
