using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// NameInputUI: Tela para o jogador digitar seu nome antes de iniciar.
///
/// ESTRUTURA DA CENA "NameInput":
/// - Canvas
///   - BackgroundImage       ← Mesmo fundo ou fundo simples
///   - TxtInstructions       ← "Como você se chama?" - TMP_Text (fonte grande)
///   - InputFieldName        ← Campo de texto - TMP_InputField
///   - BtnConfirm            ← Botão de seta (avançar) - Button + Image
///
/// O botão confirmar e a tecla Enter ambos avançam para a Fase 1.
/// </summary>
public class NameInputUI : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private TMP_InputField inputFieldName;
    [SerializeField] private Button btnConfirm;
    [SerializeField] private TMP_Text txtError;

    private void Start()
    {
        btnConfirm?.onClick.AddListener(OnConfirmClicked);

        // Limpa mensagem de erro
        if (txtError != null) txtError.text = "";

        // Estiliza o botão "Começar": borda preta arredondada + ícone de play
        AutoStyleConfirmButton();

        // Realça os textos da tela de nome (negrito, MAIÚSCULAS e maiores)
        StyleNameInputTexts();

        // Foco automático no campo de texto
        inputFieldName?.Select();
        inputFieldName?.ActivateInputField();

        // Narração de acessibilidade ao passar o mouse (só toca se a acessibilidade
        // estiver ligada): campo de nome e botão de avançar.
        NarrationTrigger.Attach(inputFieldName?.gameObject, NarrationKey.NameInput);
        NarrationTrigger.Attach(btnConfirm?.gameObject,     NarrationKey.PlayButton);
    }

    private void Update()
    {
        // Tecla Enter confirma
        var keyboard = Keyboard.current;
        if (keyboard != null &&
            (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
        {
            OnConfirmClicked();
        }
    }

    private void OnConfirmClicked()
    {
        string name = inputFieldName != null ? inputFieldName.text.Trim() : "";

        if (string.IsNullOrEmpty(name))
        {
            // Nome vazio → mostra feedback
            if (txtError != null) txtError.text = "Por favor, escreva seu nome!";
            return;
        }

        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        GameManager.Instance?.SetPlayerName(name.ToUpper());

        // Inicia o timer antes de entrar na fase
        ScoreManager.Instance?.StartTimer();

        GameManager.Instance?.GoToPhase1();
    }

    /// <summary>
    /// Realça especificamente a tela de "inserir nome": título e pergunta em negrito,
    /// MAIÚSCULAS e maiores; o nome digitado em negrito, MAIÚSCULAS e maior.
    /// </summary>
    private void StyleNameInputTexts()
    {
        StyleText(GameObject.Find("TxtTitle"),        64f, true);
        StyleText(GameObject.Find("TxtInstructions"), 46f, true);

        if (txtError != null)
        {
            txtError.fontStyle |= FontStyles.Bold;
            txtError.fontSize = 26f;
        }

        if (inputFieldName != null)
        {
            // Campo um pouco mais alto para caber a fonte maior.
            var rt = inputFieldName.transform as RectTransform;
            if (rt != null) rt.sizeDelta = new Vector2(rt.sizeDelta.x, 92f);

            inputFieldName.pointSize = 40f;   // tamanho do texto digitado
            if (inputFieldName.textComponent != null)
                inputFieldName.textComponent.fontStyle |= FontStyles.Bold | FontStyles.UpperCase;

            if (inputFieldName.placeholder is TMP_Text ph)
            {
                ph.fontStyle |= FontStyles.Bold | FontStyles.UpperCase;
                ph.fontSize = 32f;
            }
        }
    }

    private static void StyleText(GameObject go, float size, bool upper)
    {
        if (go == null) return;
        var t = go.GetComponent<TMP_Text>();
        if (t == null) return;
        t.fontStyle |= FontStyles.Bold;
        if (upper) t.fontStyle |= FontStyles.UpperCase;
        t.fontSize = size;
    }

    /// <summary>
    /// Aplica visual igual aos botões do menu: retângulo arredondado com borda
    /// preta + ícone de play no centro (substituindo o texto "Começar").
    /// </summary>
    private void AutoStyleConfirmButton()
    {
        if (btnConfirm == null) return;

        Color greenFill = new Color(0.13f, 0.70f, 0.27f, 1f);

        // Sprite com borda preta arredondada (9-slice)
        var bgImg = btnConfirm.GetComponent<Image>();
        if (bgImg != null)
        {
            bgImg.sprite = UIShapes.GetRoundedRectWithBorderSprite();
            bgImg.type   = Image.Type.Sliced;
            bgImg.color  = Color.white;
            bgImg.pixelsPerUnitMultiplier = 1f;
            bgImg.preserveAspect = false;
            btnConfirm.targetGraphic = bgImg;
        }

        // Cor real do botão via ColorBlock (preserva borda preta do sprite)
        var colors = btnConfirm.colors;
        colors.normalColor      = greenFill;
        colors.highlightedColor = LightenColor(greenFill, 0.15f);
        colors.pressedColor     = DarkenColor(greenFill, 0.20f);
        colors.selectedColor    = greenFill;
        colors.disabledColor    = new Color(greenFill.r * 0.5f, greenFill.g * 0.5f, greenFill.b * 0.5f, 0.6f);
        colors.colorMultiplier  = 1f;
        btnConfirm.colors = colors;

        // Esconde o texto "▶ COMEÇAR"
        var label = FindChildByName(btnConfirm.transform, "Label");
        if (label != null) label.gameObject.SetActive(false);

        // Cria/atualiza filho Icon com o sprite de play
        Sprite playSprite = Resources.Load<Sprite>("UISprites/play");
        var iconTr = FindChildByName(btnConfirm.transform, "Icon");
        Image iconImg;
        if (iconTr == null)
        {
            var go = new GameObject("Icon",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(btnConfirm.transform, false);
            iconImg = go.GetComponent<Image>();
            iconTr  = go.transform;
        }
        else
        {
            iconImg = iconTr.GetComponent<Image>();
            if (iconImg == null) iconImg = iconTr.gameObject.AddComponent<Image>();
        }

        iconImg.sprite         = playSprite;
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
