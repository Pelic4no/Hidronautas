using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Phase3Manager: Gerencia a Fase 3 — Quiz com 3 subfases.
///
/// FLUXO:
/// - 3 subfases sequenciais, cada uma com:
///   1 imagem principal no quadro superior.
///   4 opções de imagem abaixo.
/// - Penalidade: errar reduz 1 estrela (mín. 1).
/// - Dica: liberada 1 vez na fase inteira → botão desaparece após uso.
///
/// SUBFASE 1: [IMAGEM_GELO] em cima, 4 opções (1 correta = [IMAGEM_CORRETA])
/// SUBFASE 2: [IMAGEM_VAPOR] em cima, 4 opções (1 correta = [IMAGEM_CORRETA2])
/// SUBFASE 3: [IMAGEM_AGUA] em cima, 4 opções (1 correta = [IMAGEM_CORRETA3])
///
/// ESTRUTURA DA CENA "Phase3":
/// - Canvas
///   - TxtInstruction          ← "ESCOLHA A IMAGEM CORRETA" - TMP_Text
///   - TxtSubphase             ← "1 / 3" - TMP_Text
///   - MainQuestionImage       ← Imagem principal da subfase - Image
///   - OptionsGrid             ← Grid com 4 opções - GridLayoutGroup
///     - Option0..3            ← QuizOption (Image + Button + QuizOption script)
///   - ResultFeedback          ← Feedback temporário (certo/errado) - TMP_Text
///   - HUDPrefab               ← HUD com barra de tempo + botão dica
/// </summary>
public class Phase3Manager : MonoBehaviour
{
    // ── Referências de UI ────────────────────────────────────────
    [Header("UI")]
    [SerializeField] private Image    mainQuestionImage;
    [SerializeField] private TMP_Text txtSubphase;
    [SerializeField] private TMP_Text txtResultFeedback;

    [Header("Opções")]
    [SerializeField] private QuizOption option0;
    [SerializeField] private QuizOption option1;
    [SerializeField] private QuizOption option2;
    [SerializeField] private QuizOption option3;

    // ── HUD ──────────────────────────────────────────────────────
    [Header("HUD")]
    [SerializeField] private HUDController hud;

    // ── Sprites (autoload de Resources/Phase1Sprites) ────────────
    // Os campos do Inspector são opcionais: se preenchidos, sobrescrevem o autoload.
    [Header("Imagens das Perguntas (opcional — autoload)")]
    [SerializeField] private Sprite questionSprite1;   // GELO
    [SerializeField] private Sprite questionSprite2;   // ÁGUA
    [SerializeField] private Sprite questionSprite3;   // VAPOR

    [Header("Opções Subfase 1 (GELO ⇒ EX_GELO; erradas: VAPOR/ÁGUA/EX_ÁGUA)")]
    [SerializeField] private Sprite s1Wrong0;   // VAPOR
    [SerializeField] private Sprite s1Correct;  // EX_GELO
    [SerializeField] private Sprite s1Wrong1;   // ÁGUA
    [SerializeField] private Sprite s1Wrong2;   // EX_ÁGUA

    [Header("Opções Subfase 2 (ÁGUA ⇒ EX_ÁGUA; erradas: EX_VAPOR/GELO/EX_GELO)")]
    [SerializeField] private Sprite s2Wrong0;   // EX_VAPOR
    [SerializeField] private Sprite s2Wrong1;   // GELO
    [SerializeField] private Sprite s2Correct;  // EX_ÁGUA
    [SerializeField] private Sprite s2Wrong2;   // EX_GELO

    [Header("Opções Subfase 3 (VAPOR ⇒ EX_VAPOR; erradas: EX_ÁGUA/EX_GELO/GELO)")]
    [SerializeField] private Sprite s3Correct;  // EX_VAPOR
    [SerializeField] private Sprite s3Wrong0;   // EX_ÁGUA
    [SerializeField] private Sprite s3Wrong1;   // EX_GELO
    [SerializeField] private Sprite s3Wrong2;   // GELO

    private const string SpritesResourcePath = "Phase1Sprites/";

    // ── Estado ───────────────────────────────────────────────────
    private int currentSubphase   = 1;
    private int totalSubphases     = 3;
    private bool waitingNextSubphase = false;
    private bool hintUsed = false;   // se a dica foi usada na fase (para o relatório)

    // Mapeia cada sprite à sua narração de acessibilidade. Como as opções e a
    // imagem principal trocam de sprite a cada subfase, a chave do NarrationTrigger
    // é atualizada junto com o sprite (ver ApplyNarration).
    private Dictionary<Sprite, NarrationKey> spriteNarration;

    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        // Cada fase tem tempo e pontuação próprios — o timer da Fase 3 vale para
        // as 3 subfases (uma única pontuação geral) e é iniciado uma única vez aqui.
        ScoreManager.Instance?.StartTimer();

        if (txtResultFeedback != null) txtResultFeedback.text = "";

        // Carrega sprites de Resources/Phase1Sprites se não atribuídos no Inspector
        LoadSpritesFromResources();

        // Mapeia cada sprite à narração correspondente (mesmas imagens da Fase 1)
        BuildSpriteNarrationMap();

        // Esconde os textos placeholder ("Label" filhos) das opções e da pergunta principal
        HideSceneLabels();

        // Configura dica no HUD (UMA dica por fase; depois abre o vídeo)
        hud?.SetHintCallback(ShowHint);

        // Inicia na subfase 1
        LoadSubphase(1);

        // Quadro com o ícone de vídeo, exibido quando a dica já foi usada
        BuildHintVideoQuadro();

        // Cria e exibe o quadro de vídeo introdutório da fase
        SetupIntroVideo();
    }

    // ── Carregamento de Sprites ──────────────────────────────────

    /// <summary>
    /// Carrega cada sprite de Assets/Resources/Phase1Sprites/ se ainda não estiver
    /// atribuído. Subfase 1 = GELO, 2 = ÁGUA, 3 = VAPOR (conforme spec).
    /// </summary>
    private void LoadSpritesFromResources()
    {
        Sprite gelo        = LoadFirstSprite("imagem_gelo");
        Sprite agua        = LoadFirstSprite("imagem_agua");
        Sprite vapor       = LoadFirstSprite("imagem_vapor");
        Sprite exGelo      = LoadFirstSprite("exemplo_gelo");
        Sprite exAgua      = LoadFirstSprite("exemplo_agua");
        Sprite exVapor     = LoadFirstSprite("exemplo_vapor");

        // Subfase 1: pergunta GELO, certa EX_GELO, erradas VAPOR/ÁGUA/EX_ÁGUA
        if (questionSprite1 == null) questionSprite1 = gelo;
        if (s1Wrong0        == null) s1Wrong0        = vapor;
        if (s1Correct       == null) s1Correct       = exGelo;
        if (s1Wrong1        == null) s1Wrong1        = agua;
        if (s1Wrong2        == null) s1Wrong2        = exAgua;

        // Subfase 2: pergunta ÁGUA, certa EX_ÁGUA, erradas EX_VAPOR/GELO/EX_GELO
        if (questionSprite2 == null) questionSprite2 = agua;
        if (s2Wrong0        == null) s2Wrong0        = exVapor;
        if (s2Wrong1        == null) s2Wrong1        = gelo;
        if (s2Correct       == null) s2Correct       = exAgua;
        if (s2Wrong2        == null) s2Wrong2        = exGelo;

        // Subfase 3: pergunta VAPOR, certa EX_VAPOR, erradas EX_ÁGUA/EX_GELO/GELO
        if (questionSprite3 == null) questionSprite3 = vapor;
        if (s3Correct       == null) s3Correct       = exVapor;
        if (s3Wrong0        == null) s3Wrong0        = exAgua;
        if (s3Wrong1        == null) s3Wrong1        = exGelo;
        if (s3Wrong2        == null) s3Wrong2        = gelo;
    }

    private static Sprite LoadFirstSprite(string fileName)
    {
        string path = SpritesResourcePath + fileName;
        var single = Resources.Load<Sprite>(path);
        if (single != null) return single;

        var all = Resources.LoadAll<Sprite>(path);
        if (all != null && all.Length > 0) return all[0];

        Debug.LogWarning($"[Phase3Manager] Sprite não encontrado em Resources/{path}");
        return null;
    }

    // ── Narração de Acessibilidade ───────────────────────────────

    /// <summary>
    /// Associa cada sprite (as mesmas 6 imagens da Fase 1) à sua chave de narração.
    /// questionSprite1/2/3 = gelo/água/vapor; s1/2/3Correct = exemplos gelo/água/vapor.
    /// </summary>
    private void BuildSpriteNarrationMap()
    {
        spriteNarration = new Dictionary<Sprite, NarrationKey>();
        AddNarration(questionSprite1, NarrationKey.Phase1Ice);       // cubo de gelo
        AddNarration(questionSprite2, NarrationKey.Phase1Water);     // gota d'água
        AddNarration(questionSprite3, NarrationKey.Phase1Kettle);    // chaleira (vapor)
        AddNarration(s1Correct,       NarrationKey.Phase1Snowflake); // floco de neve (ex. gelo)
        AddNarration(s2Correct,       NarrationKey.Phase1River);     // rio (ex. água)
        AddNarration(s3Correct,       NarrationKey.Phase1Cloud);     // nuvem (ex. vapor)
    }

    private void AddNarration(Sprite sprite, NarrationKey key)
    {
        if (sprite != null) spriteNarration[sprite] = key;
    }

    /// <summary>
    /// Atualiza o NarrationTrigger de um GameObject para narrar o sprite atual.
    /// Chamado a cada subfase, pois o mesmo objeto exibe imagens diferentes.
    /// </summary>
    private void ApplyNarration(GameObject go, Sprite sprite)
    {
        if (go == null || sprite == null || spriteNarration == null) return;
        if (spriteNarration.TryGetValue(sprite, out var key))
            NarrationTrigger.Attach(go, key);
    }

    /// <summary>
    /// Esconde os filhos de placeholder ("Label" e "QuestionLabel" — TextMeshPro
    /// com texto baked, como "[PERGUNTA]") das opções e da imagem principal,
    /// para que apenas o sprite apareça por baixo.
    /// </summary>
    private void HideSceneLabels()
    {
        HideLabelChild(mainQuestionImage != null ? mainQuestionImage.transform : null);
        HideLabelChild(option0?.transform);
        HideLabelChild(option1?.transform);
        HideLabelChild(option2?.transform);
        HideLabelChild(option3?.transform);
    }

    private static void HideLabelChild(Transform parent)
    {
        if (parent == null) return;
        foreach (string childName in new[] { "Label", "QuestionLabel" })
        {
            var labelT = parent.Find(childName);
            if (labelT != null) labelT.gameObject.SetActive(false);
        }
    }

    // ── Carregamento de Subfase ───────────────────────────────────

    private void LoadSubphase(int subphase)
    {
        currentSubphase = subphase;
        waitingNextSubphase = false;

        // Atualiza indicador "1 / 3"
        if (txtSubphase != null) txtSubphase.text = $"{subphase} / {totalSubphases}";
        if (txtResultFeedback != null) txtResultFeedback.text = "";

        // Configura imagem principal e opções conforme a subfase
        switch (subphase)
        {
            case 1: LoadSubphaseData(questionSprite1, s1Wrong0, s1Correct, s1Wrong1, s1Wrong2, 1); break;
            case 2: LoadSubphaseData(questionSprite2, s2Wrong0, s2Wrong1, s2Correct, s2Wrong2, 2); break;
            case 3: LoadSubphaseData(questionSprite3, s3Correct, s3Wrong0, s3Wrong1, s3Wrong2, 0); break;
        }
    }

    /// <summary>
    /// Configura os sprites e a opção correta.
    /// correctIndex: qual das opções (0–3) é a correta.
    /// </summary>
    private void LoadSubphaseData(Sprite question,
        Sprite opt0, Sprite opt1, Sprite opt2, Sprite opt3, int correctIndex)
    {
        // Imagem principal
        if (mainQuestionImage != null && question != null)
        {
            // Cartão de fundo + ícone por cima (destaca a imagem sobre o cenário).
            mainQuestionImage.sprite          = UIShapes.GetRoundedRectSprite();
            mainQuestionImage.type            = Image.Type.Sliced;
            mainQuestionImage.color           = Color.black;   // fundo preto realça a imagem
            mainQuestionImage.preserveAspect  = false;
            mainQuestionImage.raycastTarget   = true;  // necessário para o hover da narração
            SetChildIcon(mainQuestionImage.transform, question);
            ApplyNarration(mainQuestionImage.gameObject, question);
        }

        // Configura as 4 opções
        QuizOption[] options = { option0, option1, option2, option3 };
        Sprite[]     sprites = { opt0,    opt1,    opt2,    opt3    };

        for (int i = 0; i < options.Length; i++)
        {
            if (options[i] == null) continue;
            options[i].SetupOption(sprites[i], i == correctIndex);
            options[i].ResetVisual();
            options[i].SetInteractable(true);
            options[i].SetClickCallback(OnOptionClicked);

            // Aplica visualmente o sprite no Image da opção (cor branca + preserveAspect)
            ApplyOptionVisual(options[i], sprites[i]);

            // Atualiza a narração da opção para o sprite desta subfase
            ApplyNarration(options[i].gameObject, sprites[i]);
        }
    }

    /// <summary>
    /// Garante que o sprite preencha o quadrado da opção mantendo proporção e sem
    /// tinta residual da cor baked na cena.
    /// </summary>
    private static void ApplyOptionVisual(QuizOption option, Sprite sprite)
    {
        if (option == null || sprite == null) return;

        // Fundo: cartão branco arredondado (o feedback certo/errado colore o cartão).
        var img = option.GetComponent<Image>();
        if (img != null)
        {
            img.sprite         = UIShapes.GetRoundedRectSprite();
            img.type           = Image.Type.Sliced;
            img.color          = Color.black;   // fundo preto realça o ícone
            img.preserveAspect = false;
        }
        SetChildIcon(option.transform, sprite);
    }

    /// <summary>Cria/atualiza um filho "Icon" com o sprite, por cima do cartão de fundo.</summary>
    private static void SetChildIcon(Transform parent, Sprite sprite)
    {
        if (parent == null || sprite == null) return;
        var iconTr = parent.Find("Icon") as RectTransform;
        Image iconImg;
        if (iconTr == null)
        {
            var go = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            iconTr = (RectTransform)go.transform;
            iconTr.anchorMin = Vector2.zero; iconTr.anchorMax = Vector2.one;
            iconTr.offsetMin = new Vector2(14f, 14f);
            iconTr.offsetMax = new Vector2(-14f, -14f);
            iconImg = go.GetComponent<Image>();
        }
        else iconImg = iconTr.GetComponent<Image>();

        if (iconImg != null)
        {
            iconImg.sprite         = sprite;
            iconImg.color          = Color.white;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget  = false;
        }
    }

    // ── Resposta do Jogador ──────────────────────────────────────

    private void OnOptionClicked(QuizOption clicked)
    {
        if (waitingNextSubphase) return;

        // Desativa todas as opções enquanto processa
        SetAllOptionsInteractable(false);

        if (clicked.IsCorrectAnswer)
        {
            // Correto!
            AudioManager.Instance?.PlaySFX(SFXType.Correct);
            clicked.ShowCorrect();
            if (txtResultFeedback != null) txtResultFeedback.text = "Correto!";
            StartCoroutine(AdvanceAfterDelay(1.2f));
        }
        else
        {
            // Errado → conta como erro (a cada 3, a barra cai e perde 1 estrela)
            AudioManager.Instance?.PlaySFX(SFXType.Wrong);
            clicked.ShowWrong();
            ScoreManager.Instance?.RegisterMistake();

            if (txtResultFeedback != null) txtResultFeedback.text = "Tente novamente!";

            // NÃO revela a resposta certa ao errar — o jogador deve tentar de novo.
            // (A resposta só é destacada quando o jogador usa a dica.)

            // Aguarda e reativa as opções para tentar novamente
            StartCoroutine(ReactivateOptionsAfterDelay(1.2f));
        }
    }

    private void ShowCorrectOptionHighlight()
    {
        foreach (var opt in new[] { option0, option1, option2, option3 })
        {
            if (opt != null && opt.IsCorrectAnswer)
                opt.ShowCorrect();
        }
    }

    private void SetAllOptionsInteractable(bool interactable)
    {
        foreach (var opt in new[] { option0, option1, option2, option3 })
            opt?.SetInteractable(interactable);
    }

    private IEnumerator AdvanceAfterDelay(float delay)
    {
        waitingNextSubphase = true;
        yield return new WaitForSeconds(delay);

        if (currentSubphase < totalSubphases)
        {
            LoadSubphase(currentSubphase + 1);
        }
        else
        {
            // Todas as subfases concluídas → fase completa
            StartCoroutine(CompletePhase());
        }
    }

    private IEnumerator ReactivateOptionsAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        // Reseta visuais
        foreach (var opt in new[] { option0, option1, option2, option3 })
        {
            opt?.ResetVisual();
            opt?.SetInteractable(true);
        }
        if (txtResultFeedback != null) txtResultFeedback.text = "";
    }

    private IEnumerator CompletePhase()
    {
        int stars    = ScoreManager.Instance?.StopAndGetStars() ?? 1;
        float time   = ScoreManager.Instance?.GetElapsedTime() ?? 0f;
        int mistakes = ScoreManager.Instance?.GetTotalMistakes() ?? 0;
        GameManager.Instance?.CompletePhase(3, stars, time, mistakes, hintUsed);

        AudioManager.Instance?.PlaySFX(SFXType.PhaseComplete);

        yield return new WaitForSeconds(1.5f);

        GameManager.Instance?.GoToResult();
    }

    // ── Dica ─────────────────────────────────────────────────────

    private void ShowHint()
    {
        if (!hintUsed)
        {
            // ÚNICA dica da fase: destaca a resposta correta da subfase atual.
            hintUsed = true;
            ShowCorrectOptionHighlight();
            StartCoroutine(HideHintHighlightAfterDelay(2f));
        }
        else if (hintVideoPanel != null)
        {
            // Dica já usada → abre o quadro com o ícone de vídeo (como nas outras fases).
            hintVideoPanel.SetActive(true);
            hintVideoPanel.transform.SetAsLastSibling();
        }
    }

    private IEnumerator HideHintHighlightAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        foreach (var opt in new[] { option0, option1, option2, option3 })
            opt?.ResetVisual();
    }

    // ── Vídeo (quadro construído em runtime) ─────────────────────

    private PhaseVideoController videoController;

    private void SetupIntroVideo()
    {
        videoController = PhaseVideoController.Create("Videos/VideoFase3", OnVideoClosed);
        ShowVideoQuadro();
    }

    /// <summary>Pausa o timer e mostra o quadro de vídeo por cima da fase.</summary>
    private void ShowVideoQuadro()
    {
        if (videoController == null) return;
        ScoreManager.Instance?.PauseTimer();
        videoController.Show();
    }

    /// <summary>Chamado quando o jogador fecha o quadro de vídeo: retoma a fase.</summary>
    private void OnVideoClosed()
    {
        ScoreManager.Instance?.ResumeTimer();
    }

    // ── Quadro de vídeo da dica (após a dica ser usada) ──────────

    private GameObject hintVideoPanel;

    /// <summary>
    /// Monta um quadro modal contendo o botão de play azul (ícone de vídeo) e um
    /// botão de fechar. É exibido quando o jogador clica na dica DEPOIS de já ter
    /// usado a única dica da fase — para poder assistir ao vídeo da fase 3.
    /// </summary>
    private void BuildHintVideoQuadro()
    {
        var canvas = PhaseVideoController.FindMainCanvas();
        if (canvas == null) return;

        hintVideoPanel = NewUI("HintVideoPanel", canvas.transform);
        var bg = hintVideoPanel.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.85f);
        var bgRT = (RectTransform)hintVideoPanel.transform;
        bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = bgRT.offsetMax = Vector2.zero;

        var box = NewUI("Box", hintVideoPanel.transform);
        var boxImg = box.AddComponent<Image>();
        boxImg.sprite = UIShapes.GetRoundedRectWithBorderSprite();
        boxImg.type   = Image.Type.Sliced;
        boxImg.color  = new Color(0.10f, 0.16f, 0.26f, 1f);
        SetCenter((RectTransform)box.transform, Vector2.zero, new Vector2(520f, 420f));

        var titleGO = NewUI("Title", box.transform);
        var title = titleGO.AddComponent<TextMeshProUGUI>();
        title.text = "Assistir o vídeo da fase";
        title.fontSize = 30; title.alignment = TextAlignmentOptions.Center;
        title.color = Color.white; title.raycastTarget = false;
        SetCenter((RectTransform)titleGO.transform, new Vector2(0f, 150f), new Vector2(470f, 80f));

        PhaseVideoController.CreateBluePlayButton(
            box.transform, new Vector2(0f, -25f), new Vector2(180f, 180f), OnHintPlayPressed);

        var close = PhaseVideoController.CreateCloseButton(box.transform, new Vector2(64f, 64f), OnHintQuadroClose);
        var crt = (RectTransform)close.transform;
        crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot     = new Vector2(1f, 1f);
        crt.anchoredPosition = new Vector2(-14f, -14f);

        hintVideoPanel.SetActive(false);
    }

    private void OnHintPlayPressed()
    {
        if (hintVideoPanel != null) hintVideoPanel.SetActive(false);
        ShowVideoQuadro();
    }

    private void OnHintQuadroClose()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        if (hintVideoPanel != null) hintVideoPanel.SetActive(false);
    }

    private static GameObject NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void SetCenter(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }
}
