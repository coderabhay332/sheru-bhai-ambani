using UnityEngine;

/// <summary>
/// Randomises an NPC's look on every spawn: picks one variant child, tints clothing
/// renderers from a palette and slightly varies scale.
/// </summary>
public class NPCCustomize : MonoBehaviour
{
    [Tooltip("Mutually exclusive body/outfit variants. One is enabled per spawn.")]
    public GameObject[] variants;
    [Tooltip("Renderers whose main colour is randomised from the palette.")]
    public Renderer[] clothingRenderers;
    public Color[] palette =
    {
        new Color(0.85f, 0.2f, 0.2f), new Color(0.95f, 0.6f, 0.1f), new Color(0.2f, 0.55f, 0.85f),
        new Color(0.95f, 0.9f, 0.85f), new Color(0.3f, 0.65f, 0.3f), new Color(0.55f, 0.25f, 0.6f),
        new Color(0.95f, 0.8f, 0.2f), new Color(0.2f, 0.2f, 0.25f)
    };
    public Vector2 scaleRange = new Vector2(0.93f, 1.07f);
    public bool randomizeOnEnable = true;

    MaterialPropertyBlock mpb;
    Vector3 baseScale;
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        mpb = new MaterialPropertyBlock();
        baseScale = transform.localScale;
    }

    void OnEnable()
    {
        if (randomizeOnEnable) Randomize();
    }

    public void Randomize()
    {
        if (mpb == null) Awake();
        if (variants != null && variants.Length > 0)
        {
            int pick = Random.Range(0, variants.Length);
            for (int i = 0; i < variants.Length; i++)
                if (variants[i] != null) variants[i].SetActive(i == pick);
        }

        if (clothingRenderers != null && palette != null && palette.Length > 0)
        {
            foreach (var r in clothingRenderers)
            {
                if (r == null) continue;
                Color c = palette[Random.Range(0, palette.Length)];
                r.GetPropertyBlock(mpb);
                mpb.SetColor(ColorId, c);
                mpb.SetColor(BaseColorId, c);
                r.SetPropertyBlock(mpb);
            }
        }

        transform.localScale = baseScale * Random.Range(scaleRange.x, scaleRange.y);
    }
}
