using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Continuous rainbow colour animation for boost arrows and other visual markers.
/// Supports 3D renderers, SpriteRenderers, UI Images and legacy UI Text.
/// </summary>
public sealed class ColorChanger : MonoBehaviour
{
    [Header("Cài đặt tốc độ")]
    [Tooltip("Tốc độ chạy qua dải màu cầu vồng.")]
    [Min(0f)] public float speed = 1.0f;

    [SerializeField, Range(0f, 1f)] private float saturation = 1f;
    [SerializeField, Range(0f, 1f)] private float brightness = 1f;
    [Tooltip("Tăng màu phát sáng cho material URP có bật Emission.")]
    [SerializeField, Range(0f, 5f)] private float emissionMultiplier = 1.5f;
    [SerializeField] private bool useUnscaledTime;

    private Renderer[] meshRenderers;
    private SpriteRenderer[] spriteRenderers;
    private Image uiImage;
    private Text uiText;
    private MaterialPropertyBlock propertyBlock;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int TintColorId = Shader.PropertyToID("_TintColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    // Explicit palette makes the seven rainbow hues obvious even when the
    // source texture already has a strong blue tint.
    private static readonly Color[] RainbowPalette =
    {
        new Color(1f, 0f, 0f, 1f),       // Red
        new Color(1f, 0.28f, 0f, 1f),    // Orange
        new Color(1f, 1f, 0f, 1f),       // Yellow
        new Color(0.1f, 1f, 0.05f, 1f), // Green
        new Color(0f, 1f, 1f, 1f),       // Cyan
        new Color(0.05f, 0.2f, 1f, 1f), // Blue
        new Color(0.9f, 0.05f, 1f, 1f)  // Magenta
    };

    private void Awake()
    {
        // Get children too, so the script works when placed on a BoostPad parent.
        meshRenderers = GetComponentsInChildren<Renderer>(true);
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        uiImage = GetComponentInChildren<Image>(true);
        uiText = GetComponentInChildren<Text>(true);
        propertyBlock = new MaterialPropertyBlock();
    }

    private void Update()
    {
        float currentTime = useUnscaledTime ? Time.unscaledTime : Time.time;
        float hue = Mathf.Repeat(currentTime * speed, 1f);
        Color nextColor = EvaluateRainbow(hue);

        ApplyToMeshes(nextColor);

        if (spriteRenderers != null)
        {
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] != null)
                    spriteRenderers[i].color = nextColor;
            }
        }

        if (uiImage != null)
            uiImage.color = nextColor;

        if (uiText != null)
            uiText.color = nextColor;
    }

    private void ApplyToMeshes(Color color)
    {
        if (meshRenderers == null)
            return;

        for (int i = 0; i < meshRenderers.Length; i++)
        {
            Renderer renderer = meshRenderers[i];
            if (renderer == null)
                continue;

            propertyBlock.Clear();

            // Different assets use different shader property names. Set all
            // supported colour channels instead of assuming only _BaseColor.
            Material material = renderer.sharedMaterial;
            if (material != null)
            {
                if (material.HasProperty(BaseColorId))
                    propertyBlock.SetColor(BaseColorId, color);
                if (material.HasProperty(ColorId))
                    propertyBlock.SetColor(ColorId, color);
                if (material.HasProperty(TintColorId))
                    propertyBlock.SetColor(TintColorId, color);
                if (material.HasProperty(EmissionColorId))
                {
                    Color emissionColor = color * emissionMultiplier;
                    emissionColor.a = color.a;
                    propertyBlock.SetColor(EmissionColorId, emissionColor);
                }
            }

            renderer.SetPropertyBlock(propertyBlock);
        }
    }

    private Color EvaluateRainbow(float normalizedTime)
    {
        if (RainbowPalette.Length == 0)
            return Color.white;

        float scaled = Mathf.Repeat(normalizedTime, 1f) * RainbowPalette.Length;
        int fromIndex = Mathf.FloorToInt(scaled) % RainbowPalette.Length;
        int toIndex = (fromIndex + 1) % RainbowPalette.Length;
        float blend = scaled - Mathf.Floor(scaled);

        Color result = Color.Lerp(RainbowPalette[fromIndex], RainbowPalette[toIndex], blend);
        result.a = 1f;
        result = Color.Lerp(Color.white, result, saturation);
        result *= brightness;
        result.a = 1f;
        return result;
    }
}
