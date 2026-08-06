using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// MainMenuUI: Controla a tela inicial do jogo HIDRONAUTAS.
///
/// ESTRUTURA DA CENA "MainMenu":
/// - Canvas
///   - BackgroundImage       ← [IMAGEM 1 do fundo] - Image component
///   - TitleImage            ← Logo/título "HIDRONAUTAS" - Image
///   - BtnPlay               ← Botão jogar (ícone de play) - Button + Image
///   - BtnOptions            ← Botão opções (ícone de engrenagem) - Button + Image
///   - BtnQuit               ← Botão sair (ícone X pequeno, canto sup. esq.) - Button + Image
///   - BtnTeacher            ← Botão "Professor" (criado em runtime; abre a área do professor)
///
/// Adicione NarrationTrigger em cada botão e configure a NarrationKey.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [Header("Referências dos Botões")]
    [SerializeField] private Button btnPlay;
    [SerializeField] private Button btnOptions;
    [SerializeField] private Button btnQuit;

    [Header("Painéis")]
    [Tooltip("Painel do menu de opções (inicialmente desativado)")]
    [SerializeField] private GameObject optionsPanel;

    // Botão "Professor" — criado em runtime; abre a área restrita via OptionsMenuUI
    private Button btnTeacher;

    private void Start()
    {
        // Garante que o painel de opções começa fechado
        if (optionsPanel != null) optionsPanel.SetActive(false);

        // Auto-aplica os sprites do menu (carregados de Resources/UISprites)
        AutoApplyMenuSprites();

        // Cria o botão "Professor" abaixo dos botões principais
        CreateTeacherButton();

        // Registra os listeners dos botões
        btnPlay?.onClick.AddListener(OnPlayClicked);
        btnOptions?.onClick.AddListener(OnOptionsClicked);
        btnQuit?.onClick.AddListener(OnQuitClicked);

        // Narração de acessibilidade ao passar o mouse (toca apenas se a
        // acessibilidade estiver ligada — ver AudioManager.IsNarrationEnabled).
        NarrationTrigger.Attach(btnPlay?.gameObject,    NarrationKey.PlayButton);
        NarrationTrigger.Attach(btnOptions?.gameObject, NarrationKey.OptionsButton);
        NarrationTrigger.Attach(btnQuit?.gameObject,    NarrationKey.QuitButton);
    }

    /// <summary>
    /// Cria um botão "PROFESSOR" no MainMenu (abaixo dos botões principais).
    /// Ao clicar, abre a área do professor (senha → relatório) gerenciada
    /// pelo <see cref="OptionsMenuUI"/>.
    /// </summary>
    private void CreateTeacherButton()
    {
        // O UIController (onde mora esse script) é GameObject raiz da cena —
        // NÃO está sob o Canvas. Por isso GetComponentInParent<Canvas>() volta null.
        // Procuramos o Canvas pelos botões existentes (que estão dentro dele).
        Canvas canvas = FindCanvasInScene();
        if (canvas == null) return;

        var go = new GameObject("BtnTeacher",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(canvas.transform, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -200f);
        rt.sizeDelta        = new Vector2(260f, 80f);

        var bgImg = go.GetComponent<Image>();
        bgImg.sprite = UIShapes.GetRoundedRectWithBorderSprite();
        bgImg.type   = Image.Type.Sliced;
        bgImg.color  = Color.white;
        bgImg.pixelsPerUnitMultiplier = 1f;

        btnTeacher = go.GetComponent<Button>();
        btnTeacher.targetGraphic = bgImg;

        Color purple = new Color(0.55f, 0.25f, 0.65f, 1f);
        var colors = btnTeacher.colors;
        colors.normalColor      = purple;
        colors.highlightedColor = LightenColor(purple, 0.15f);
        colors.pressedColor     = DarkenColor(purple, 0.20f);
        colors.selectedColor    = purple;
        colors.disabledColor    = new Color(purple.r * 0.5f, purple.g * 0.5f, purple.b * 0.5f, 0.6f);
        colors.colorMultiplier  = 1f;
        btnTeacher.colors = colors;

        // Label "PROFESSOR"
        var labelGO = new GameObject("Label",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelGO.transform.SetParent(go.transform, false);
        var labelRT = labelGO.GetComponent<RectTransform>();
        labelRT.anchorMin = Vector2.zero;
        labelRT.anchorMax = Vector2.one;
        labelRT.offsetMin = labelRT.offsetMax = Vector2.zero;
        var label = labelGO.GetComponent<TextMeshProUGUI>();
        label.text     = "PROFESSOR";
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize  = 28f;
        label.color     = Color.white;
        label.raycastTarget = false;

        btnTeacher.onClick.AddListener(OnTeacherClicked);

        // Narração "área do professor" ao passar o mouse
        NarrationTrigger.Attach(go, NarrationKey.RestrictedArea);
    }

    private void OnTeacherClicked()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        // OptionsMenuUI vive no mesmo GameObject (UIController). Pedimos a ele
        // para abrir o painel — assim toda a lógica de senha/relatório continua centralizada.
        var optionsUI = GetComponent<OptionsMenuUI>();
        optionsUI?.OpenRestrictedArea();
    }

    /// <summary>
    /// Localiza o Canvas no qual os botões do menu (BtnPlay/BtnOptions/BtnQuit)
    /// estão pendurados, ou cai num FindObject como fallback.
    /// </summary>
    private Canvas FindCanvasInScene()
    {
        if (btnPlay     != null) { var c = btnPlay.GetComponentInParent<Canvas>();     if (c != null) return c; }
        if (btnOptions  != null) { var c = btnOptions.GetComponentInParent<Canvas>();  if (c != null) return c; }
        if (btnQuit     != null) { var c = btnQuit.GetComponentInParent<Canvas>();     if (c != null) return c; }
        if (optionsPanel != null){ var c = optionsPanel.GetComponentInParent<Canvas>();if (c != null) return c; }
#if UNITY_2023_1_OR_NEWER
        return Object.FindFirstObjectByType<Canvas>();
#else
        return Object.FindObjectOfType<Canvas>();
#endif
    }

    private void AutoApplyMenuSprites()
    {
        Sprite play     = Resources.Load<Sprite>("UISprites/play");
        Sprite options  = Resources.Load<Sprite>("UISprites/icone_opcoes");
        Sprite exit     = Resources.Load<Sprite>("UISprites/exit");
        Sprite bg       = Resources.Load<Sprite>("UISprites/fundo_menu");

        // Botões "jogar" e "opções": botão retangular com borda preta arredondada,
        // ícone grande no centro, sem texto sobreposto.
        StyleMenuButton(btnPlay,    play,    new Color(0.13f, 0.70f, 0.27f, 1f)); // verde
        StyleMenuButton(btnOptions, options, new Color(0.18f, 0.45f, 0.82f, 1f)); // azul

        // Botão de sair: apenas o ícone simples (canto)
        AssignButtonSprite(btnQuit, exit);

        // Fundo do menu: aplica sprite e remove o filtro azul (cor branca = sem tint)
        if (bg != null)
        {
            var bgGo = FindInScene("BackgroundImage");
            if (bgGo != null)
            {
                var img = bgGo.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = bg;
                    img.color  = Color.white;
                    img.type   = Image.Type.Simple;
                    img.preserveAspect = false;
                }
            }
        }
    }

    private static void AssignButtonSprite(Button btn, Sprite sprite)
    {
        if (btn == null || sprite == null) return;
        var img = btn.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = sprite;
            img.color  = Color.white;
            img.preserveAspect = true;
        }
    }

    private static void StyleMenuButton(Button btn, Sprite icon, Color fillColor)
    {
        if (btn == null) return;

        // Aumenta o tamanho do botão para destacar o ícone (e afasta um pouco do irmão)
        var rt = (RectTransform)btn.transform;
        rt.sizeDelta = new Vector2(340f, 110f);
        Vector2 pos = rt.anchoredPosition;
        if (pos.y >  0.5f) pos.y =  70f;
        if (pos.y < -0.5f) pos.y = -70f;
        rt.anchoredPosition = pos;

        // Aplica o sprite procedural de retângulo arredondado com borda preta.
        // O interior branco é tingido por fillColor (via Button.colors); a borda preta permanece preta.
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

        // Define a cor do botão via ColorBlock (o Button sobrescreve a cor da Image
        // a cada transição de estado, então a cor verde/azul precisa estar aqui)
        var colors = btn.colors;
        colors.normalColor      = fillColor;
        colors.highlightedColor = LightenColor(fillColor, 0.15f);
        colors.pressedColor     = DarkenColor(fillColor, 0.20f);
        colors.selectedColor    = fillColor;
        colors.disabledColor    = new Color(fillColor.r * 0.5f, fillColor.g * 0.5f, fillColor.b * 0.5f, 0.6f);
        colors.colorMultiplier  = 1f;
        btn.colors = colors;

        // Esconde o texto sobreposto (Label "JOGAR"/"OPÇÕES")
        var label = FindChildByName(btn.transform, "Label");
        if (label != null) label.gameObject.SetActive(false);

        // Cria/atualiza filho Icon com o sprite (ícone grande centralizado)
        var iconTr = FindChildByName(btn.transform, "Icon");
        Image iconImg;
        if (iconTr == null)
        {
            var go = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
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
        iconRT.sizeDelta        = new Vector2(95f, 95f);
        iconTr.SetAsLastSibling();
    }

    private static Transform FindChildByName(Transform parent, string name)
    {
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

    private static GameObject FindInScene(string name)
    {
        // Busca recursiva incluindo GameObjects inativos
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        {
            var found = FindInChildrenByName(root.transform, name);
            if (found != null) return found.gameObject;
        }
        return null;
    }

    private static Transform FindInChildrenByName(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            var found = FindInChildrenByName(parent.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }

    private void OnPlayClicked()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        GameManager.Instance?.GoToNameInput();
    }

    private void OnOptionsClicked()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        if (optionsPanel != null)
            optionsPanel.SetActive(!optionsPanel.activeSelf);
    }

    private void OnQuitClicked()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        GameManager.Instance?.QuitGame();
    }
}
