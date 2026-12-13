using System.Collections.Generic;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float speed = 15f;
    public int damage = 1;
    public float lifetime = 5f;
    public bool fromEnemy = false;
    public bool pierce = false;

    // A visual copy of a shot simulated elsewhere (co-op): it stops where it hits but deals no damage.
    public bool cosmetic = false;

    private Vector3 direction = Vector3.forward;
    private bool initialized = false;
    private readonly HashSet<Enemy> alreadyHit = new HashSet<Enemy>();

    // Player shots are spells: a glowing orb with a halo, a trail and sparks.
    private bool magic = false;
    private Color spellColor = Color.white;
    private Transform halo;
    private TrailRenderer trail;
    private float age = 0f;
    private float sparkTimer = 0f;

    private static GameObject prefab;

    public static Projectile Spawn(ShotData shot, bool cosmeticOnly)
    {
        if (prefab == null)
        {
            prefab = Resources.Load<GameObject>("Prefabs/Projectile");
            if (prefab == null)
            {
                return null;
            }
        }
        Vector3 direction = shot.direction.sqrMagnitude > 0.0001f ? shot.direction.normalized : Vector3.forward;
        GameObject obj = Instantiate(prefab, shot.origin, Quaternion.LookRotation(direction));
        Projectile projectile = obj.GetComponent<Projectile>();
        if (projectile != null)
        {
            projectile.Initialize(direction, shot.speed, shot.damage);
            projectile.Configure(shot.fromEnemy, shot.pierce, shot.color, shot.scale);
            projectile.cosmetic = cosmeticOnly;
        }
        return projectile;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= lifetime)
        {
            Vanish(false);
            return;
        }

        if (!initialized)
        {
            return;
        }

        if (magic)
        {
            AnimateSpell();
        }

        // Sweep along this frame's movement instead of relying on trigger events,
        // which don't fire reliably against CharacterControllers and miss fast shots.
        float distance = speed * Time.deltaTime;
        float radius = transform.localScale.x * 0.5f;
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, radius, direction, distance, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (HandleHit(hit.collider))
            {
                transform.position += direction * hit.distance;
                Vanish(true);
                return;
            }
        }

        transform.position += direction * distance;
    }

    public void Initialize(Vector3 dir, float spd, int dmg)
    {
        direction = dir.normalized;
        speed = spd;
        damage = dmg;
        initialized = true;
        transform.rotation = Quaternion.LookRotation(direction);
    }

    public void Configure(bool enemyOwned, bool piercing, Color color, float scale)
    {
        fromEnemy = enemyOwned;
        pierce = piercing;
        transform.localScale = Vector3.one * scale;

        Renderer projectileRenderer = GetComponent<Renderer>();
        if (enemyOwned)
        {
            if (projectileRenderer != null)
            {
                projectileRenderer.sharedMaterial = WorldKit.Colored(color);
            }
            return;
        }

        // A spell: swap the plain ball for a glowing orb.
        magic = true;
        spellColor = color;
        if (projectileRenderer != null)
        {
            projectileRenderer.enabled = false;
        }

        Color glow = color;
        glow.a = 0.75f;
        halo = MagicFx.Glow(transform, Vector3.zero, 3.4f, glow, false).transform;
        MagicFx.Glow(transform, Vector3.zero, 1.2f, Color.Lerp(color, Color.white, 0.6f), true);
        trail = MagicFx.Trail(transform, color, scale * 0.9f);
        MagicFx.Flash(transform.position, color, scale * 6f);
    }

    void AnimateSpell()
    {
        float pulse = 1f + 0.18f * Mathf.Sin(age * 22f);
        halo.localScale = Vector3.one * 3.4f * pulse;

        sparkTimer -= Time.deltaTime;
        if (sparkTimer <= 0f)
        {
            sparkTimer = 0.04f;
            float scale = transform.localScale.x;
            Vector3 jitter = Random.insideUnitSphere * scale * 0.6f;
            Vector3 drift = Random.insideUnitSphere * 0.8f + Vector3.up * 0.4f;
            Color sparkColor = Random.value < 0.4f ? Color.Lerp(spellColor, Color.white, 0.7f) : spellColor;
            MagicFx.Spark(transform.position + jitter, drift, sparkColor, scale * Random.Range(0.4f, 0.7f), Random.Range(0.25f, 0.4f), true);
        }
    }

    // Ends the shot; spells leave a burst (or a small fizzle when they run out) and let their trail fade.
    void Vanish(bool hitSomething)
    {
        if (magic)
        {
            float scale = transform.localScale.x;
            MagicFx.Burst(transform.position, spellColor, hitSomething ? scale : scale * 0.5f, hitSomething ? 10 : 4);

            if (trail != null)
            {
                trail.transform.SetParent(null, true);
                trail.emitting = false;
                Destroy(trail.gameObject, trail.time);
            }
        }
        Destroy(gameObject);
    }

    // Returns true when the projectile should stop here.
    bool HandleHit(Collider other)
    {
        Enemy enemy = other.GetComponentInParent<Enemy>();

        if (fromEnemy)
        {
            if (enemy != null)
            {
                return false;
            }

            if (other.CompareTag("Player"))
            {
                PlayerAvatar avatar = other.GetComponent<PlayerAvatar>();
                if (avatar != null && avatar.IsDowned)
                {
                    return false; // shots pass over downed players
                }
                if (!cosmetic && avatar != null)
                {
                    avatar.Hurt(damage);
                }
            }
            return true;
        }

        if (other.CompareTag("Player"))
        {
            return false;
        }

        if (enemy != null)
        {
            if (alreadyHit.Add(enemy))
            {
                if (!cosmetic)
                {
                    enemy.TakeDamage(damage);
                }
                if (magic && pierce)
                {
                    // Piercing spells keep going; mark each enemy they pass through.
                    MagicFx.Burst(transform.position, spellColor, transform.localScale.x * 0.7f, 6);
                }
            }
            return !pierce;
        }

        return true;
    }
}
