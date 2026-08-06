// ═══════════════════════════════════════════════════════════════════
// ⚠️  ARQUIVO CLONE — APENAS PARA GRAVAR GIFs DE EXEMPLO
//
// Este script é uma cópia simplificada da Fase 1 com imagens de
// placeholder visíveis. Após gravar os GIFs de exemplo, delete:
//   • Esta cena: ClonePhase1
//   • Este script: ClonePhase1Manager.cs
//   • Referências no GameManager (GoToClonePhase1)
//
// NÃO interfere com o código principal do jogo.
// ═══════════════════════════════════════════════════════════════════

using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// ClonePhase1Manager: Versão da Fase 1 com itens placeholder coloridos.
/// Usada para criar os GIFs de exemplo da interface.
///
/// ESTRUTURA DA CENA "ClonePhase1":
/// - Canvas
///   - TxtInstruction     ← "LIGUE AS IMAGENS IGUAIS"
///   - LeftColumn         ← 3 ConnectionItem com cores sólidas (EXEMPLO_GELO, etc.)
///   - RightColumn        ← 3 ConnectionItem deslocados
///   - ConnectionCanvas   ← Canvas para linhas
/// </summary>
public class ClonePhase1Manager : MonoBehaviour
{
    [Header("Itens Esquerda (placeholder)")]
    [SerializeField] private ConnectionItem cloneLeft0;  // placeholder: GELO
    [SerializeField] private ConnectionItem cloneLeft1;  // placeholder: ÁGUA
    [SerializeField] private ConnectionItem cloneLeft2;  // placeholder: VAPOR

    [Header("Itens Direita (placeholder — deslocados)")]
    [SerializeField] private ConnectionItem cloneRight0; // placeholder: EXEMPLO_GELO
    [SerializeField] private ConnectionItem cloneRight1; // placeholder: EXEMPLO_AGUA
    [SerializeField] private ConnectionItem cloneRight2; // placeholder: EXEMPLO_VAPOR

    [Header("Canvas de linhas")]
    [SerializeField] private Canvas connectionCanvas;

    // Mapeamento correto
    private System.Collections.Generic.Dictionary<ConnectionItem, ConnectionItem> correctPairs;
    private ConnectionItem selectedItem = null;

    private void Start()
    {
        // Carrega os sprites dos GIFs de exemplo (Assets/Resources/CloneSprites/)
        Sprite spriteLeft  = Resources.Load<Sprite>("CloneSprites/agua_gif");
        Sprite spriteRight = Resources.Load<Sprite>("CloneSprites/agua_gif2");

        if (spriteLeft  == null) Debug.LogWarning("[ClonePhase1] CloneSprites/agua_gif não encontrado.");
        if (spriteRight == null) Debug.LogWarning("[ClonePhase1] CloneSprites/agua_gif2 não encontrado.");

        cloneLeft1?.Setup(spriteLeft,  "agua_gif",  ConnectionSide.Left);
        cloneRight1?.Setup(spriteRight, "agua_gif2", ConnectionSide.Right);

        // Aplica o sprite no Image e esconde o "Label" placeholder por cima
        ApplyVisual(cloneLeft1,  spriteLeft);
        ApplyVisual(cloneRight1, spriteRight);

        // Para o GIF, deixamos apenas o par esquerda/direita visível
        cloneLeft0?.gameObject.SetActive(false);
        cloneLeft2?.gameObject.SetActive(false);
        cloneRight0?.gameObject.SetActive(false);
        cloneRight2?.gameObject.SetActive(false);

        // Aproxima as duas colunas do centro e alinha verticalmente os dois itens
        var leftCol  = cloneLeft1?.transform.parent  as RectTransform;
        var rightCol = cloneRight1?.transform.parent as RectTransform;
        if (leftCol != null)
        {
            leftCol.anchorMin = new Vector2(0.40f, 0.5f);
            leftCol.anchorMax = new Vector2(0.40f, 0.5f);
            leftCol.anchoredPosition = Vector2.zero;
        }
        if (rightCol != null)
        {
            rightCol.anchorMin = new Vector2(0.60f, 0.5f);
            rightCol.anchorMax = new Vector2(0.60f, 0.5f);
            rightCol.anchoredPosition = Vector2.zero;
        }
        if (cloneLeft1 != null)
            ((RectTransform)cloneLeft1.transform).anchoredPosition = Vector2.zero;
        if (cloneRight1 != null)
            ((RectTransform)cloneRight1.transform).anchoredPosition = Vector2.zero;

        correctPairs = new System.Collections.Generic.Dictionary<ConnectionItem, ConnectionItem>
        {
            { cloneLeft1, cloneRight1 }
        };

        cloneLeft1?.SetClickCallback(OnItemClicked);
        cloneRight1?.SetClickCallback(OnItemClicked);
    }

    private void OnItemClicked(ConnectionItem clicked)
    {
        if (clicked.IsConnected) return;

        if (selectedItem == null)
        {
            selectedItem = clicked;
            clicked.SetSelected(true);
        }
        else
        {
            if (selectedItem == clicked)
            {
                selectedItem.SetSelected(false);
                selectedItem = null;
                return;
            }

            if (selectedItem.Side == clicked.Side)
            {
                selectedItem.SetSelected(false);
                selectedItem = clicked;
                clicked.SetSelected(true);
                return;
            }

            ConnectionItem left  = selectedItem.Side == ConnectionSide.Left ? selectedItem : clicked;
            ConnectionItem right = selectedItem.Side == ConnectionSide.Right ? selectedItem : clicked;

            if (correctPairs.TryGetValue(left, out ConnectionItem expected) && expected == right)
            {
                left.SetConnected(true);
                right.SetConnected(true);
                DrawLine(left, right);
            }
            else
            {
                selectedItem.SetSelected(false);
                selectedItem = null;
                clicked.SetSelected(false);
                return;
            }

            selectedItem.SetSelected(false);
            selectedItem = null;
        }
    }

    /// <summary>
    /// Aplica o sprite no Image do item e esconde o filho "Label" (texto
    /// placeholder embutido na cena, como "AGUA" ou "EX_AGUA").
    /// </summary>
    private static void ApplyVisual(ConnectionItem item, Sprite sprite)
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

    private void DrawLine(ConnectionItem a, ConnectionItem b)
    {
        if (connectionCanvas == null) return;
        GameObject lineObj = new GameObject("CloneLine");
        lineObj.transform.SetParent(connectionCanvas.transform, false);
        Image lineImg = lineObj.AddComponent<Image>();
        lineImg.color = Color.green;
        RectTransform rt = lineObj.GetComponent<RectTransform>();
        // Converte para espaço local do canvas (evita erro de pais diferentes)
        Vector2 posA = connectionCanvas.transform.InverseTransformPoint(a.transform.position);
        Vector2 posB = connectionCanvas.transform.InverseTransformPoint(b.transform.position);
        rt.anchoredPosition = (posA + posB) / 2f;
        rt.sizeDelta        = new Vector2(Vector2.Distance(posA, posB), 6f);
        rt.localRotation    = Quaternion.Euler(0, 0,
            Mathf.Atan2(posB.y - posA.y, posB.x - posA.x) * Mathf.Rad2Deg);
    }
}
