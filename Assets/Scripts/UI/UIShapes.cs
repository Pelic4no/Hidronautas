using UnityEngine;

/// <summary>
/// Gera sprites procedurais usados pela UI em runtime.
/// </summary>
public static class UIShapes
{
    private static Sprite _roundedRectWithBorder;
    private static Sprite _roundedRect;

    /// <summary>
    /// Retângulo arredondado branco com borda preta, configurado como 9-slice.
    /// O interior branco é tingido pela cor da Image; a borda preta permanece preta
    /// (preto multiplicado por qualquer cor continua preto).
    /// </summary>
    public static Sprite GetRoundedRectWithBorderSprite()
    {
        if (_roundedRectWithBorder != null) return _roundedRectWithBorder;

        const int size = 64;
        const int radius = 16;
        const int borderThickness = 4;

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode   = TextureWrapMode.Clamp;
        tex.name       = "RoundedRectWithBorder";

        var pixels = new Color32[size * size];
        Color32 transparent = new Color32(0, 0, 0, 0);
        Color32 black       = new Color32(0, 0, 0, 255);
        Color32 white       = new Color32(255, 255, 255, 255);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = SDFRoundedRect(x + 0.5f, y + 0.5f, size, size, radius);
                Color32 px;
                if (dist > 0.5f)
                {
                    px = transparent;
                }
                else if (dist > -borderThickness)
                {
                    // Anti-aliasing simples na borda externa
                    if (dist > -0.5f)
                    {
                        byte alpha = (byte)Mathf.Lerp(255f, 0f, Mathf.InverseLerp(-0.5f, 0.5f, dist));
                        px = new Color32(0, 0, 0, alpha);
                    }
                    else
                    {
                        px = black;
                    }
                }
                else
                {
                    px = white;
                }
                pixels[y * size + x] = px;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, false);

        Vector4 sliceBorder = new Vector4(
            radius + borderThickness,
            radius + borderThickness,
            radius + borderThickness,
            radius + borderThickness);

        _roundedRectWithBorder = Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            sliceBorder);
        _roundedRectWithBorder.name = "RoundedRectWithBorder";
        return _roundedRectWithBorder;
    }

    /// <summary>
    /// Retângulo arredondado branco (sem borda), configurado como 9-slice.
    /// Útil para preenchimentos coloridos com cantos arredondados.
    /// </summary>
    public static Sprite GetRoundedRectSprite()
    {
        if (_roundedRect != null) return _roundedRect;

        const int size = 64;
        const int radius = 12;

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode   = TextureWrapMode.Clamp;
        tex.name       = "RoundedRect";

        var pixels = new Color32[size * size];
        Color32 transparent = new Color32(255, 255, 255, 0);
        Color32 white       = new Color32(255, 255, 255, 255);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = SDFRoundedRect(x + 0.5f, y + 0.5f, size, size, radius);
                Color32 px;
                if (dist > 0.5f)
                {
                    px = transparent;
                }
                else if (dist > -0.5f)
                {
                    byte alpha = (byte)Mathf.Lerp(255f, 0f, Mathf.InverseLerp(-0.5f, 0.5f, dist));
                    px = new Color32(255, 255, 255, alpha);
                }
                else
                {
                    px = white;
                }
                pixels[y * size + x] = px;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, false);

        Vector4 sliceBorder = new Vector4(radius, radius, radius, radius);

        _roundedRect = Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            sliceBorder);
        _roundedRect.name = "RoundedRect";
        return _roundedRect;
    }

    /// <summary>
    /// Distância sinalizada de (x,y) até a borda de um retângulo arredondado
    /// que vai de (0,0) até (w,h) com raio r de canto. Negativo = dentro.
    /// </summary>
    private static float SDFRoundedRect(float x, float y, float w, float h, float r)
    {
        float px = Mathf.Abs(x - w * 0.5f);
        float py = Mathf.Abs(y - h * 0.5f);
        float qx = px - (w * 0.5f - r);
        float qy = py - (h * 0.5f - r);
        float ex = Mathf.Max(qx, 0f);
        float ey = Mathf.Max(qy, 0f);
        return Mathf.Sqrt(ex * ex + ey * ey) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }
}
