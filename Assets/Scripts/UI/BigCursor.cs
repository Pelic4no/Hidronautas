using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// BigCursor: substitui o cursor do mouse por uma seta AMARELA grande com contorno
/// preto, para ficar fácil de encontrar/seguir. Gerado por código (não precisa de
/// imagem) e aplicado em modo software (permite cursor maior que o padrão do SO).
///
/// Criado automaticamente no início do jogo e reaplicado a cada cena.
/// </summary>
public class BigCursor : MonoBehaviour
{
    private const int Size = 64;   // tamanho do cursor em pixels (padrão do SO ~32)

    // Seta clássica (espaço 0..1, origem no canto sup. esq. = a ponta), y para baixo.
    private static readonly Vector2[] Arrow =
    {
        new Vector2(0.00f, 0.00f),
        new Vector2(0.00f, 0.72f),
        new Vector2(0.20f, 0.56f),
        new Vector2(0.31f, 0.82f),
        new Vector2(0.46f, 0.76f),
        new Vector2(0.34f, 0.50f),
        new Vector2(0.58f, 0.50f),
    };

    private static BigCursor instance;
    private Texture2D cursorTex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("BigCursor");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<BigCursor>();
    }

    private void Awake()
    {
        cursorTex = BuildArrowTexture();
        Apply();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Apply();

    private void Apply()
    {
        // Hotspot no canto superior esquerdo (a ponta da seta).
        if (cursorTex != null)
            Cursor.SetCursor(cursorTex, Vector2.zero, CursorMode.ForceSoftware);
    }

    private static Texture2D BuildArrowTexture()
    {
        var clear  = new Color(0f, 0f, 0f, 0f);
        var yellow = new Color(1f, 0.92f, 0f, 1f);
        var black  = Color.black;

        var fill = new Color[Size * Size];

        // 1) Preenche a seta de amarelo (testando ponto-dentro-do-polígono).
        for (int ty = 0; ty < Size; ty++)
        {
            for (int tx = 0; tx < Size; tx++)
            {
                int imgY = (Size - 1) - ty;            // textura é bottom-up; imagem é top-down
                float nx = tx   / (float)Size;
                float ny = imgY / (float)Size;
                fill[ty * Size + tx] = PointInPolygon(Arrow, nx, ny) ? yellow : clear;
            }
        }

        // 2) Contorno preto: pixel vazio que tem amarelo por perto (raio 2) vira preto.
        var outlined = (Color[])fill.Clone();
        for (int ty = 0; ty < Size; ty++)
        {
            for (int tx = 0; tx < Size; tx++)
            {
                if (fill[ty * Size + tx].a > 0f) continue;     // já é amarelo
                if (HasYellowNear(fill, tx, ty, 2))
                    outlined[ty * Size + tx] = black;
            }
        }

        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels(outlined);
        tex.Apply();
        return tex;
    }

    private static bool HasYellowNear(Color[] px, int cx, int cy, int radius)
    {
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                int x = cx + dx, y = cy + dy;
                if (x < 0 || x >= Size || y < 0 || y >= Size) continue;
                if (px[y * Size + x].a > 0f) return true;
            }
        }
        return false;
    }

    private static bool PointInPolygon(Vector2[] poly, float x, float y)
    {
        bool inside = false;
        int j = poly.Length - 1;
        for (int i = 0; i < poly.Length; i++)
        {
            if (((poly[i].y > y) != (poly[j].y > y)) &&
                (x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                inside = !inside;
            j = i;
        }
        return inside;
    }
}
