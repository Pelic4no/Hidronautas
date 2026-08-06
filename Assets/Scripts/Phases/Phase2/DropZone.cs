using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Tipos de zona de destino na Fase 2.
/// </summary>
public enum DropZoneType { Sustainable, NonSustainable }

/// <summary>
/// DropZone: Área onde o jogador pode soltar um DraggableItem na Fase 2.
/// Coloque este componente no painel Verde (sustentável) e no Vermelho (não sustentável).
///
/// SETUP:
/// - No painel verde (esquerda):  DropZoneType = Sustainable
/// - No painel vermelho (direita): DropZoneType = NonSustainable
/// </summary>
public class DropZone : MonoBehaviour, IDropHandler
{
    [Header("Configuração")]
    public DropZoneType ZoneType;

    // Callback chamado pelo Phase2Manager quando um item é dropado aqui
    private System.Action<DraggableItem, DropZone> onItemDropped;

    /// <summary>
    /// Define o callback para quando um item for dropado nesta zona.
    /// </summary>
    public void SetDropCallback(System.Action<DraggableItem, DropZone> callback)
    {
        onItemDropped = callback;
    }

    // ── Drop Handler ─────────────────────────────────────────────

    public void OnDrop(PointerEventData eventData)
    {
        // Recupera o DraggableItem que foi solto aqui
        DraggableItem dragged = eventData.pointerDrag?.GetComponent<DraggableItem>();
        if (dragged == null || dragged.IsPlaced) return;

        // Notifica o Phase2Manager
        onItemDropped?.Invoke(dragged, this);
    }
}
