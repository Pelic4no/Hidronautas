using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// OptionsMenuUI: Controla o painel de opções do jogo.
///
/// O painel só contém Volume e Acessibilidade (a área restrita foi movida
/// para um botão "Professor" no MainMenu — ver <see cref="MainMenuUI"/>).
///
/// Os componentes da área do professor (senha + relatório) continuam aqui
/// porque as referências da cena apontam para este script. O painel é
/// reparentado para o Canvas em Start() para poder ser exibido independentemente
/// do OptionsPanel.
/// </summary>
public class OptionsMenuUI : MonoBehaviour
{
    [Header("Volume")]
    [SerializeField] private Slider sliderVolume;

    [Header("Acessibilidade")]
    [SerializeField] private Button btnAccessibility;
    [Tooltip("Imagem que muda ao ligar/desligar acessibilidade")]
    [SerializeField] private Image accessibilityIcon;
    [SerializeField] private Sprite iconAccessibilityOn;
    [SerializeField] private Sprite iconAccessibilityOff;
    // Cache do label do botão para alternar texto ON/OFF
    private TMP_Text accessibilityLabel;

    [Header("Área do Professor (acionada pelo MainMenu)")]
    [SerializeField] private Button btnRestrictedArea;            // mantido por compatibilidade — escondido em runtime
    [SerializeField] private GameObject restrictedAreaPanel;
    [SerializeField] private TMP_InputField inputPassword;
    [SerializeField] private Button btnConfirmPassword;
    [SerializeField] private TMP_Text txtPasswordError;
    [SerializeField] private Button btnStudent;                   // mantido por compatibilidade — escondido em runtime
    [SerializeField] private Button btnTeacher;                   // idem
    [SerializeField] private GameObject modeSelectionGroup;       // idem

    [Header("Relatório (modo professor)")]
    [SerializeField] private GameObject reportPanel;
    [SerializeField] private TMP_Text  txtReport;
    [SerializeField] private Button    btnGenerateReport;
    [SerializeField] private Button    btnCloseReport;

    // ScrollRect criado em runtime para o relatório poder rolar com muitos alunos.
    private ScrollRect reportScroll;

    [Header("Fechar opções")]
    [SerializeField] private Button btnClose;

    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        // Tira a área restrita do OptionsPanel para que possa ser aberta
        // independentemente (a partir do botão "Professor" no MainMenu).
        DetachRestrictedAreaFromOptions();

        // Fecha sub-painéis
        if (restrictedAreaPanel != null) restrictedAreaPanel.SetActive(false);
        if (modeSelectionGroup  != null) modeSelectionGroup.SetActive(false);
        if (reportPanel         != null) reportPanel.SetActive(false);
        if (txtPasswordError    != null) txtPasswordError.text = "";

        // Esconde o botão "Área Restrita" do menu de opções: agora a área é
        // acessível apenas via botão "Professor" no MainMenu.
        if (btnRestrictedArea != null) btnRestrictedArea.gameObject.SetActive(false);

        // Volume inicial sincronizado com o AudioManager
        if (sliderVolume != null)
        {
            sliderVolume.value = AudioManager.Instance?.GetMasterVolume() ?? 1f;
            sliderVolume.onValueChanged.AddListener(OnVolumeChanged);
        }

        // Carrega sprites de acessibilidade do Resources
        if (iconAccessibilityOn  == null) iconAccessibilityOn  = Resources.Load<Sprite>("UISprites/acessibilidade_on");
        if (iconAccessibilityOff == null) iconAccessibilityOff = Resources.Load<Sprite>("UISprites/acessibilidade_off");

        // Aplica estilo visual aos elementos do painel
        AutoStyleOptions();
        AddCloseButtonToRestrictedPanel();

        // Torna o relatório rolável (para turmas com muitos alunos)
        SetupReportScroll();

        // Listeners
        btnAccessibility?.onClick.AddListener(OnAccessibilityClicked);
        btnConfirmPassword?.onClick.AddListener(OnConfirmPasswordClicked);
        btnGenerateReport?.onClick.AddListener(OnGenerateReportClicked);
        btnCloseReport?.onClick.AddListener(() => reportPanel?.SetActive(false));
        btnClose?.onClick.AddListener(OnCloseClicked);

        // Narração de acessibilidade ao passar o mouse pelos controles do painel
        // (toca apenas se a acessibilidade estiver ligada).
        NarrationTrigger.Attach(sliderVolume?.gameObject,     NarrationKey.Volume);
        NarrationTrigger.Attach(btnAccessibility?.gameObject, NarrationKey.Accessibility);
        NarrationTrigger.Attach(btnClose?.gameObject,         NarrationKey.QuitButton); // "sair" das configurações

        UpdateAccessibilityIcon();
    }

    /// <summary>
    /// Move o RestrictedAreaPanel para fora do OptionsPanel (passa a ser irmão
    /// no Canvas). Assim ele pode ser exibido sem precisar abrir o OptionsPanel.
    /// </summary>
    private void DetachRestrictedAreaFromOptions()
    {
        if (restrictedAreaPanel == null) return;

        // OptionsMenuUI fica em um GameObject raiz (UIController), por isso
        // GetComponentInParent<Canvas>() em `this` retornaria null. Subimos
        // a partir do próprio painel, que está dentro do OptionsPanel/Canvas.
        Canvas rootCanvas = restrictedAreaPanel.GetComponentInParent<Canvas>();
        if (rootCanvas == null) return;

        var rt = restrictedAreaPanel.transform as RectTransform;
        restrictedAreaPanel.transform.SetParent(rootCanvas.transform, false);

        // Garante que ocupa a tela inteira ao ser exibido.
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 1);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// API pública para o MainMenuUI abrir a área do professor.
    /// </summary>
    public void OpenRestrictedArea()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        if (restrictedAreaPanel != null)
        {
            restrictedAreaPanel.SetActive(true);
            restrictedAreaPanel.transform.SetAsLastSibling(); // fica por cima de tudo
            modeSelectionGroup?.SetActive(false);
            reportPanel?.SetActive(false);
            if (inputPassword != null) inputPassword.text = "";
            if (txtPasswordError != null) txtPasswordError.text = "";
        }
    }

    /// <summary>
    /// Adiciona um botão "X" no canto do RestrictedAreaPanel para que o jogador
    /// possa sair (já que não está mais dentro do OptionsPanel).
    /// </summary>
    private void AddCloseButtonToRestrictedPanel()
    {
        if (restrictedAreaPanel == null) return;
        if (restrictedAreaPanel.transform.Find("BtnCloseRestricted") != null) return;

        var go = new GameObject("BtnCloseRestricted",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(restrictedAreaPanel.transform, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
        rt.pivot     = new Vector2(1, 1);
        rt.anchoredPosition = new Vector2(-20, -20);
        rt.sizeDelta = new Vector2(56, 56);

        var img = go.GetComponent<Image>();
        img.color = new Color(0.6f, 0.1f, 0.1f, 1f);

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(() => restrictedAreaPanel.SetActive(false));

        var labelGO = new GameObject("Label",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelGO.transform.SetParent(go.transform, false);
        var labelRT = labelGO.GetComponent<RectTransform>();
        labelRT.anchorMin = Vector2.zero;
        labelRT.anchorMax = Vector2.one;
        labelRT.offsetMin = labelRT.offsetMax = Vector2.zero;
        var tmp = labelGO.GetComponent<TextMeshProUGUI>();
        tmp.text = "X";
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize  = 32;
        tmp.color     = Color.white;
    }

    /// <summary>
    /// Estiliza os elementos do painel de opções:
    /// - Volume: troca o rótulo "Volume:" pelo ícone de som
    /// - Acessibilidade: botão grande, ícone grande, texto ON/OFF
    /// </summary>
    private void AutoStyleOptions()
    {
        // ── Volume: substitui o texto "Volume:" pelo ícone de som ──
        if (sliderVolume != null)
        {
            Transform panel = sliderVolume.transform.parent;
            if (panel != null)
            {
                Transform lblVolume = FindChildByName(panel, "LblVolume");
                if (lblVolume != null)
                {
                    var tmpVol = lblVolume.GetComponent<TMP_Text>();
                    if (tmpVol != null) tmpVol.enabled = false;

                    Transform iconTr = FindChildByName(lblVolume, "VolumeIcon");
                    Image iconImg;
                    if (iconTr == null)
                    {
                        var go = new GameObject("VolumeIcon",
                            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                        go.transform.SetParent(lblVolume, false);
                        iconImg = go.GetComponent<Image>();
                        iconTr  = go.transform;
                    }
                    else
                    {
                        iconImg = iconTr.GetComponent<Image>();
                        if (iconImg == null) iconImg = iconTr.gameObject.AddComponent<Image>();
                    }

                    Sprite somSprite = Resources.Load<Sprite>("UISprites/icone_som");
                    iconImg.sprite         = somSprite;
                    iconImg.color          = Color.white;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget  = false;

                    var iconRT = (RectTransform)iconTr;
                    iconRT.anchorMin = new Vector2(0.5f, 0.5f);
                    iconRT.anchorMax = new Vector2(0.5f, 0.5f);
                    iconRT.pivot     = new Vector2(0.5f, 0.5f);
                    iconRT.anchoredPosition = Vector2.zero;
                    iconRT.sizeDelta        = new Vector2(40f, 40f);
                }
            }
        }

        // ── Acessibilidade: botão maior + ícone maior + texto ON/OFF ──
        if (btnAccessibility != null)
        {
            // Aumenta o botão e centraliza no painel
            var btnRT = (RectTransform)btnAccessibility.transform;
            btnRT.sizeDelta        = new Vector2(440f, 110f);
            btnRT.anchoredPosition = new Vector2(0f, 30f); // sobe um pouco, agora que o BtnRestrictedArea sumiu

            // Fundo azul (cor base do botão)
            Color blueFill = new Color(0.18f, 0.45f, 0.82f, 1f);
            var bgImg = btnAccessibility.GetComponent<Image>();
            if (bgImg != null) bgImg.color = Color.white;
            var colors = btnAccessibility.colors;
            colors.normalColor      = blueFill;
            colors.highlightedColor = LightenColor(blueFill, 0.15f);
            colors.pressedColor     = DarkenColor(blueFill, 0.20f);
            colors.selectedColor    = blueFill;
            colors.disabledColor    = new Color(blueFill.r * 0.5f, blueFill.g * 0.5f, blueFill.b * 0.5f, 0.6f);
            colors.colorMultiplier  = 1f;
            btnAccessibility.colors = colors;

            // Label maior (fonte 30), alinhado à esquerda, com folga p/ o ícone à direita.
            // O texto exato ("Acessibilidade  ON" ou "  OFF") é definido em UpdateAccessibilityIcon.
            var label = FindChildByName(btnAccessibility.transform, "Label");
            if (label != null)
            {
                var tmp = label.GetComponent<TMP_Text>();
                if (tmp != null)
                {
                    tmp.alignment = TextAlignmentOptions.Left;
                    tmp.fontSize  = 30f;
                    accessibilityLabel = tmp;
                }
                var labelRT = (RectTransform)label;
                labelRT.anchorMin = new Vector2(0f, 0f);
                labelRT.anchorMax = new Vector2(1f, 1f);
                labelRT.offsetMin = new Vector2(28f, 0f);
                labelRT.offsetMax = new Vector2(-100f, 0f); // espaço para o ícone maior à direita
            }

            // Ícone maior à direita
            Transform a11yIconTr = FindChildByName(btnAccessibility.transform, "A11yIcon");
            if (a11yIconTr == null)
            {
                var go = new GameObject("A11yIcon",
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(btnAccessibility.transform, false);
                accessibilityIcon = go.GetComponent<Image>();
                a11yIconTr = go.transform;
            }
            else if (accessibilityIcon == null)
            {
                accessibilityIcon = a11yIconTr.GetComponent<Image>();
                if (accessibilityIcon == null)
                    accessibilityIcon = a11yIconTr.gameObject.AddComponent<Image>();
            }
            accessibilityIcon.color          = Color.white;
            accessibilityIcon.preserveAspect = true;
            accessibilityIcon.raycastTarget  = false;

            var a11yRT = (RectTransform)a11yIconTr;
            a11yRT.anchorMin = new Vector2(1f, 0.5f);
            a11yRT.anchorMax = new Vector2(1f, 0.5f);
            a11yRT.pivot     = new Vector2(1f, 0.5f);
            a11yRT.anchoredPosition = new Vector2(-16f, 0f);
            a11yRT.sizeDelta        = new Vector2(76f, 76f);
            a11yIconTr.SetAsLastSibling();
        }
    }

    private static Transform FindChildByName(Transform parent, string name)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (child.name == name) return child;
        }
        return null;
    }

    private static Color LightenColor(Color c, float amount)
    {
        return new Color(
            Mathf.Clamp01(c.r + amount),
            Mathf.Clamp01(c.g + amount),
            Mathf.Clamp01(c.b + amount),
            c.a);
    }

    private static Color DarkenColor(Color c, float amount)
    {
        return new Color(
            Mathf.Clamp01(c.r - amount),
            Mathf.Clamp01(c.g - amount),
            Mathf.Clamp01(c.b - amount),
            c.a);
    }

    // ── Callbacks ────────────────────────────────────────────────

    private void OnVolumeChanged(float value)
    {
        AudioManager.Instance?.SetMasterVolume(value);
    }

    private void OnCloseClicked()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        // OptionsMenuUI vive no UIController, então `gameObject` não é o painel.
        // Fecha o pai do BtnClose (= OptionsPanel) para não derrubar o controller.
        GameObject panel = (btnClose != null && btnClose.transform.parent != null)
            ? btnClose.transform.parent.gameObject
            : gameObject;
        panel.SetActive(false);
    }

    private void OnAccessibilityClicked()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        bool current = AudioManager.Instance?.IsNarrationEnabled() ?? true;
        AudioManager.Instance?.SetNarrationEnabled(!current);
        UpdateAccessibilityIcon();
    }

    private void OnConfirmPasswordClicked()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        string pwd = inputPassword != null ? inputPassword.text : "";

        if (GameManager.Instance != null && GameManager.Instance.CheckTeacherPassword(pwd))
        {
            // Senha correta → entra direto no modo professor e abre o relatório.
            // (A seleção Estudante/Professor foi removida — o botão "Professor"
            //  já implica modo professor.)
            if (txtPasswordError != null) txtPasswordError.text = "";
            GameManager.Instance?.SetViewMode(GameManager.ViewMode.Teacher);
            restrictedAreaPanel?.SetActive(false);
            if (reportPanel != null)
            {
                reportPanel.SetActive(true);
                reportPanel.transform.SetAsLastSibling();
            }
            if (txtReport != null) txtReport.text = "Clique em 'Gerar Relatório' para ver os dados.";
        }
        else
        {
            if (txtPasswordError != null) txtPasswordError.text = "Senha incorreta!";
        }
    }

    private void OnGenerateReportClicked()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        if (txtReport == null) return;

        var players = GameManager.Instance?.GetAllPlayersData();
        if (players == null || players.Count == 0)
        {
            txtReport.text = "Nenhum jogador registrado nesta sessão.";
            return;
        }

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("=== RELATÓRIO DE ALUNOS ===\n");
        foreach (var p in players)
        {
            sb.AppendLine($"Jogador: {p.PlayerName}");
            sb.AppendLine($"Status: {p.GetStatusText()}   |   Estrelas no total: {p.TotalStars}");

            for (int phase = 1; phase <= 3; phase++)
            {
                var r = p.GetPhaseResult(phase);
                if (r != null && r.Completed)
                {
                    sb.AppendLine(
                        $"   Fase {phase}: completou - {r.Stars} estrela(s), tempo {FormatTime(r.TimeSeconds)}, " +
                        $"{r.Mistakes} erro(s), dica: {(r.HintUsed ? "sim" : "não")}");
                }
                else
                {
                    sb.AppendLine($"   Fase {phase}: não completou");
                }
            }

            sb.AppendLine("──────────────────────");
        }
        txtReport.text = sb.ToString();

        // Recalcula o layout do texto e volta a rolagem ao topo.
        Canvas.ForceUpdateCanvases();
        if (reportScroll != null) reportScroll.verticalNormalizedPosition = 1f;
    }

    /// <summary>Formata segundos como "Mmin SSs" (ou "Ss" se menos de 1 minuto).</summary>
    private static string FormatTime(float seconds)
    {
        int total = Mathf.RoundToInt(seconds);
        int m = total / 60;
        int s = total % 60;
        return m > 0 ? $"{m}min {s:00}s" : $"{s}s";
    }

    /// <summary>
    /// Envolve o txtReport em um ScrollRect (viewport mascarado + ContentSizeFitter)
    /// para o relatório rolar verticalmente quando houver muitos alunos. Mantém o
    /// texto no mesmo lugar onde estava na cena.
    /// </summary>
    private void SetupReportScroll()
    {
        if (txtReport == null || reportScroll != null) return;

        var textRT = txtReport.rectTransform;
        Transform parent = textRT.parent;
        if (parent == null) return;

        // Posição/tamanho atuais do texto → o ScrollView ocupa o mesmo espaço.
        Vector2 aMin = textRT.anchorMin, aMax = textRT.anchorMax, piv = textRT.pivot;
        Vector2 pos  = textRT.anchoredPosition, size = textRT.sizeDelta;
        int siblingIndex = textRT.GetSiblingIndex();

        var scrollGO = new GameObject("ReportScrollView", typeof(RectTransform));
        scrollGO.transform.SetParent(parent, false);
        scrollGO.transform.SetSiblingIndex(siblingIndex);
        var scrollRT = (RectTransform)scrollGO.transform;
        scrollRT.anchorMin = aMin; scrollRT.anchorMax = aMax; scrollRT.pivot = piv;
        scrollRT.anchoredPosition = pos; scrollRT.sizeDelta = size;
        reportScroll = scrollGO.AddComponent<ScrollRect>();
        reportScroll.horizontal       = false;
        reportScroll.vertical         = true;
        reportScroll.movementType     = ScrollRect.MovementType.Clamped;
        reportScroll.scrollSensitivity = 30f;

        // Viewport com máscara
        var viewportGO = new GameObject("Viewport", typeof(RectTransform));
        viewportGO.transform.SetParent(scrollGO.transform, false);
        var viewportRT = (RectTransform)viewportGO.transform;
        viewportRT.anchorMin = Vector2.zero; viewportRT.anchorMax = Vector2.one;
        viewportRT.offsetMin = Vector2.zero; viewportRT.offsetMax = Vector2.zero;
        viewportRT.pivot = new Vector2(0f, 1f);
        var vpImg = viewportGO.AddComponent<Image>();
        vpImg.color = new Color(0f, 0f, 0f, 0f);   // invisível, mas captura o arraste
        vpImg.raycastTarget = true;
        viewportGO.AddComponent<RectMask2D>();

        // Conteúdo = o próprio txtReport reparentado, com altura automática.
        textRT.SetParent(viewportGO.transform, false);
        textRT.anchorMin = new Vector2(0f, 1f);
        textRT.anchorMax = new Vector2(1f, 1f);
        textRT.pivot     = new Vector2(0.5f, 1f);
        textRT.anchoredPosition = Vector2.zero;
        textRT.sizeDelta = Vector2.zero;
        txtReport.alignment = TextAlignmentOptions.TopLeft;
        txtReport.margin = new Vector4(14f, 10f, 14f, 10f);
        var fitter = txtReport.gameObject.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = txtReport.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;

        reportScroll.viewport = viewportRT;
        reportScroll.content  = textRT;
    }

    // ── Helpers ──────────────────────────────────────────────────

    private void UpdateAccessibilityIcon()
    {
        bool on = AudioManager.Instance?.IsNarrationEnabled() ?? true;
        if (accessibilityIcon != null)
            accessibilityIcon.sprite = on ? iconAccessibilityOn : iconAccessibilityOff;
        if (accessibilityLabel != null)
            accessibilityLabel.text = on ? "Acessibilidade  ON" : "Acessibilidade  OFF";
    }
}
