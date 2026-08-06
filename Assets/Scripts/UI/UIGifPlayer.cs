using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UIGifPlayer: Reproduz uma sequência de frames PNG (extraídos de um GIF)
/// em um RawImage UI, em loop, durante toda a vida do componente.
///
/// Os frames devem estar em Assets/Resources/{framesResourcePath}/
/// nomeados em ordem alfabética (ex.: gif1_000.png, gif1_001.png, ...).
/// Opcionalmente, um delays.txt na mesma pasta define o atraso de cada frame
/// em centésimos de segundo (CSV em uma única linha). Se ausente, usa fallbackFps.
///
/// Usa RawImage + Texture2D em vez de Image + Sprite para evitar problemas de
/// importação: PNGs em Resources sempre carregam como Texture2D, independente
/// do TextureType definido no inspector.
/// </summary>
[RequireComponent(typeof(RawImage))]
public class UIGifPlayer : MonoBehaviour
{
    [Tooltip("Caminho dentro de Resources/ (sem barra final). Ex.: 'Phase1Sprites/Gif1Frames'.")]
    [SerializeField] private string framesResourcePath;

    [Tooltip("FPS usado caso não exista delays.txt na pasta dos frames.")]
    [SerializeField] private float fallbackFps = 15f;

    private RawImage targetImage;
    private Texture2D[] frames;
    private float[] frameDelays;     // segundos
    private int currentFrame;
    private float timeUntilNext;

    public void SetFramesPath(string path)
    {
        framesResourcePath = path;
        // Reload assim que possível (mesmo se desativado, vai carregar no OnEnable)
        frames = null;
        if (isActiveAndEnabled) ReloadFrames();
    }

    private void Awake()
    {
        targetImage = GetComponent<RawImage>();
    }

    private void OnEnable()
    {
        if (targetImage == null) targetImage = GetComponent<RawImage>();
        if ((frames == null || frames.Length == 0) && !string.IsNullOrEmpty(framesResourcePath))
            ReloadFrames();
    }

    private void ReloadFrames()
    {
        if (string.IsNullOrEmpty(framesResourcePath)) return;

        // Carrega todos os Texture2D na pasta. Resources.LoadAll<Texture2D> devolve em
        // ordem alfabética e funciona independente do TextureType (Sprite/Default).
        var loaded = Resources.LoadAll<Texture2D>(framesResourcePath);
        if (loaded == null || loaded.Length == 0)
        {
            Debug.LogWarning($"[UIGifPlayer] Nenhum Texture2D em Resources/{framesResourcePath}");
            frames = new Texture2D[0];
            return;
        }

        System.Array.Sort(loaded, (a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));
        frames = loaded;

        frameDelays = LoadDelays(framesResourcePath, frames.Length);

        currentFrame = 0;
        ApplyFrame(0);
    }

    private float[] LoadDelays(string path, int frameCount)
    {
        var delays = new float[frameCount];
        float fallback = fallbackFps > 0f ? 1f / fallbackFps : 1f / 15f;

        var ta = Resources.Load<TextAsset>(path + "/delays");
        if (ta != null && !string.IsNullOrWhiteSpace(ta.text))
        {
            var parts = ta.text.Trim().Split(',');
            for (int i = 0; i < frameCount; i++)
            {
                if (i < parts.Length && int.TryParse(parts[i].Trim(), out int hundredths) && hundredths > 0)
                    delays[i] = hundredths / 100f;
                else
                    delays[i] = fallback;
            }
        }
        else
        {
            for (int i = 0; i < frameCount; i++) delays[i] = fallback;
        }
        return delays;
    }

    private void Update()
    {
        if (frames == null || frames.Length <= 1) return;

        timeUntilNext -= Time.unscaledDeltaTime;
        if (timeUntilNext > 0f) return;

        currentFrame = (currentFrame + 1) % frames.Length;
        ApplyFrame(currentFrame);
    }

    private void ApplyFrame(int index)
    {
        if (targetImage == null) targetImage = GetComponent<RawImage>();
        if (targetImage != null && index >= 0 && index < frames.Length)
        {
            targetImage.texture = frames[index];
            targetImage.color = Color.white;
        }
        timeUntilNext = (frameDelays != null && index < frameDelays.Length) ? frameDelays[index] : 1f / fallbackFps;
    }
}
