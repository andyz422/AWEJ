using UnityEngine;

// A shop pedestal: shows an item model with a live name/price label and sells it on interact.
public class ItemPedestal : MonoBehaviour
{
    public string itemId;
    public TextMesh label;

    private float refreshTimer;

    void Update()
    {
        refreshTimer -= Time.deltaTime;
        if (refreshTimer <= 0f && label != null)
        {
            label.text = ShopCatalog.GetLabel(itemId);
            refreshTimer = 0.25f;
        }
    }

    public static ItemPedestal Create(Transform parent, Vector3 localPosition, string itemId)
    {
        GameObject root = WorldKit.Group("Pedestal_" + itemId, parent, localPosition);
        Transform t = root.transform;

        WorldKit.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.5f, 0f), new Vector3(1.3f, 0.5f, 1.3f), new Color(0.55f, 0.52f, 0.5f));
        WorldKit.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 1.02f, 0f), new Vector3(1.5f, 0.04f, 1.5f), new Color(0.75f, 0.6f, 0.3f), false);

        GameObject model = WorldKit.Group("Model", t, new Vector3(0f, 1.75f, 0f));
        BuildModel(model.transform, itemId);
        model.AddComponent<Spinner>().degreesPerSecond = new Vector3(0f, 70f, 0f);
        model.AddComponent<Bobber>().amplitude = 0.12f;

        ItemPedestal pedestal = root.AddComponent<ItemPedestal>();
        pedestal.itemId = itemId;
        pedestal.label = WorldKit.Label(t, new Vector3(0f, 3f, 0f), ShopCatalog.GetLabel(itemId), Color.white, 0.075f);
        return pedestal;
    }

    // Magic weapons: a spellbook for spreads, a tall staff for piercing spells, a wand otherwise,
    // each topped with glowing orbs (one per shot, up to three) sized like the spell.
    static void BuildSpellModel(Transform t, WeaponDef weapon, Color color)
    {
        Color gold = new Color(0.85f, 0.68f, 0.25f);
        Color wood = new Color(0.42f, 0.27f, 0.16f);
        int orbs = Mathf.Clamp(weapon.projectileCount, 1, 3);
        float orbSize = Mathf.Lerp(0.2f, 0.38f, Mathf.InverseLerp(0.22f, 0.65f, weapon.projectileScale));
        Vector3 orbCenter;

        if (weapon.projectileCount >= 4)
        {
            // Open spellbook with the spell hovering above its pages.
            Color cover = Color.Lerp(color, new Color(0.3f, 0.12f, 0.1f), 0.6f);
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject coverHalf = WorldKit.Prim(PrimitiveType.Cube, t, new Vector3(side * 0.22f, -0.2f, 0f), new Vector3(0.42f, 0.04f, 0.56f), cover, false);
                coverHalf.transform.localRotation = Quaternion.Euler(0f, 0f, side * -12f);
                GameObject pages = WorldKit.Prim(PrimitiveType.Cube, t, new Vector3(side * 0.21f, -0.16f, 0f), new Vector3(0.38f, 0.05f, 0.5f), new Color(0.96f, 0.92f, 0.8f), false);
                pages.transform.localRotation = Quaternion.Euler(0f, 0f, side * -12f);
            }
            WorldKit.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, -0.21f, 0f), new Vector3(0.06f, 0.28f, 0.06f), gold, false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            orbCenter = new Vector3(0f, 0.2f, 0f);
        }
        else if (weapon.pierce)
        {
            // Staff with a forked head cradling the orb.
            WorldKit.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, -0.25f, 0f), new Vector3(0.09f, 0.6f, 0.09f), wood, false);
            WorldKit.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.36f, 0f), new Vector3(0.16f, 0.04f, 0.16f), gold, false);
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject prong = WorldKit.Prim(PrimitiveType.Cube, t, new Vector3(side * 0.13f, 0.52f, 0f), new Vector3(0.05f, 0.3f, 0.05f), gold, false);
                prong.transform.localRotation = Quaternion.Euler(0f, 0f, side * -20f);
            }
            orbCenter = new Vector3(0f, 0.58f, 0f);
        }
        else
        {
            // Short wand.
            WorldKit.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, -0.15f, 0f), new Vector3(0.07f, 0.38f, 0.07f), wood, false);
            WorldKit.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, -0.3f, 0f), new Vector3(0.1f, 0.1f, 0.1f), gold, false);
            WorldKit.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.23f, 0f), new Vector3(0.12f, 0.03f, 0.12f), gold, false);
            orbCenter = new Vector3(0f, 0.38f, 0f);
        }

        Color glow = color;
        glow.a = 0.7f;
        for (int i = 0; i < orbs; i++)
        {
            float x = orbs > 1 ? Mathf.Lerp(-0.18f, 0.18f, i / (float)(orbs - 1)) : 0f;
            float y = orbs == 3 && i == 1 ? 0.1f : 0f;
            Vector3 position = orbCenter + new Vector3(x, y, 0f);
            MagicFx.Glow(t, position, orbSize * 3f, glow, false);
            MagicFx.Glow(t, position, orbSize, Color.Lerp(color, Color.white, 0.6f), true);
        }
    }

    static void BuildModel(Transform t, string itemId)
    {
        Color color = ShopCatalog.GetItemColor(itemId);
        WeaponDef weapon = WeaponCatalog.Get(itemId);

        if (weapon != null)
        {
            BuildSpellModel(t, weapon, color);
            return;
        }

        switch (itemId)
        {
            case "potion":
                WorldKit.Prim(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one * 0.55f, color, false);
                WorldKit.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.35f, 0f), new Vector3(0.18f, 0.12f, 0.18f), new Color(0.85f, 0.95f, 1f), false);
                WorldKit.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.5f, 0f), new Vector3(0.2f, 0.05f, 0.2f), new Color(0.6f, 0.4f, 0.2f), false);
                break;
            case "hp":
                WorldKit.Prim(PrimitiveType.Sphere, t, new Vector3(-0.16f, 0.1f, 0f), Vector3.one * 0.4f, color, false);
                WorldKit.Prim(PrimitiveType.Sphere, t, new Vector3(0.16f, 0.1f, 0f), Vector3.one * 0.4f, color, false);
                WorldKit.Prim(PrimitiveType.Cube, t, new Vector3(0f, -0.1f, 0f), new Vector3(0.38f, 0.38f, 0.38f), color, false)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                break;
            case "dmg":
                WorldKit.Prim(PrimitiveType.Cube, t, Vector3.zero, Vector3.one * 0.45f, color, false)
                    .transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
                WorldKit.Prim(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one * 0.5f, new Color(1f, 0.9f, 0.6f), false);
                break;
            case "rate":
                for (int i = 0; i < 5; i++)
                {
                    WorldKit.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, -0.3f + i * 0.15f, 0f), new Vector3(0.45f, 0.03f, 0.45f), color, false);
                }
                WorldKit.Prim(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.12f, 0.35f, 0.12f), new Color(0.3f, 0.3f, 0.3f), false);
                break;
            case "boots":
                for (int side = -1; side <= 1; side += 2)
                {
                    WorldKit.Prim(PrimitiveType.Cube, t, new Vector3(side * 0.18f, 0.05f, 0f), new Vector3(0.22f, 0.45f, 0.25f), color, false);
                    WorldKit.Prim(PrimitiveType.Cube, t, new Vector3(side * 0.18f, -0.12f, 0.15f), new Vector3(0.22f, 0.12f, 0.35f), color, false);
                    WorldKit.Prim(PrimitiveType.Cube, t, new Vector3(side * 0.3f, 0.1f, -0.05f), new Vector3(0.04f, 0.2f, 0.3f), Color.white, false);
                }
                break;
            default:
                WorldKit.Prim(PrimitiveType.Cube, t, Vector3.zero, Vector3.one * 0.45f, color, false);
                break;
        }
    }
}
