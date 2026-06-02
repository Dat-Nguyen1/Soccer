// ThrowAimRenderer.cs
using UnityEngine;

/// <summary>
/// Draws a dotted parabolic arc preview while the player is aiming a throw.
/// Uses a LineRenderer driven by real projectile-motion math so the preview
/// matches the actual flight path exactly.
///
/// Setup:
///   1. Add this component to the same GameObject as PlayerInteract.
///   2. Assign a simple dot/circle Sprite to "Dot Sprite" in the Inspector,
///      OR leave it null — it will fall back to Unity's built-in particle dot.
///   3. Optionally tweak dot count, spacing, and colours.
///
/// The arc accounts for the object's gravity scale (gravityScale = 1 by default).
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class ThrowAimRenderer : MonoBehaviour
{
    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Arc Shape")]
    [Tooltip("How many points make up the arc line. More = smoother curve.")]
    [SerializeField] private int arcPointCount = 30;

    [Tooltip("Total time (seconds) simulated into the future for the preview.")]
    [SerializeField] private float simulationTime = 1.8f;

    [Tooltip("Gravity scale of the thrown object's Rigidbody2D (usually 1).")]
    [SerializeField] private float gravityScale = 1f;

    [Header("Dot Appearance")]
    [Tooltip("Width of each dot segment.")]
    [SerializeField] private float dotWidth = 0.12f;

    [Tooltip("Gap between dots as a 0-1 fraction of the spacing.")]
    [Range(0f, 0.95f)]
    [SerializeField] private float gapFraction = 0.55f;

    [Tooltip("Colour at the launch end of the arc.")]
    [SerializeField] private Color colorStart = Color.white;

    [Tooltip("Colour at the far end of the arc (fades out).")]
    [SerializeField] private Color colorEnd = new Color(1f, 1f, 1f, 0f);

    [Tooltip("Optional sprite for dots. Leave null to use the default round cap.")]
    [SerializeField] private Sprite dotSprite;

    // ── Runtime ───────────────────────────────────────────────────────────────
    private LineRenderer lr;
    private Vector3[] points;

    // ── Unity ─────────────────────────────────────────────────────────────────

    private void Awake()
    {
        lr = GetComponent<LineRenderer>();
        ConfigureLineRenderer();
        lr.enabled = false;

        points = new Vector3[arcPointCount];
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// Call every frame while aiming to refresh the arc.
    public void UpdateArc(Vector3 origin, Vector2 direction, float force)
    {
        float g = Physics2D.gravity.y * gravityScale;
        float dt = simulationTime / (arcPointCount - 1);
        Vector2 v0 = direction.normalized * force;

        for (int i = 0; i < arcPointCount; i++)
        {
            float t = i * dt;
            float x = origin.x + v0.x * t;
            float y = origin.y + v0.y * t + 0.5f * g * t * t;
            points[i] = new Vector3(x, y, origin.z);
        }

        lr.positionCount = arcPointCount;
        lr.SetPositions(points);
    }

    /// Show the arc renderer.
    public void Show() => lr.enabled = true;

    /// Hide the arc renderer.
    public void Hide() => lr.enabled = false;

    // ── Setup ─────────────────────────────────────────────────────────────────

    private void ConfigureLineRenderer()
    {
        lr.useWorldSpace = true;
        lr.loop = false;
        lr.numCapVertices = 4;
        lr.numCornerVertices = 2;
        lr.startWidth = dotWidth;
        lr.endWidth = dotWidth;

        // Dotted look via a repeating texture with gap fraction controlled by tiling
        lr.textureMode = LineTextureMode.RepeatPerSegment;

        // Colour gradient: opaque at start, transparent at end
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(colorStart, 0f), new GradientColorKey(colorEnd, 1f) },
            new[] { new GradientAlphaKey(colorStart.a, 0f), new GradientAlphaKey(0f, 1f) }
        );
        lr.colorGradient = grad;

        // Material — use Sprites/Default if no custom material is set
        if (lr.sharedMaterial == null)
        {
            lr.sharedMaterial = CreateDotMaterial();
        }

        // Render above sprites but below UI
        lr.sortingLayerName = "Default";
        lr.sortingOrder = 10;
    }

    /// Creates a simple unlit material that shows dots via alpha-cutout texture.
    /// If you have a custom dot sprite, it's used as the texture.
    private Material CreateDotMaterial()
    {
        // Use the built-in Sprites/Default shader — works in both URP and Built-in
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Transparent");
        if (shader == null) shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");

        var mat = new Material(shader);
        mat.name = "ThrowArcDot";

        if (dotSprite != null)
        {
            mat.mainTexture = dotSprite.texture;
        }
        else
        {
            // Procedurally generate a small circle texture for the dots
            mat.mainTexture = GenerateCircleTex(32);
        }

        // Tile the texture so we get repeating dots with gaps
        // gapFraction controls how much of each tile is transparent
        mat.mainTextureScale = new Vector2(1f / (1f - gapFraction), 1f);

        return mat;
    }

    /// Generates a white-circle-on-transparent texture programmatically.
    private static Texture2D GenerateCircleTex(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float half = size / 2f;
        float r2 = (half * 0.85f) * (half * 0.85f); // slightly inset circle

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - half + 0.5f;
                float dy = y - half + 0.5f;
                float a = (dx * dx + dy * dy) <= r2 ? 1f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return tex;
    }
}