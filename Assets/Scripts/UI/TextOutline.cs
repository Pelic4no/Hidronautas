using UnityEngine;
using TMPro;

/// <summary>
/// TextOutline: desenha um contorno em volta de um texto TMP criando cópias pretas
/// do texto levemente deslocadas em 8 direções, ATRÁS do texto original.
///
/// Funciona com qualquer fonte/shader — não depende do contorno do material do TMP
/// (que não estava renderizando neste projeto). Mantém as cópias sincronizadas com
/// o texto original (conteúdo, tamanho, estilo, posição, visibilidade).
/// </summary>
public class TextOutline : MonoBehaviour
{
    private static readonly Vector2[] Dirs =
    {
        new Vector2(-1, -1), new Vector2(0, -1), new Vector2(1, -1),
        new Vector2(-1,  0),                     new Vector2(1,  0),
        new Vector2(-1,  1), new Vector2(0,  1), new Vector2(1,  1),
    };

    private TMP_Text source;
    private Color outlineColor;
    private TMP_Text[] copies;

    // Último estado conhecido (para re-sincronizar só quando muda).
    private string lastText;
    private float  lastSize;
    private int    lastStyle;
    private bool   lastActive;

    public static void Apply(TMP_Text source, Color color)
    {
        if (source == null) return;
        if (source.GetComponent<TextOutline>() != null) return;   // já tem contorno
        var o = source.gameObject.AddComponent<TextOutline>();
        o.source = source;
        o.outlineColor = color;
        o.BuildCopies();
        o.Sync();
    }

    private void BuildCopies()
    {
        var parent = source.transform.parent;
        if (parent == null) return;

        int srcIndex = source.transform.GetSiblingIndex();
        copies = new TMP_Text[Dirs.Length];
        for (int i = 0; i < Dirs.Length; i++)
        {
            var go = new GameObject(source.name + "_OutlineCopy" + i, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(srcIndex);   // antes do original → desenhado atrás
            var c = go.AddComponent<TextMeshProUGUI>();
            c.raycastTarget = false;
            copies[i] = c;
        }
    }

    private void LateUpdate()
    {
        if (source == null) return;
        bool active = source.isActiveAndEnabled;
        if (source.text != lastText || !Mathf.Approximately(source.fontSize, lastSize)
            || (int)source.fontStyle != lastStyle || active != lastActive)
            Sync();
    }

    private void Sync()
    {
        if (source == null || copies == null) return;

        lastText   = source.text;
        lastSize   = source.fontSize;
        lastStyle  = (int)source.fontStyle;
        lastActive = source.isActiveAndEnabled;

        // Espessura proporcional ao tamanho da fonte (2–5 px).
        float off = Mathf.Clamp(source.fontSize * 0.06f, 2f, 5f);

        var srcRT = (RectTransform)source.transform;
        for (int i = 0; i < copies.Length; i++)
        {
            var c = copies[i];
            if (c == null) continue;

            if (c.gameObject.activeSelf != lastActive) c.gameObject.SetActive(lastActive);

            c.font              = source.font;
            c.fontSharedMaterial = source.fontSharedMaterial;
            c.text              = source.text;
            c.fontStyle         = source.fontStyle;
            c.alignment         = source.alignment;
            c.enableAutoSizing  = source.enableAutoSizing;
            c.fontSize          = source.fontSize;
            c.fontSizeMin       = source.fontSizeMin;
            c.fontSizeMax       = source.fontSizeMax;
            c.margin            = source.margin;
            c.richText          = source.richText;
            c.color             = outlineColor;

            var rt = (RectTransform)c.transform;
            rt.anchorMin = srcRT.anchorMin;
            rt.anchorMax = srcRT.anchorMax;
            rt.pivot     = srcRT.pivot;
            rt.sizeDelta = srcRT.sizeDelta;
            rt.anchoredPosition = srcRT.anchoredPosition + Dirs[i] * off;
        }
    }
}
