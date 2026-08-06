using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUDController: Controla a interface de jogo em tempo real.
/// Exibe a barra de tempo vermelha dividida em 3 segmentos com estrelas.
///
/// ESTRUTURA DO HUD (Prefab HUD, instanciado em cada cena de fase):
/// - HUDCanvas (Canvas - Screen Space Overlay)
///   - TimeBarBackground       ← Imagem de fundo da barra (marrom como na IMAGEM 2)
///   - TimeBarFill             ← Imagem de preenchimento vermelho - Image (Filled, Horizontal)
///   - StarLeft                ← Estrela esquerda  (1/3 da barra) - Image
///   - StarCenter              ← Estrela central   (2/3 da barra) - Image
///   - StarRight               ← Estrela direita   (3/3 da barra) - Image
///   - BtnHint                 ← Botão "?" lateral - Button
///
/// A barra é preenchida da direita para a esquerda conforme o tempo diminui.
/// Cada terço da barra corresponde a 30s (uma estrela).
/// </summary>
public class HUDController : MonoBehaviour
{
    [Header("Barra de Tempo")]
    [Tooltip("Image com FillMethod = Horizontal e FillOrigin = Right para diminuir da direita")]
    [SerializeField] private Image timeBarFill;

    [Header("Estrelas (imagens)")]
    [Tooltip("Ícone de estrela preenchida")]
    [SerializeField] private Sprite starFilledSprite;   // TODO: adicionar sprite de estrela cheia
    [Tooltip("Ícone de estrela vazia")]
    [SerializeField] private Sprite starEmptySprite;    // TODO: adicionar sprite de estrela vazia

    [SerializeField] private Image starLeft;
    [SerializeField] private Image starCenter;
    [SerializeField] private Image starRight;

    [Header("Botão de Dica")]
    [SerializeField] private Button btnHint;

    // Referência ao gerenciador da fase atual (definida por cada fase)
    private System.Action onHintCallback;

    // ─────────────────────────────────────────────────────────────
    private void OnEnable()
    {
        // Inscreve nos eventos do ScoreManager
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.OnTimeChanged.AddListener(UpdateTimeBar);
            ScoreManager.Instance.OnStarsChanged.AddListener(UpdateStars);
        }

        btnHint?.onClick.AddListener(OnHintClicked);
    }

    private void OnDisable()
    {
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.OnTimeChanged.RemoveListener(UpdateTimeBar);
            ScoreManager.Instance.OnStarsChanged.RemoveListener(UpdateStars);
        }
    }

    private void Start()
    {
        // Carrega sprites de Resources se não foram atribuídos no Inspector
        if (starFilledSprite == null) starFilledSprite = Resources.Load<Sprite>("UISprites/estrela");
        if (starEmptySprite  == null) starEmptySprite  = Resources.Load<Sprite>("UISprites/estrela_vazia");

        AutoStyleHUD();

        // Estado inicial
        if (ScoreManager.Instance != null)
        {
            UpdateTimeBar(ScoreManager.Instance.TimeFill);
            UpdateStars(ScoreManager.Instance.CurrentStars);
        }
        else
        {
            // Sem ScoreManager ainda — pelo menos popula as estrelas (todas cheias por padrão)
            UpdateStars(3);
        }
    }

    /// <summary>
    /// Estiliza os elementos do HUD em runtime:
    /// - Reposiciona o HUD no canto inferior esquerdo, ocupando ~1/4 da largura.
    /// - Estrelas: remove o "★" sobreposto, limpa o tint amarelo e dispõe no topo.
    /// - Botão de dica: reparentado ao Canvas (canto superior direito) sem o "?".
    /// - Barra de tempo: borda preta arredondada, posicionada na parte inferior do HUD.
    /// </summary>
    private void AutoStyleHUD()
    {
        // ── Reposiciona o container HUD: canto inferior esquerdo, 1/4 da largura ──
        RectTransform hudRT = transform as RectTransform;
        if (hudRT != null)
        {
            hudRT.anchorMin = new Vector2(0f, 0f);
            hudRT.anchorMax = new Vector2(0.25f, 0f);
            hudRT.pivot     = new Vector2(0f, 0f);
            // 24px de folga das bordas esquerda/inferior; topo a 134 (altura ≈ 110)
            hudRT.offsetMin = new Vector2(24f, 24f);
            hudRT.offsetMax = new Vector2(-12f, 134f);
        }

        // ── Estrelas: 3 ícones no topo do HUD, distribuídos ──
        StyleStar(starLeft,   0.18f);
        StyleStar(starCenter, 0.50f);
        StyleStar(starRight,  0.82f);

        // ── Botão de dica: tira do HUD e fixa no canto superior direito do Canvas ──
        if (btnHint != null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null && btnHint.transform.parent != canvas.transform)
                btnHint.transform.SetParent(canvas.transform, false);

            var btnRT = (RectTransform)btnHint.transform;
            btnRT.anchorMin = new Vector2(1f, 1f);
            btnRT.anchorMax = new Vector2(1f, 1f);
            btnRT.pivot     = new Vector2(1f, 1f);
            btnRT.anchoredPosition = new Vector2(-20f, -20f);
            btnRT.sizeDelta        = new Vector2(96f, 96f);   // maior, para se destacar

            // Fundo colorido arredondado (ressalta o botão sobre o cenário)
            var hintImg = btnHint.GetComponent<Image>();
            if (hintImg != null)
            {
                hintImg.sprite = UIShapes.GetRoundedRectWithBorderSprite();
                hintImg.type   = Image.Type.Sliced;
                hintImg.color  = new Color(1f, 0.62f, 0.05f);   // laranja vibrante
                hintImg.preserveAspect = false;
            }
            // Garante que o fundo laranja apareça sem multiplicação estranha de cor
            var hintColors = btnHint.colors;
            hintColors.normalColor      = Color.white;
            hintColors.highlightedColor = new Color(0.9f, 0.9f, 0.9f);
            hintColors.pressedColor     = new Color(0.78f, 0.78f, 0.78f);
            hintColors.selectedColor    = Color.white;
            btnHint.colors = hintColors;

            // Ícone de dica por cima do fundo
            var iconTr = FindChildByName(btnHint.transform, "HintIcon") as RectTransform;
            if (iconTr == null)
            {
                var go = new GameObject("HintIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(btnHint.transform, false);
                iconTr = (RectTransform)go.transform;
                iconTr.anchorMin = Vector2.zero; iconTr.anchorMax = Vector2.one;
                iconTr.offsetMin = new Vector2(16f, 16f);
                iconTr.offsetMax = new Vector2(-16f, -16f);
            }
            var iconImg = iconTr.GetComponent<Image>();
            Sprite hintSprite = Resources.Load<Sprite>("UISprites/icone_dica");
            if (iconImg != null && hintSprite != null)
            {
                iconImg.sprite = hintSprite;
                iconImg.color  = Color.white;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
            }

            // Remove o "?" sobreposto (filho TMP_Text "Label" gerado pelo Button padrão)
            var hintLabel = FindChildByName(btnHint.transform, "Label");
            if (hintLabel != null) hintLabel.gameObject.SetActive(false);

            // Narração "ver resposta" ao passar o mouse (só toca com a acessibilidade ligada)
            NarrationTrigger.Attach(btnHint.gameObject, NarrationKey.SeeAnswer);
        }

        // ── Barra de tempo: parte inferior do HUD, com borda preta arredondada ──
        if (timeBarFill != null)
        {
            // O background é o pai de TimeBarFill
            Transform bgTr = timeBarFill.transform.parent;
            if (bgTr != null)
            {
                var bgRT = (RectTransform)bgTr;
                // Ocupa a metade inferior do HUD, com folga horizontal interna
                bgRT.anchorMin = new Vector2(0.04f, 0.10f);
                bgRT.anchorMax = new Vector2(0.96f, 0.55f);
                bgRT.offsetMin = Vector2.zero;
                bgRT.offsetMax = Vector2.zero;

                var bgImg = bgTr.GetComponent<Image>();
                if (bgImg != null)
                {
                    bgImg.sprite = UIShapes.GetRoundedRectWithBorderSprite();
                    bgImg.type   = Image.Type.Sliced;
                    bgImg.pixelsPerUnitMultiplier = 1f;
                    bgImg.preserveAspect = false;
                }
            }

            // Fill com cantos arredondados (mesmo formato do fundo, sem borda)
            timeBarFill.sprite = UIShapes.GetRoundedRectSprite();
            timeBarFill.type   = Image.Type.Filled;
            timeBarFill.fillMethod = Image.FillMethod.Horizontal;
            timeBarFill.pixelsPerUnitMultiplier = 1f;
            timeBarFill.preserveAspect = false;

            // Insere a fill ligeiramente para dentro do background, evitando que
            // o vermelho transborde por cima da borda preta.
            var fillRT = (RectTransform)timeBarFill.transform;
            fillRT.anchorMin = new Vector2(0f, 0f);
            fillRT.anchorMax = new Vector2(1f, 1f);
            fillRT.offsetMin = new Vector2(4f, 4f);
            fillRT.offsetMax = new Vector2(-4f, -4f);
        }
    }

    private void StyleStar(Image star, float anchorX)
    {
        if (star == null) return;

        // Remove o tint amarelo padrão para o sprite da estrela aparecer puro.
        star.color = Color.white;
        star.preserveAspect = true;

        // Reposiciona a estrela no topo do HUD (não mais "pendurada" para fora)
        var rt = (RectTransform)star.transform;
        rt.anchorMin = new Vector2(anchorX, 1f);
        rt.anchorMax = new Vector2(anchorX, 1f);
        rt.pivot     = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -4f);
        rt.sizeDelta        = new Vector2(40f, 40f);

        // Esconde o "★" (filho StarLabel) que ficava sobreposto à estrela
        var label = FindChildByName(star.transform, "StarLabel");
        if (label != null) label.gameObject.SetActive(false);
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

    // ── API Pública ──────────────────────────────────────────────

    /// <summary>
    /// Define a ação que será chamada ao clicar no botão de dica.
    /// Cada fase configura seu próprio comportamento de dica.
    /// </summary>
    public void SetHintCallback(System.Action callback)
    {
        onHintCallback = callback;
    }

    /// <summary>
    /// Oculta o botão de dica. Mantido por compatibilidade; o fluxo atual NÃO
    /// esconde o botão — a dica fica disponível o tempo todo na fase.
    /// </summary>
    public void HideHintButton()
    {
        if (btnHint != null) btnHint.gameObject.SetActive(false);
    }

    // ── Callbacks ────────────────────────────────────────────────

    private void OnHintClicked()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        onHintCallback?.Invoke();
    }

    // ── Atualização Visual ───────────────────────────────────────

    /// <summary>
    /// Atualiza o preenchimento da barra de tempo (fill 0–1).
    /// </summary>
    private void UpdateTimeBar(float fill)
    {
        if (timeBarFill != null)
            timeBarFill.fillAmount = fill;
    }

    /// <summary>
    /// Atualiza as estrelas visíveis na HUD (1, 2 ou 3).
    /// A barra de tempo cai da esquerda para a direita; portanto a primeira
    /// estrela a se apagar é a da esquerda, depois a do centro. A da direita
    /// permanece acesa enquanto houver ao menos 1 estrela (mínimo garantido).
    /// </summary>
    private void UpdateStars(int stars)
    {
        SetStarState(starLeft,   stars >= 3);
        SetStarState(starCenter, stars >= 2);
        SetStarState(starRight,  stars >= 1);
    }

    private void SetStarState(Image star, bool filled)
    {
        if (star == null) return;
        star.sprite = filled ? starFilledSprite : starEmptySprite;
    }
}
