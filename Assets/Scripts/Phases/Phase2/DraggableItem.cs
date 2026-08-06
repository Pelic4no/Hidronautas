using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// DraggableItem: Item arrastável da Fase 2.
/// O jogador arrasta para a zona sustentável (esquerda/verde) ou
/// não sustentável (direita/vermelho).
///
/// SETUP:
/// - Adicione este script em cada imagem da área central azul.
/// - O CanvasGroup é criado automaticamente para controle de transparência.
/// - Cada item tem um tipo: Sustainable ou NonSustainable.
/// </summary>
[RequireComponent(typeof(Image))]
[RequireComponent(typeof(CanvasGroup))]
public class DraggableItem : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    // ── Tipo do item ──────────────────────────────────────────────
    public enum ItemType { Sustainable, NonSustainable }

    [Header("Configuração")]
    [Tooltip("Este item é sustentável ou não sustentável?")]
    public ItemType Type;

    [Tooltip("Sprite do item — TODO: adicionar sprite")]
    [SerializeField] private Sprite itemSprite; // TODO

    // ── Referências ───────────────────────────────────────────────
    private Image       itemImage;
    private CanvasGroup canvasGroup;
    private Canvas      rootCanvas;

    // Posição original (para retornar se soltar no lugar errado)
    private Vector3 originalPosition;
    private Transform originalParent;

    // Estado
    public bool IsPlaced { get; private set; } = false;

    // Callback chamado ao soltar em uma drop zone
    private System.Action<DraggableItem, DropZoneType> onDroppedCallback;

    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        itemImage   = GetComponent<Image>();
        canvasGroup = GetComponent<CanvasGroup>();
        rootCanvas  = GetComponentInParent<Canvas>();
    }

    private void Start()
    {
        if (itemSprite != null && itemImage != null)
            itemImage.sprite = itemSprite;

        originalPosition = transform.localPosition;
        originalParent   = transform.parent;
    }

    /// <summary>
    /// Configura o sprite e tipo do item.
    /// Chamado pelo Phase2Manager no setup.
    /// </summary>
    public void Setup(Sprite sprite, ItemType type)
    {
        Type = type;
        if (sprite != null && itemImage != null)
        {
            itemImage.sprite = sprite;
            itemSprite       = sprite;
        }
    }

    /// <summary>
    /// Define callback chamado ao soltar o item em uma drop zone.
    /// </summary>
    public void SetDropCallback(System.Action<DraggableItem, DropZoneType> callback)
    {
        onDroppedCallback = callback;
    }

    /// <summary>
    /// Re-captura a posição e o parent atuais como base de retorno em drops inválidos.
    /// Necessário quando o gerenciador da fase reposiciona o item após Start (a ordem
    /// de Start entre scripts não é garantida pela Unity, então a captura feita aqui em
    /// Start() pode acontecer antes do reposicionamento do gerenciador).
    /// </summary>
    public void RefreshOriginalPosition()
    {
        originalPosition = transform.localPosition;
        originalParent   = transform.parent;
    }

    // ── Drag Events ──────────────────────────────────────────────

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (IsPlaced) return; // não arrasta se já colocado

        AudioManager.Instance?.PlaySFX(SFXType.Drag);

        originalPosition = transform.localPosition;
        originalParent   = transform.parent;

        // Move para o topo do canvas para ficar sobre outros elementos
        transform.SetParent(rootCanvas.transform, true);

        // Semitransparente durante o arraste
        canvasGroup.alpha = 0.8f;
        canvasGroup.blocksRaycasts = false; // permite raycasts passarem para as drop zones
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (IsPlaced) return;

        // Segue o cursor
        transform.position += new Vector3(eventData.delta.x, eventData.delta.y, 0);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (IsPlaced) return;

        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;

        // Se não foi dropado em nenhuma zona válida, retorna à posição original
        ReturnToOriginalPosition();
    }

    // ── Resultado do Drop ────────────────────────────────────────

    /// <summary>
    /// Chamado pela DropZone quando o item é solto nela.
    /// </summary>
    public void PlaceInZone(Transform zoneTransform, DropZoneType zoneType)
    {
        transform.SetParent(zoneTransform, true);
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;

        AudioManager.Instance?.PlaySFX(SFXType.Drop);

        onDroppedCallback?.Invoke(this, zoneType);
    }

    /// <summary>
    /// Marca o item como colocado corretamente (não pode mais ser arrastado).
    /// </summary>
    public void SetPlaced(bool placed)
    {
        IsPlaced = placed;
    }

    private void ReturnToOriginalPosition()
    {
        transform.SetParent(originalParent, true);
        transform.localPosition = originalPosition;
    }
}
