using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// QuizOption: Representa uma das 4 opções clicáveis na Fase 3.
/// Cada opção tem um sprite e pode ser correta ou incorreta.
///
/// SETUP:
/// - Adicione em cada um dos 4 botões de opção da cena Phase3.
/// - Configure IsCorrectAnswer no Inspector ou via SetupOption().
/// </summary>
[RequireComponent(typeof(Image))]
[RequireComponent(typeof(Button))]
public class QuizOption : MonoBehaviour
{
    [Header("Configuração")]
    [Tooltip("Esta é a resposta correta?")]
    public bool IsCorrectAnswer = false;

    [Tooltip("Sprite da opção — TODO: substituir pelo sprite real")]
    [SerializeField] private Sprite optionSprite; // TODO

    // ── Referências ───────────────────────────────────────────────
    private Image  optionImage;
    private Button optionButton;
    private System.Action<QuizOption> clickCallback;

    // Cores de feedback
    private static readonly Color ColorDefault  = Color.black;   // fundo (cartão) preto realça o ícone
    private static readonly Color ColorCorrect  = new Color(0.4f, 1f, 0.4f);
    private static readonly Color ColorWrong    = new Color(1f, 0.3f, 0.3f);

    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        optionImage  = GetComponent<Image>();
        optionButton = GetComponent<Button>();
        optionButton.onClick.AddListener(OnClicked);
    }

    /// <summary>
    /// Configura a opção com sprite e se é a correta.
    /// </summary>
    public void SetupOption(Sprite sprite, bool isCorrect)
    {
        IsCorrectAnswer = isCorrect;
        if (sprite != null && optionImage != null)
        {
            optionImage.sprite = sprite;
            optionSprite       = sprite;
        }
    }

    /// <summary>
    /// Define o callback chamado ao clicar nesta opção.
    /// </summary>
    public void SetClickCallback(System.Action<QuizOption> callback)
    {
        clickCallback = callback;
    }

    // ── Feedback Visual ──────────────────────────────────────────

    public void ShowCorrect()
    {
        if (optionImage != null) optionImage.color = ColorCorrect;
    }

    public void ShowWrong()
    {
        if (optionImage != null) optionImage.color = ColorWrong;
    }

    public void ResetVisual()
    {
        if (optionImage != null) optionImage.color = ColorDefault;
    }

    /// <summary>
    /// Desativa o botão (impede múltiplos cliques).
    /// </summary>
    public void SetInteractable(bool interactable)
    {
        if (optionButton != null) optionButton.interactable = interactable;
    }

    // ── Clique ───────────────────────────────────────────────────

    private void OnClicked()
    {
        clickCallback?.Invoke(this);
    }
}
