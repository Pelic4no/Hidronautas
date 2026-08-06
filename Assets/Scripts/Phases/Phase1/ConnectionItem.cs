using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// ConnectionItem: Representa um item clicável na Fase 1.
/// Cada item tem um sprite, um lado (esquerda/direita) e estados visuais.
///
/// SETUP NO INSPECTOR:
/// - Adicionar como componente em cada Image/Button da fase 1.
/// - O GameObject deve ter: Image, Button (opcional), RectTransform.
/// </summary>
[RequireComponent(typeof(Image))]
public class ConnectionItem : MonoBehaviour, IPointerClickHandler
{
    // ── Estado ────────────────────────────────────────────────────
    public ConnectionSide Side       { get; private set; }
    public bool           IsConnected { get; private set; } = false;
    public string         ItemId      { get; private set; } = "";

    // ── Cores de feedback ─────────────────────────────────────────
    private static readonly Color ColorDefault  = Color.black;   // fundo (cartão) preto realça o ícone
    private static readonly Color ColorSelected = new Color(1f, 0.95f, 0.3f);   // amarelo
    private static readonly Color ColorConnected = new Color(0.4f, 1f, 0.4f);   // verde
    private static readonly Color ColorWrong    = new Color(1f, 0.3f, 0.3f);    // vermelho

    // ── Referências ───────────────────────────────────────────────
    private Image itemImage;
    private System.Action<ConnectionItem> clickCallback;

    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        itemImage = GetComponent<Image>();
    }

    /// <summary>
    /// Configura o item com sprite, id e lado.
    /// Chamado pelo Phase1Manager no Start.
    /// </summary>
    public void Setup(Sprite sprite, string id, ConnectionSide side)
    {
        ItemId = id;
        Side   = side;

        // Remove qualquer placeholder de texto criado em execuções anteriores
        var oldPlaceholder = transform.Find("PlaceholderText");
        if (oldPlaceholder != null) Destroy(oldPlaceholder.gameObject);

        if (sprite != null && itemImage != null)
        {
            itemImage.sprite        = sprite;
            itemImage.color         = ColorDefault;   // remove tinta cinza/colorida do placeholder
            itemImage.preserveAspect = true;          // mantém proporção dentro do quadrado original
        }
        else if (itemImage != null)
        {
            // Sem sprite → placeholder colorido com texto (fallback de desenvolvimento)
            itemImage.color = new Color(0.8f, 0.8f, 0.8f);
            var textGo = new GameObject("PlaceholderText");
            textGo.transform.SetParent(transform, false);
            var text = textGo.AddComponent<TMPro.TextMeshProUGUI>();
            text.text = id;
            text.fontSize = 14;
            text.alignment = TMPro.TextAlignmentOptions.Center;
            text.color = Color.black;
            var rt = textGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// Define o callback chamado quando o item é clicado.
    /// </summary>
    public void SetClickCallback(System.Action<ConnectionItem> callback)
    {
        clickCallback = callback;
    }

    // ── Estados Visuais ──────────────────────────────────────────

    public void SetSelected(bool selected)
    {
        if (itemImage == null) return;
        itemImage.color = selected ? ColorSelected : ColorDefault;
    }

    public void SetConnected(bool connected)
    {
        IsConnected = connected;
        if (itemImage == null) return;
        itemImage.color = connected ? ColorConnected : ColorDefault;
    }

    public void SetWrongFlash(bool wrong)
    {
        if (itemImage == null) return;
        itemImage.color = wrong ? ColorWrong : ColorDefault;
    }

    // ── Clique ───────────────────────────────────────────────────

    public void OnPointerClick(PointerEventData eventData)
    {
        clickCallback?.Invoke(this);
    }
}
