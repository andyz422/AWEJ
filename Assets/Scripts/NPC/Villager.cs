using UnityEngine;

// Builds an outdoor villager from primitives (a little pill person with a head, hair and an optional hat
// and apron), with their name above them. The model faces local -Z and turns toward the player (ShopkeeperIdle).
public static class Villager
{
    public static Transform Build(Transform parent, NpcDef def)
    {
        float s = def.scale;
        GameObject root = WorldKit.Group("Villager_" + def.name, parent, WorldKit.Flat(def.position), def.facing);

        // Solid, so players walk around them (and spells stop on them, like any wall).
        CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, 0.9f * s, 0f);
        collider.radius = 0.45f * s;
        collider.height = 1.8f * s;

        Transform model = WorldKit.Group("Model", root.transform, Vector3.zero).transform;

        WorldKit.Prim(PrimitiveType.Capsule, model, new Vector3(0f, 0.75f, 0f) * s, new Vector3(0.9f, 0.75f, 0.8f) * s, def.clothes, false);
        if (def.apron)
        {
            WorldKit.Prim(PrimitiveType.Cube, model, new Vector3(0f, 0.65f, -0.37f) * s, new Vector3(0.6f, 0.75f, 0.06f) * s, new Color(0.97f, 0.96f, 0.92f), false);
        }

        // Hands.
        for (int side = -1; side <= 1; side += 2)
        {
            WorldKit.Prim(PrimitiveType.Sphere, model, new Vector3(side * 0.47f, 0.8f, -0.05f) * s, Vector3.one * 0.2f * s, def.skin, false);
        }

        // Head, hair (pushed back so the face shows), eyes and rosy cheeks.
        WorldKit.Prim(PrimitiveType.Sphere, model, new Vector3(0f, 1.55f, 0f) * s, Vector3.one * 0.62f * s, def.skin, false);
        WorldKit.Prim(PrimitiveType.Sphere, model, new Vector3(0f, 1.65f, 0.07f) * s, Vector3.one * 0.64f * s, def.hair, false);
        Color cheek = new Color(1f, 0.6f, 0.6f);
        for (int side = -1; side <= 1; side += 2)
        {
            WorldKit.Prim(PrimitiveType.Sphere, model, new Vector3(side * 0.11f, 1.57f, -0.28f) * s, Vector3.one * 0.08f * s, Color.black, false);
            WorldKit.Prim(PrimitiveType.Sphere, model, new Vector3(side * 0.19f, 1.47f, -0.24f) * s, Vector3.one * 0.08f * s, cheek, false);
        }

        float top = 1.9f;
        if (def.hat.a > 0f)
        {
            WorldKit.Prim(PrimitiveType.Cylinder, model, new Vector3(0f, 1.84f, 0f) * s, new Vector3(0.8f, 0.03f, 0.8f) * s, def.hat, false);
            WorldKit.Prim(PrimitiveType.Cylinder, model, new Vector3(0f, 1.97f, 0f) * s, new Vector3(0.48f, 0.13f, 0.48f) * s, def.hat, false);
            top = 2.1f;
        }

        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        ShopkeeperIdle idle = model.gameObject.AddComponent<ShopkeeperIdle>();
        idle.maxTurn = 170f;

        WorldKit.Label(root.transform, new Vector3(0f, top * s + 0.55f, 0f), def.name, new Color(1f, 0.95f, 0.75f), 0.06f);
        return root.transform;
    }
}
