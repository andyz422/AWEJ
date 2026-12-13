using UnityEngine;

// Glowing visuals for spells: soft halo and orb sprites, trails, sparks, cast flashes and impact bursts.
// Everything draws with Sprites/Default, which is unlit (so it reads as glowing) and always included in builds.
public static class MagicFx
{
    private static Sprite glowSprite;
    private static Sprite orbSprite;
    private static Material trailMaterial;

    // A soft falloff: the outer glow around a spell.
    public static Sprite GlowSprite
    {
        get
        {
            if (glowSprite == null)
            {
                glowSprite = MakeSprite(false);
            }
            return glowSprite;
        }
    }

    // A disc with a soft rim: the bright core of a spell.
    public static Sprite OrbSprite
    {
        get
        {
            if (orbSprite == null)
            {
                orbSprite = MakeSprite(true);
            }
            return orbSprite;
        }
    }

    public static Material TrailMaterial
    {
        get
        {
            if (trailMaterial == null)
            {
                trailMaterial = new Material(Shader.Find("Sprites/Default"));
            }
            return trailMaterial;
        }
    }

    static Sprite MakeSprite(bool hardEdge)
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color32[] pixels = new Color32[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = hardEdge ? Mathf.Clamp01((1f - d) / 0.3f) : Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    // A camera-facing glow sprite parented to something. Size is in the parent's local units.
    public static SpriteRenderer Glow(Transform parent, Vector3 localPosition, float size, Color color, bool core)
    {
        GameObject obj = new GameObject(core ? "SpellCore" : "SpellGlow");
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPosition;
        obj.transform.localScale = Vector3.one * size;

        SpriteRenderer sprite = obj.AddComponent<SpriteRenderer>();
        sprite.sprite = core ? OrbSprite : GlowSprite;
        sprite.color = color;
        sprite.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sprite.receiveShadows = false;
        // Draw the core over its own glow.
        sprite.sortingOrder = core ? 1 : 0;

        obj.AddComponent<Billboard>();
        return sprite;
    }

    public static TrailRenderer Trail(Transform parent, Color color, float width)
    {
        GameObject obj = new GameObject("SpellTrail");
        obj.transform.SetParent(parent, false);

        TrailRenderer trail = obj.AddComponent<TrailRenderer>();
        trail.sharedMaterial = TrailMaterial;
        trail.time = 0.2f;
        trail.minVertexDistance = 0.05f;
        trail.widthMultiplier = width;
        trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        trail.numCapVertices = 4;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.Lerp(color, Color.white, 0.5f), 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gradient;
        return trail;
    }

    // A free-floating mote that drifts, shrinks and fades away.
    public static void Spark(Vector3 position, Vector3 velocity, Color color, float size, float life, bool core = false)
    {
        GameObject obj = new GameObject("SpellSpark");
        obj.transform.position = position;

        SpriteRenderer sprite = obj.AddComponent<SpriteRenderer>();
        sprite.sprite = core ? OrbSprite : GlowSprite;
        sprite.color = color;
        sprite.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sprite.receiveShadows = false;
        obj.AddComponent<Billboard>();

        MagicMote mote = obj.AddComponent<MagicMote>();
        mote.velocity = velocity;
        mote.life = life;
        mote.startSize = size;
        mote.endSize = size * 0.2f;
        mote.color = color;
    }

    // A quick swelling flash, where a spell is cast.
    public static void Flash(Vector3 position, Color color, float size)
    {
        GameObject obj = new GameObject("SpellFlash");
        obj.transform.position = position;

        SpriteRenderer sprite = obj.AddComponent<SpriteRenderer>();
        sprite.sprite = GlowSprite;
        sprite.color = color;
        sprite.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        obj.AddComponent<Billboard>();

        MagicMote mote = obj.AddComponent<MagicMote>();
        mote.life = 0.16f;
        mote.startSize = size * 0.5f;
        mote.endSize = size;
        mote.color = color;
    }

    // A flash plus a scatter of sparks, where a spell lands.
    public static void Burst(Vector3 position, Color color, float size, int sparks)
    {
        Flash(position, Color.Lerp(color, Color.white, 0.3f), size * 5f);
        for (int i = 0; i < sparks; i++)
        {
            Vector3 velocity = Random.onUnitSphere * Random.Range(2f, 5f) * Mathf.Max(0.6f, size * 2.5f);
            Color sparkColor = Random.value < 0.35f ? Color.Lerp(color, Color.white, 0.7f) : color;
            Spark(position, velocity, sparkColor, size * Random.Range(0.5f, 0.9f), Random.Range(0.25f, 0.45f), true);
        }
    }
}

public class MagicMote : MonoBehaviour
{
    public Vector3 velocity;
    public float life = 0.3f;
    public float startSize = 0.1f;
    public float endSize = 0.02f;
    public Color color = Color.white;

    private SpriteRenderer sprite;
    private float age;

    void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = age / life;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += velocity * Time.deltaTime;
        velocity *= Mathf.Max(0f, 1f - 4f * Time.deltaTime);
        transform.localScale = Vector3.one * Mathf.Lerp(startSize, endSize, t);

        Color c = color;
        c.a *= 1f - t;
        sprite.color = c;
    }
}
