using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// TooltipUI: mostra um pequeno balão com o NOME de um elemento quando o mouse
/// passa por cima dele (acionado pelo <see cref="NarrationTrigger"/>). O balão
/// aparece logo abaixo do elemento (ou acima, se não couber).
///
/// É um objeto persistente, criado automaticamente no início do jogo, com seu
/// próprio Canvas por cima de tudo.
/// </summary>
public class TooltipUI : MonoBehaviour
{
    private static TooltipUI instance;

    private RectTransform panel;
    private TMP_Text label;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("TooltipUI");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<TooltipUI>();
        instance.Build();
    }

    /// <summary>Mostra o balão com <paramref name="text"/> logo abaixo de <paramref name="anchor"/>.</summary>
    public static void Show(string text, RectTransform anchor)
    {
        if (instance != null && !string.IsNullOrEmpty(text)) instance.DoShow(text, anchor);
    }

    public static void Hide()
    {
        if (instance != null && instance.panel != null)
            instance.panel.gameObject.SetActive(false);
    }

    private void Build()
    {
        var canvasGO = new GameObject("TooltipCanvas", typeof(RectTransform));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;   // por cima de tudo

        var panelGO = new GameObject("TooltipPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panelGO.transform.SetParent(canvasGO.transform, false);
        var bg = panelGO.GetComponent<Image>();
        bg.sprite = UIShapes.GetRoundedRectSprite();
        bg.type   = Image.Type.Sliced;
        bg.color  = new Color(0.05f, 0.05f, 0.08f, 0.92f);
        bg.raycastTarget = false;
        panel = panelGO.GetComponent<RectTransform>();
        panel.pivot = new Vector2(0.5f, 1f);   // pivô no topo → cresce para baixo

        var hlg = panelGO.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(18, 18, 8, 10);
        hlg.childControlWidth = true;  hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;

        var fitter = panelGO.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;

        var txtGO = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtGO.transform.SetParent(panelGO.transform, false);
        label = txtGO.GetComponent<TextMeshProUGUI>();
        label.fontSize  = 30f;
        label.color     = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.fontStyle = FontStyles.Bold;
        label.raycastTarget = false;

        panelGO.SetActive(false);
    }

    private void DoShow(string text, RectTransform anchor)
    {
        if (panel == null || label == null) return;

        label.text = text;
        panel.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);   // recalcula o tamanho do balão

        float h = panel.rect.height;
        float halfW = panel.rect.width * 0.5f;
        Vector3 pos;

        if (anchor != null)
        {
            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners);   // canvas overlay → pixels de tela
            Vector3 bottomCenter = (corners[0] + corners[3]) * 0.5f;
            Vector3 topCenter    = (corners[1] + corners[2]) * 0.5f;

            // Por padrão abaixo do elemento; se não couber, acima.
            if (bottomCenter.y - h - 10f < 0f)
                pos = new Vector3(topCenter.x, topCenter.y + h + 10f, 0f);
            else
                pos = new Vector3(bottomCenter.x, bottomCenter.y - 10f, 0f);
        }
        else
        {
            pos = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
        }

        // Mantém o balão dentro da tela na horizontal.
        pos.x = Mathf.Clamp(pos.x, halfW + 4f, Screen.width - halfW - 4f);
        panel.position = pos;
    }
}
