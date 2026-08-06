// ═══════════════════════════════════════════════════════════════════
// ⚠️  ARQUIVO CLONE — APENAS PARA GRAVAR GIFs DE EXEMPLO
//
// Após gravar os GIFs de exemplo, delete:
//   • Esta cena: ClonePhase2
//   • Este script: ClonePhase2Manager.cs
//   • Referências no GameManager (GoToClonePhase2)
// ═══════════════════════════════════════════════════════════════════

using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// ClonePhase2Manager: Versão da Fase 2 com itens placeholder coloridos.
/// Usada para criar os GIFs de exemplo de drag & drop.
///
/// ESTRUTURA DA CENA "ClonePhase2":
/// - Canvas
///   - TxtInstruction     ← "SEPARE AS IMAGENS SUSTENTÁVEIS E NÃO SUSTENTÁVEIS"
///   - ZoneSustainable    ← Painel Verde com DropZone
///   - ZoneCenter         ← Área azul com 6 DraggableItem placeholder
///   - ZoneNonSustainable ← Painel Vermelho com DropZone
/// </summary>
public class ClonePhase2Manager : MonoBehaviour
{
    [Header("Zona Sustentável (verde)")]
    [SerializeField] private DropZone cloneZoneSustainable;

    [Header("Zona Não Sustentável (vermelha)")]
    [SerializeField] private DropZone cloneZoneNonSustainable;

    [Header("Itens placeholder sustentáveis")]
    [SerializeField] private DraggableItem cloneItem0; // placeholder sustentável
    [SerializeField] private DraggableItem cloneItem1; // placeholder sustentável
    [SerializeField] private DraggableItem cloneItem2; // placeholder sustentável

    [Header("Itens placeholder não sustentáveis")]
    [SerializeField] private DraggableItem cloneItem3; // placeholder não sustentável
    [SerializeField] private DraggableItem cloneItem4; // placeholder não sustentável
    [SerializeField] private DraggableItem cloneItem5; // placeholder não sustentável

    private int correctCount = 0;

    private void Start()
    {
        // Carrega os sprites GIF para gravar a Fase 2 de exemplo
        Sprite spriteSust    = Resources.Load<Sprite>("CloneSprites/gif_sustentavel");
        Sprite spriteNonSust = Resources.Load<Sprite>("CloneSprites/nao_sustentavel_gif");

        if (spriteSust    == null) Debug.LogWarning("[ClonePhase2] CloneSprites/gif_sustentavel não encontrado.");
        if (spriteNonSust == null) Debug.LogWarning("[ClonePhase2] CloneSprites/nao_sustentavel_gif não encontrado.");

        // Para o GIF mantemos apenas 1 sustentável (cloneItem0) e 1 não-sustentável
        // (cloneItem3). Os demais são desativados.
        cloneItem1?.gameObject.SetActive(false);
        cloneItem2?.gameObject.SetActive(false);
        cloneItem4?.gameObject.SetActive(false);
        cloneItem5?.gameObject.SetActive(false);

        cloneItem0?.Setup(spriteSust,    DraggableItem.ItemType.Sustainable);
        cloneItem3?.Setup(spriteNonSust, DraggableItem.ItemType.NonSustainable);

        // Aplica os sprites visualmente e esconde o "Label" placeholder por cima
        ApplyVisual(cloneItem0, spriteSust);
        ApplyVisual(cloneItem3, spriteNonSust);

        // Centraliza os 2 itens restantes na ZoneCenter
        CenterRemainingItems();

        cloneZoneSustainable?.SetDropCallback(OnItemDropped);
        cloneZoneNonSustainable?.SetDropCallback(OnItemDropped);

        // Reduz o quadro inteiro (e os itens dentro dele) para caber melhor no GIF
        ScaleDownForGifRecording();
    }

    /// <summary>
    /// Aplica o sprite no Image do item e esconde o filho "Label" (texto
    /// placeholder embutido na cena, como "TorneireFechada").
    /// </summary>
    private static void ApplyVisual(DraggableItem item, Sprite sprite)
    {
        if (item == null) return;

        var img = item.GetComponent<Image>();
        if (img != null && sprite != null)
        {
            img.sprite         = sprite;
            img.color          = Color.white;
            img.preserveAspect = true;
        }

        var labelT = item.transform.Find("Label");
        if (labelT != null) labelT.gameObject.SetActive(false);
    }

    /// <summary>
    /// Reposiciona os dois itens restantes no centro vertical da ZoneCenter
    /// (sustentável à esquerda, não-sustentável à direita) — como os outros 4
    /// foram desativados, sobra muito espaço, e o layout original ficaria torto.
    /// </summary>
    private void CenterRemainingItems()
    {
        if (cloneItem0 != null)
            ((RectTransform)cloneItem0.transform).anchoredPosition = new Vector2(-100f, 0f);
        if (cloneItem3 != null)
            ((RectTransform)cloneItem3.transform).anchoredPosition = new Vector2( 100f, 0f);
    }

    /// <summary>
    /// Encolhe o MainBoard (e tudo que está dentro: zonas, itens) escalando
    /// o RectTransform pai. Mais simples do que redimensionar cada elemento.
    /// </summary>
    private void ScaleDownForGifRecording()
    {
        // Sobe a hierarquia a partir de uma das zonas até encontrar "MainBoard"
        Transform tr = cloneZoneSustainable != null ? cloneZoneSustainable.transform : null;
        while (tr != null && tr.name != "MainBoard")
            tr = tr.parent;

        if (tr != null)
            tr.localScale = new Vector3(0.65f, 0.65f, 1f);
    }

    private void OnItemDropped(DraggableItem item, DropZone zone)
    {
        if (item == null || item.IsPlaced) return;

        bool correct = (item.Type == DraggableItem.ItemType.Sustainable    && zone.ZoneType == DropZoneType.Sustainable) ||
                       (item.Type == DraggableItem.ItemType.NonSustainable && zone.ZoneType == DropZoneType.NonSustainable);

        if (correct)
        {
            item.PlaceInZone(zone.transform, zone.ZoneType);
            item.SetPlaced(true);
            correctCount++;
            // (Clone não avança de fase)
        }
    }
}
