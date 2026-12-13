using UnityEngine;

public class WeaponDef
{
    public string id;
    public string name;
    public string description;
    public int price;
    public int damage = 1;
    public float fireRate = 0.4f;
    public float projectileSpeed = 15f;
    public int projectileCount = 1;
    public float spreadAngle = 0f;
    public float projectileScale = 0.3f;
    public bool pierce = false;
    public Color color = Color.yellow;
}

public static class WeaponCatalog
{
    public const string StarterWeapon = "pea";

    public static readonly WeaponDef[] All =
    {
        new WeaponDef
        {
            id = "pea", name = "Arcane Orb", description = "Blasts a ball of raw magic.",
            price = 0, damage = 1, fireRate = 0.4f, projectileSpeed = 15f,
            color = new Color(0.78f, 0.45f, 1f)
        },
        new WeaponDef
        {
            id = "twin", name = "Twin Wisps", description = "Conjures two wisps side by side.",
            price = 40, damage = 1, fireRate = 0.35f, projectileSpeed = 16f,
            projectileCount = 2, spreadAngle = 8f, color = new Color(0.3f, 0.95f, 1f)
        },
        new WeaponDef
        {
            id = "repeater", name = "Spark Wand", description = "Hold to unleash a stream of sparks.",
            price = 90, damage = 1, fireRate = 0.12f, projectileSpeed = 21f,
            projectileScale = 0.22f, color = new Color(0.45f, 1f, 0.35f)
        },
        new WeaponDef
        {
            id = "scatter", name = "Starfall Tome", description = "Five falling stars for crowds.",
            price = 140, damage = 1, fireRate = 0.65f, projectileSpeed = 14f,
            projectileCount = 5, spreadAngle = 42f, color = new Color(1f, 0.85f, 0.3f)
        },
        new WeaponDef
        {
            id = "frost", name = "Frost Staff", description = "Piercing shards of ice magic.",
            price = 200, damage = 2, fireRate = 0.45f, projectileSpeed = 26f,
            projectileScale = 0.26f, pierce = true, color = new Color(0.7f, 0.9f, 1f)
        },
        new WeaponDef
        {
            id = "ember", name = "Inferno Staff", description = "Hurls huge piercing fireballs.",
            price = 320, damage = 4, fireRate = 0.7f, projectileSpeed = 13f,
            projectileScale = 0.65f, pierce = true, color = new Color(1f, 0.3f, 0.1f)
        }
    };

    public static WeaponDef Get(string id)
    {
        foreach (WeaponDef def in All)
        {
            if (def.id == id)
            {
                return def;
            }
        }
        return null;
    }

    public static WeaponDef GetOrDefault(string id)
    {
        return Get(id) ?? All[0];
    }
}
