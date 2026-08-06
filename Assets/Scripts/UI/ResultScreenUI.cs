using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// ResultScreenUI: Tela de resultado final após completar as 3 fases.
///
/// ESTRUTURA DA CENA "Result":
/// - Canvas
///   - BackgroundImage        ← Fundo festivo
///   - TrophyImage            ← Ícone do troféu (icone_trofeu)
///   - TxtVictory             ← "Você venceu!!" - TMP_Text (fonte grande)
///   - TxtScore               ← "Total de pontos: X ★" - TMP_Text
///   - BtnPlayAgain           ← Botão "jogar novamente" com ícone icone_menu
///   - BtnMainMenu            ← Botão "menu" com ícone return_2
/// </summary>
public class ResultScreenUI : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private TMP_Text txtVictory;
    [SerializeField] private TMP_Text txtScore;
    [SerializeField] private Image    trophyImage;

    [Header("Botões")]
    [SerializeField] private Button btnPlayAgain;
    [SerializeField] private Button btnMainMenu;

    [Header("Sprites")]
    [Tooltip("Ícone do troféu — carregado de Resources/UISprites/icone_trofeu se vazio")]
    [SerializeField] private Sprite trophySprite;

    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        AutoStyleResultScreen();

        // Textos de resultado
        if (txtVictory != null)
            txtVictory.text = "Você venceu!!";

        // Busca pontuação do jogador atual
        var playerData = GameManager.Instance?.GetCurrentPlayerData();
        if (txtScore != null && playerData != null)
            txtScore.text = $"Total de estrelas: {playerData.TotalStars}";

        // SFX vitória
        AudioManager.Instance?.PlaySFX(SFXType.Victory);

        // Botões
        btnPlayAgain?.onClick.AddListener(OnPlayAgainClicked);
        btnMainMenu?.onClick.AddListener(OnMainMenuClicked);

        // Narração de acessibilidade ao passar o mouse (só toca com a acessibilidade ligada)
        NarrationTrigger.Attach(btnPlayAgain?.gameObject, NarrationKey.ResultPlayAgain);
        NarrationTrigger.Attach(btnMainMenu?.gameObject,  NarrationKey.ResultMainMenu);
    }

    private void OnPlayAgainClicked()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        // Reinicia timer e vai para input de nome (novo jogo para o mesmo jogador)
        ScoreManager.Instance?.StartTimer();
        GameManager.Instance?.GoToNameInput();
    }

    private void OnMainMenuClicked()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        GameManager.Instance?.GoToMainMenu();
    }

    /// <summary>
    /// Aplica o ícone do troféu, troca os textos dos botões por ícones
    /// e adiciona borda preta arredondada nos dois botões.
    /// </summary>
    private void AutoStyleResultScreen()
    {
        // ── Troféu: troca o quadrado amarelo pelo sprite ──
        if (trophySprite == null)
            trophySprite = Resources.Load<Sprite>("UISprites/icone_trofeu");

        if (trophyImage != null)
        {
            trophyImage.sprite = trophySprite;
            trophyImage.color  = Color.white;     // remove o tint amarelo
            trophyImage.preserveAspect = true;

            // Esconde qualquer texto sobreposto (ex.: emoji 🏆)
            for (int i = 0; i < trophyImage.transform.childCount; i++)
            {
                var child = trophyImage.transform.GetChild(i);
                if (child.GetComponent<TMP_Text>() != null)
                    child.gameObject.SetActive(false);
            }
        }

        // ── Botão "Jogar novamente" (refazer): ícone de seta de retorno + borda preta ──
        StyleIconButton(
            btnPlayAgain,
            Resources.Load<Sprite>("UISprites/return_2"),
            new Color(0.13f, 0.70f, 0.27f, 1f)); // verde

        // ── Botão "Menu" (home): ícone de menu/casa + borda preta ──
        StyleIconButton(
            btnMainMenu,
            Resources.Load<Sprite>("UISprites/icone_menu"),
            new Color(0.20f, 0.35f, 0.75f, 1f)); // azul
    }

    /// <summary>
    /// Aplica o sprite arredondado com borda preta (9-slice) ao fundo do botão,
    /// substitui o filho "Label" por um filho "Icon" com o sprite indicado.
    /// </summary>
    private static void StyleIconButton(Button btn, Sprite icon, Color fillColor)
    {
        if (btn == null) return;

        // Fundo arredondado com borda preta
        var bgImg = btn.GetComponent<Image>();
        if (bgImg != null)
        {
            bgImg.sprite = UIShapes.GetRoundedRectWithBorderSprite();
            bgImg.type   = Image.Type.Sliced;
            bgImg.color  = Color.white;
            bgImg.pixelsPerUnitMultiplier = 1f;
            bgImg.preserveAspect = false;
            btn.targetGraphic = bgImg;
        }

        var colors = btn.colors;
        colors.normalColor      = fillColor;
        colors.highlightedColor = LightenColor(fillColor, 0.15f);
        colors.pressedColor     = DarkenColor(fillColor, 0.20f);
        colors.selectedColor    = fillColor;
        colors.disabledColor    = new Color(fillColor.r * 0.5f, fillColor.g * 0.5f, fillColor.b * 0.5f, 0.6f);
        colors.colorMultiplier  = 1f;
        btn.colors = colors;

        // Esconde qualquer texto sobreposto (Label "JOGAR NOVAMENTE" / "MENU")
        for (int i = 0; i < btn.transform.childCount; i++)
        {
            var child = btn.transform.GetChild(i);
            if (child.GetComponent<TMP_Text>() != null)
                child.gameObject.SetActive(false);
        }

        // Cria/atualiza filho Icon com o sprite
        var iconTr = FindChildByName(btn.transform, "Icon");
        Image iconImg;
        if (iconTr == null)
        {
            var go = new GameObject("Icon",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(btn.transform, false);
            iconImg = go.GetComponent<Image>();
            iconTr  = go.transform;
        }
        else
        {
            iconImg = iconTr.GetComponent<Image>();
            if (iconImg == null) iconImg = iconTr.gameObject.AddComponent<Image>();
        }

        iconImg.sprite         = icon;
        iconImg.color          = Color.white;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget  = false;

        var iconRT = (RectTransform)iconTr;
        iconRT.anchorMin = new Vector2(0.5f, 0.5f);
        iconRT.anchorMax = new Vector2(0.5f, 0.5f);
        iconRT.pivot     = new Vector2(0.5f, 0.5f);
        iconRT.anchoredPosition = Vector2.zero;
        iconRT.sizeDelta        = new Vector2(60f, 60f);
        iconTr.SetAsLastSibling();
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
}
