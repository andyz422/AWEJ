using UnityEngine;

public enum WallSide { North, South, East, West }
// Home: a lived-in building that can't be entered; knocking shows its doorLines.
public enum BuildingType { Shop, Battle, Home }
public enum BuildingStyle { House, Tent, Hut, Mushroom, Dome, Tower, Arena, Stump }
public enum AreaTheme { Town, Forest, Desert, Snow, Volcano }

public class BattleDef
{
    public EnemyType[][] waves;
    public int reward;
    public int repeatReward;
    public Vector2 arenaSize = new Vector2(36f, 30f);
    public int coverPillars = 4;
    // Optional story line added to the first-clear message.
    public string victoryMessage = "";
}

// A villager standing outdoors. Talking shows `lines`; once `afterBattle` is cleared they say `afterLines` instead.
public class NpcDef
{
    public string name;
    public Vector2 position;
    // Yaw in degrees, same convention as buildings: 0 faces south.
    public float facing;
    public float scale = 1f;
    public Color clothes = new Color(0.5f, 0.6f, 0.8f);
    public Color skin = new Color(1f, 0.85f, 0.7f);
    public Color hair = new Color(0.4f, 0.25f, 0.15f);
    // Clear (alpha 0) for no hat.
    public Color hat = Color.clear;
    public bool apron = false;

    public string[] lines = new string[0];
    public string afterBattle = "";
    public string[] afterLines = new string[0];
}

public class BuildingDef
{
    public string id;
    public string name;
    public BuildingType type;
    public BuildingStyle style;

    // Center of the footprint on the ground (world X, Z) and its width (local X) / depth (local Z).
    public Vector2 position;
    public Vector2 size = new Vector2(12f, 10f);
    // Yaw in degrees. 0 = door faces south (toward the camera), 90 = west, -90 = east, 180 = north.
    public float facing;

    public Color bodyColor = new Color(0.9f, 0.85f, 0.7f);
    public Color roofColor = new Color(0.6f, 0.25f, 0.2f);
    public Color trimColor = new Color(0.35f, 0.22f, 0.12f);

    // Shop
    public string[] stock = new string[0];
    public string[] shopkeeperLines = new string[0];

    // Battle
    public BattleDef battle;
    // Replaces "BATTLE" on the sign until the battle is won, e.g. "TAKEN BY THIEVES".
    public string battleTag = "";

    // Home: who lives here and what they say when you knock.
    public string[] doorLines = new string[0];

    // Interior look
    public string interiorFloorMaterial = "";
    public Color interiorFloorColor = new Color(0.55f, 0.38f, 0.22f);
    public Color interiorWallColor = new Color(0.85f, 0.78f, 0.62f);

    public Quaternion Rotation
    {
        get { return Quaternion.Euler(0f, facing, 0f); }
    }

    // World direction the door faces.
    public Vector3 Front
    {
        get { return Rotation * Vector3.back; }
    }

    // Distance from the footprint center to the face of the door; depends on the style's shape.
    public float DoorDepth
    {
        get
        {
            switch (style)
            {
                case BuildingStyle.Mushroom: return size.x * 0.35f;
                case BuildingStyle.Dome: return size.y * 0.5f + 1.5f;
                case BuildingStyle.Hut:
                case BuildingStyle.Tower:
                case BuildingStyle.Arena:
                case BuildingStyle.Stump: return size.x * 0.5f;
                default: return size.y * 0.5f;
            }
        }
    }

    // Where the player stands after walking out of this building.
    public Vector3 ExitSpot
    {
        get { return WorldKit.Flat(position) + Front * (DoorDepth + 3.5f); }
    }
}

public class PathDef
{
    public Vector2 from;
    public Vector2 to;
    public float width = 6f;

    public PathDef(float x1, float z1, float x2, float z2, float width = 6f)
    {
        from = new Vector2(x1, z1);
        to = new Vector2(x2, z2);
        this.width = width;
    }
}

// Lava strip or pool. Bridges are rectangles inside the hazard that are safe to walk on.
public class HazardDef
{
    public Vector2 center;
    public float radius;
    public Vector2 rectSize;
    public Rect[] bridges = new Rect[0];
}

public class AreaDef
{
    public string name;
    public string tagline;
    public AreaTheme theme;
    public Vector2 size = new Vector2(100f, 100f);
    public int seed;

    public string groundMaterial;
    public Color groundColor;
    public string wallMaterial;
    public Color wallColor;
    public string pathMaterial;
    public Color pathColor;
    public float wallHeight = 3f;

    public WallSide exitSide = WallSide.North;
    public float exitOffset;
    public WallSide entrySide = WallSide.South;
    public float entryOffset;
    public Vector2 startPosition;

    public Color skyColor = new Color(0.55f, 0.75f, 0.95f);
    public Color ambientColor = new Color(0.5f, 0.5f, 0.55f);
    public Color lightColor = new Color(1f, 0.96f, 0.84f);
    public float lightIntensity = 1f;
    public float fogDensity = 0f;

    public BuildingDef[] buildings = new BuildingDef[0];
    public NpcDef[] npcs = new NpcDef[0];
    // Told once, the first time a new game arrives here.
    public string[] introStory = new string[0];
    public PathDef[] paths = new PathDef[0];
    public HazardDef[] hazards = new HazardDef[0];

    public BuildingDef FindBuilding(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        foreach (BuildingDef building in buildings)
        {
            if (building.id == id)
            {
                return building;
            }
        }
        return null;
    }

    public int BattleCount
    {
        get
        {
            int count = 0;
            foreach (BuildingDef building in buildings)
            {
                if (building.type == BuildingType.Battle) count++;
            }
            return count;
        }
    }

    public int ClearedBattleCount(GameManager gm)
    {
        int count = 0;
        foreach (BuildingDef building in buildings)
        {
            if (building.type == BuildingType.Battle && gm != null && gm.IsBattleCleared(building.id)) count++;
        }
        return count;
    }

    // Point on the inside face of a wall, `offset` along it.
    public Vector3 WallPoint(WallSide side, float offset)
    {
        float hx = size.x * 0.5f;
        float hz = size.y * 0.5f;
        switch (side)
        {
            case WallSide.North: return new Vector3(offset, 0f, hz);
            case WallSide.South: return new Vector3(offset, 0f, -hz);
            case WallSide.East: return new Vector3(hx, 0f, offset);
            default: return new Vector3(-hx, 0f, offset);
        }
    }

    // Yaw that makes an object's -Z (front) face into the area from that wall.
    public static float InwardYaw(WallSide side)
    {
        switch (side)
        {
            case WallSide.North: return 0f;
            case WallSide.South: return 180f;
            case WallSide.East: return 90f;
            default: return -90f;
        }
    }
}

// All areas in travel order. The exit gate of the last area loops back to the first.
public static class AreaDatabase
{
    static readonly EnemyType S = EnemyType.Slime;
    static readonly EnemyType C = EnemyType.Charger;
    static readonly EnemyType P = EnemyType.Spitter;
    static readonly EnemyType B = EnemyType.Brute;
    static readonly EnemyType K = EnemyType.Boss;
    static readonly EnemyType T = EnemyType.Thief;
    static readonly EnemyType L = EnemyType.Slinger;
    static readonly EnemyType X = EnemyType.BanditChief;

    private static AreaDef[] areas;

    public static AreaDef[] Areas
    {
        get
        {
            if (areas == null)
            {
                areas = new[] { Willowbrook(), WhisperingGrove(), SunscorchDunes(), FrostpeakHollow(), MoltenCitadel() };
            }
            return areas;
        }
    }

    public static int Count
    {
        get { return Areas.Length; }
    }

    public static AreaDef Get(int index)
    {
        return Areas[Mathf.Clamp(index, 0, Areas.Length - 1)];
    }

    static EnemyType[] W(params EnemyType[] enemies)
    {
        return enemies;
    }

    // Level 1: the heroes' home village. Thieves have seized the tavern and demand food from everyone.
    static AreaDef Willowbrook()
    {
        const string tavern = "tavern";

        return new AreaDef
        {
            name = "Willowbrook",
            tagline = "A quaint village by a lazy brook... and home",
            theme = AreaTheme.Town,
            size = new Vector2(110f, 110f),
            seed = 11,
            groundMaterial = "T_YFGM_GrassLeafs02_s", groundColor = new Color(0.35f, 0.55f, 0.25f),
            wallMaterial = "M_YFGM_SandySoil", wallColor = new Color(0.75f, 0.62f, 0.45f),
            pathMaterial = "M_YFGM_SoilGravel01", pathColor = new Color(0.6f, 0.55f, 0.45f),
            exitSide = WallSide.North, exitOffset = 0f,
            startPosition = new Vector2(0f, -36f),
            skyColor = new Color(0.55f, 0.75f, 0.95f),
            ambientColor = new Color(0.55f, 0.55f, 0.6f),

            introStory = new[]
            {
                "Nestled between rolling green hills and a lazy, babbling brook lies Willowbrook: a quaint little village where the bread is always warm and everyone knows your name.",
                "In a cozy cottage on the south lane {lives a young dreamer named {heroes}, who longs for adventure and has|live {count} young friends: {heroes}. Each dreams of adventure, and each has} been quietly learning a little magic.",
                "But three nights ago, a band of thieves crept down from the hills. They seized the Hearth & Kettle, the village's beloved tavern, and made it their hideout.",
                "Now, every morning, the thieves pound on doors and demand food: bread, cheese, apples, stew. The frightened villagers hand it over, and the pantries are running bare.",
                "Talk to your neighbors and hear what they've been through. Then march into the Hearth & Kettle and drive the thieves out of Willowbrook!"
            },

            paths = new[]
            {
                new PathDef(0f, -55f, 0f, 55f, 8f),
                new PathDef(-17f, 18f, 0f, 18f, 4f),
                new PathDef(-17f, -18f, 0f, -18f, 4f),
                new PathDef(0f, 18f, 17f, 18f, 4f),
                new PathDef(0f, -18f, 17f, -18f, 4f),
                new PathDef(-17f, 38f, 0f, 38f, 4f),
                new PathDef(0f, 38f, 17f, 38f, 4f),
                new PathDef(-17f, -38f, 0f, -38f, 4f),
                new PathDef(0f, -38f, 17f, -38f, 4f)
            },

            buildings = new[]
            {
                new BuildingDef
                {
                    id = "general_store", name = "General Store", type = BuildingType.Shop, style = BuildingStyle.House,
                    position = new Vector2(-24f, 18f), size = new Vector2(12f, 10f), facing = -90f,
                    bodyColor = new Color(0.95f, 0.88f, 0.7f), roofColor = new Color(0.25f, 0.45f, 0.7f),
                    stock = new[] { "potion", "hp", "boots", "dmg" },
                    shopkeeperLines = new[]
                    {
                        "Welcome, dears. Take what you need; the thieves have taken everything else.",
                        "They cleaned out my cheese wheels last night. Every last one!",
                        "The north gate stays sealed until Willowbrook is safe again."
                    }
                },
                new BuildingDef
                {
                    id = "tinker_workshop", name = "Tinker's Workshop", type = BuildingType.Shop, style = BuildingStyle.Tower,
                    position = new Vector2(-24f, -18f), size = new Vector2(10f, 10f), facing = -90f,
                    bodyColor = new Color(0.62f, 0.6f, 0.58f), roofColor = new Color(0.8f, 0.55f, 0.15f),
                    stock = new[] { "twin", "repeater", "rate" },
                    shopkeeperLines = new[]
                    {
                        "Wands, staves, spellbooks! Mind the sparks.",
                        "Press Q or 1/2 to swap between spells you own.",
                        "Those thieves are no match for proper magic. Show them!"
                    },
                    interiorFloorColor = new Color(0.4f, 0.4f, 0.42f), interiorWallColor = new Color(0.6f, 0.55f, 0.5f)
                },
                new BuildingDef
                {
                    id = tavern, name = "The Hearth & Kettle", type = BuildingType.Battle, style = BuildingStyle.House,
                    position = new Vector2(25f, 18f), size = new Vector2(16f, 12f), facing = 90f,
                    bodyColor = new Color(0.93f, 0.8f, 0.6f), roofColor = new Color(0.55f, 0.22f, 0.16f), trimColor = new Color(0.32f, 0.2f, 0.11f),
                    battleTag = "TAKEN BY THIEVES",
                    interiorFloorMaterial = "M_YFGM_Dry01", interiorWallColor = new Color(0.62f, 0.42f, 0.26f),
                    battle = new BattleDef
                    {
                        waves = new[] { W(T, T, T), W(T, L, T, L), W(X, T, T) },
                        reward = 30, repeatReward = 8, arenaSize = new Vector2(32f, 26f),
                        victoryMessage = "The thieves flee into the hills! The Hearth & Kettle is free."
                    }
                },
                new BuildingDef
                {
                    id = "old_cellar", name = "Old Cellar", type = BuildingType.Battle, style = BuildingStyle.Hut,
                    position = new Vector2(24f, -18f), size = new Vector2(10f, 10f), facing = 90f,
                    bodyColor = new Color(0.55f, 0.5f, 0.45f), roofColor = new Color(0.4f, 0.28f, 0.18f),
                    interiorFloorMaterial = "M_YFGM_GroundStones01", interiorWallColor = new Color(0.4f, 0.37f, 0.35f),
                    battle = new BattleDef
                    {
                        waves = new[] { W(S, S, C), W(C, C, S, S), W(B) },
                        reward = 40, repeatReward = 10
                    }
                },
                new BuildingDef
                {
                    id = "heroes_cottage", name = "Your Cottage", type = BuildingType.Home, style = BuildingStyle.House,
                    position = new Vector2(-22f, -38f), size = new Vector2(10f, 9f), facing = -90f,
                    bodyColor = new Color(1f, 0.93f, 0.8f), roofColor = new Color(0.35f, 0.55f, 0.35f), trimColor = new Color(0.45f, 0.3f, 0.18f),
                    doorLines = new[]
                    {
                        "Home sweet home. {A cozy little bed|{Count} little beds}, a crackling hearth, and a shelf of half-read spellbooks.",
                        "No time to nap now. Willowbrook needs you!"
                    }
                },
                new BuildingDef
                {
                    id = "bakery", name = "Hilda's Bakery", type = BuildingType.Home, style = BuildingStyle.House,
                    position = new Vector2(-22f, 38f), size = new Vector2(10f, 9f), facing = -90f,
                    bodyColor = new Color(0.98f, 0.82f, 0.62f), roofColor = new Color(0.7f, 0.35f, 0.2f), trimColor = new Color(0.5f, 0.3f, 0.15f),
                    doorLines = new[] { "The ovens are cold. A note on the door reads: \"Out of flour. Thieves took it all. - Hilda\"" }
                },
                new BuildingDef
                {
                    id = "mill_house", name = "Mill House", type = BuildingType.Home, style = BuildingStyle.House,
                    position = new Vector2(22f, 38f), size = new Vector2(10f, 9f), facing = 90f,
                    bodyColor = new Color(0.82f, 0.74f, 0.6f), roofColor = new Color(0.4f, 0.3f, 0.25f), trimColor = new Color(0.35f, 0.25f, 0.15f),
                    doorLines = new[] { "Sacks of grain used to be stacked by this door. Now there's just a broken padlock." }
                },
                new BuildingDef
                {
                    id = "chapel", name = "Village Chapel", type = BuildingType.Home, style = BuildingStyle.Tower,
                    position = new Vector2(22f, -38f), size = new Vector2(9f, 9f), facing = 90f,
                    bodyColor = new Color(0.92f, 0.92f, 0.9f), roofColor = new Color(0.3f, 0.35f, 0.55f), trimColor = new Color(0.55f, 0.5f, 0.45f),
                    doorLines = new[] { "Candles flicker inside. Someone has left a small prayer for the thieves to go away... and one for them to find their own supper." }
                }
            },

            npcs = new[]
            {
                new NpcDef
                {
                    name = "Mayor Bramble", position = new Vector2(5f, -9f), facing = 180f,
                    clothes = new Color(0.45f, 0.2f, 0.45f), hair = new Color(0.85f, 0.85f, 0.85f), hat = new Color(0.15f, 0.12f, 0.12f),
                    lines = new[]
                    {
                        "Ah, my young {friend|friends}! Thank goodness you're here.",
                        "Three nights ago a gang of thieves stormed the Hearth & Kettle and threw poor Rosie out of her own tavern.",
                        "Every morning they bang on our doors demanding food. Bread, cheese, stew... whatever we have, they take.",
                        "If this goes on, Willowbrook will go hungry before the harvest. We're simple folk. We can't fight them.",
                        "But {you have|you {count} have} been practicing your magic, haven't you? Please... drive them out of the tavern!"
                    },
                    afterBattle = tavern,
                    afterLines = new[]
                    {
                        "You did it! The thieves are gone and the Hearth & Kettle is ours again!",
                        "Willowbrook owes you a great debt. Tonight, we feast, with food that's actually ours!"
                    }
                },
                new NpcDef
                {
                    name = "Rosie the Innkeeper", position = new Vector2(10f, 24f), facing = 180f,
                    clothes = new Color(0.75f, 0.3f, 0.3f), hair = new Color(0.7f, 0.3f, 0.12f), apron = true,
                    lines = new[]
                    {
                        "That's my tavern, the Hearth & Kettle. Thirty years my family's poured cider in there.",
                        "They kicked down the door, ate everything in the pantry, and now they sleep on my tables!",
                        "I can hear them in there, laughing and banging their mugs. It breaks my heart.",
                        "Their leader wears a big feathered hat and calls himself the Bandit Chief. Be careful in there."
                    },
                    afterBattle = tavern,
                    afterLines = new[]
                    {
                        "My tavern! You got it back! Oh, I could {hug you|hug all {count} of you}.",
                        "Hot cider's on the house for {you|you lot}. Forever."
                    }
                },
                new NpcDef
                {
                    name = "Hilda the Baker", position = new Vector2(-11f, 42f), facing = 180f,
                    clothes = new Color(0.95f, 0.95f, 0.92f), hair = new Color(0.85f, 0.7f, 0.4f), hat = new Color(1f, 1f, 1f), apron = true,
                    lines = new[]
                    {
                        "Every morning, before the rooster even crows, they come for my bread.",
                        "Twelve loaves, they want. Twelve! And if I'm short, they knock over my flour sacks.",
                        "I've been baking since I was your age, and I've never been so frightened to light my oven."
                    },
                    afterBattle = tavern,
                    afterLines = new[]
                    {
                        "I baked my first loaf for nobody but us this morning. It smelled like freedom!",
                        "Come by any time. There's always a warm roll for Willowbrook's heroes."
                    }
                },
                new NpcDef
                {
                    name = "Old Farmer Tobin", position = new Vector2(-9f, 6f), facing = 90f,
                    clothes = new Color(0.35f, 0.45f, 0.65f), hair = new Color(0.75f, 0.75f, 0.72f), hat = new Color(0.85f, 0.72f, 0.4f),
                    lines = new[]
                    {
                        "Hmph. Took my whole apple harvest, they did. Every basket.",
                        "Said if I hid any more, they'd take my goat too. My Clover! Can you imagine?",
                        "In my day we'd have chased 'em off with pitchforks. But my knees aren't what they were."
                    },
                    afterBattle = tavern,
                    afterLines = new[]
                    {
                        "Ha! Ran off like scalded cats, I hear. Good riddance.",
                        "Clover's safe, and there'll be apples again come autumn. Thank you, {young one|young ones}."
                    }
                },
                new NpcDef
                {
                    name = "Little Wren", position = new Vector2(-8f, -31f), facing = 180f, scale = 0.7f,
                    clothes = new Color(0.95f, 0.75f, 0.3f), hair = new Color(0.3f, 0.18f, 0.1f),
                    lines = new[]
                    {
                        "Are you going to fight the thieves? Are you? Are you?!",
                        "Mama says I can't play outside after dark anymore. The thieves are scary. One of them growled at me!",
                        "If you beat them, can you teach me a magic spell? Just a little one?"
                    },
                    afterBattle = tavern,
                    afterLines = new[]
                    {
                        "You WON! I saw the thieves running up the hill! Whoosh!",
                        "When I grow up I'm gonna be a hero just like you!"
                    }
                },
                new NpcDef
                {
                    name = "Granny Fern", position = new Vector2(-12f, -46f), facing = 0f,
                    clothes = new Color(0.45f, 0.6f, 0.45f), hair = new Color(0.92f, 0.92f, 0.95f),
                    lines = new[]
                    {
                        "Good morning, my dears. I've been your neighbor since you were all knee-high.",
                        "Those ruffians took my soup pot right off the stove. My grandmother's pot!",
                        "I'm too old to be frightened, but I worry for the little ones. You'll be careful, won't you?"
                    },
                    afterBattle = tavern,
                    afterLines = new[]
                    {
                        "Rosie found my soup pot behind the tavern bar. Not a scratch on it!",
                        "I always knew {you were|you {count} were} special. Now the whole village knows it too."
                    }
                },
                new NpcDef
                {
                    name = "Odo the Miller", position = new Vector2(11f, 44f), facing = 180f,
                    clothes = new Color(0.6f, 0.5f, 0.35f), hair = new Color(0.25f, 0.2f, 0.15f), hat = new Color(0.45f, 0.35f, 0.25f),
                    lines = new[]
                    {
                        "They broke the lock on my grain store and hauled off every sack.",
                        "No grain, no flour. No flour, no bread. No bread... well, Hilda's beside herself.",
                        "I'd stand up to them, honest I would. But there are so many of them, and they carry knives."
                    },
                    afterBattle = tavern,
                    afterLines = new[]
                    {
                        "Found half my grain stacked in the tavern cellar! The mill's turning again.",
                        "Hilda will have flour by tomorrow. You've saved more than you know."
                    }
                },
                new NpcDef
                {
                    name = "Sister Maple", position = new Vector2(10f, -44f), facing = 180f,
                    clothes = new Color(0.3f, 0.35f, 0.55f), hair = new Color(0.55f, 0.35f, 0.2f), hat = new Color(0.95f, 0.95f, 0.95f),
                    lines = new[]
                    {
                        "Peace be with you, {child|children}. These are troubled days for Willowbrook.",
                        "Folk come to the chapel to pray, but mostly they come because they're afraid to be home alone.",
                        "The thieves even took the bread we set aside for the poor. Have they no shame?"
                    },
                    afterBattle = tavern,
                    afterLines = new[]
                    {
                        "The chapel bell rang all on its own when the thieves fled. I'm choosing to call it a blessing.",
                        "Go well, {brave one|brave ones}. Willowbrook will be here whenever you need to come home."
                    }
                },
                new NpcDef
                {
                    name = "Guard Captain Holt", position = new Vector2(7f, 46f), facing = 180f,
                    clothes = new Color(0.4f, 0.42f, 0.48f), hair = new Color(0.2f, 0.15f, 0.1f), hat = new Color(0.55f, 0.57f, 0.62f),
                    lines = new[]
                    {
                        "Halt! ...Oh, it's {you|you lot}. Sorry. Jumpy these days.",
                        "I'm the only guard Willowbrook's got, and there are far too many thieves for one old sword.",
                        "I've sealed the north gate so no more of their friends can wander in.",
                        "Clear out the Hearth & Kettle, and whatever's lurking in that Old Cellar, and I'll open it for you."
                    },
                    afterBattle = tavern,
                    afterLines = new[]
                    {
                        "Well I'll be. {One kid with a wand|{Count} kids with wands} did what I couldn't. My hat's off to you.",
                        "Once the Old Cellar's cleared too, the north gate is yours. The Whispering Grove lies beyond."
                    }
                }
            }
        };
    }

    static AreaDef WhisperingGrove()
    {
        return new AreaDef
        {
            name = "Whispering Grove",
            tagline = "Fireflies drift between ancient trees",
            theme = AreaTheme.Forest,
            size = new Vector2(130f, 90f),
            seed = 23,
            groundMaterial = "M_YFGM_Grass03", groundColor = new Color(0.25f, 0.5f, 0.2f),
            wallMaterial = "M_YFGM_MossStones", wallColor = new Color(0.35f, 0.45f, 0.3f),
            pathMaterial = "M_YFGM_Ground01", pathColor = new Color(0.45f, 0.35f, 0.25f),
            entrySide = WallSide.South, entryOffset = 0f,
            exitSide = WallSide.East, exitOffset = 15f,
            startPosition = new Vector2(0f, -38f),
            skyColor = new Color(0.4f, 0.6f, 0.55f),
            ambientColor = new Color(0.4f, 0.5f, 0.42f),
            lightColor = new Color(0.95f, 1f, 0.85f), lightIntensity = 0.9f,
            fogDensity = 0.008f,
            paths = new[]
            {
                new PathDef(0f, -45f, 0f, 15f),
                new PathDef(-30f, 15f, 65f, 15f),
                new PathDef(25f, 15f, 25f, 25f, 4f),
                new PathDef(0f, -18f, 34f, -18f, 4f),
                new PathDef(-13f, -25f, 0f, -25f, 4f)
            },
            buildings = new[]
            {
                new BuildingDef
                {
                    id = "herbalist_hut", name = "Herbalist's Hut", type = BuildingType.Shop, style = BuildingStyle.Mushroom,
                    position = new Vector2(-30f, 22f), size = new Vector2(10f, 10f), facing = 0f,
                    bodyColor = new Color(0.95f, 0.9f, 0.78f), roofColor = new Color(0.85f, 0.15f, 0.12f),
                    stock = new[] { "potion", "hp", "boots" },
                    shopkeeperLines = new[] { "Herbs for what ails you, friend.", "The Beetle Den beetles charge in straight lines. Sidestep!" },
                    interiorFloorMaterial = "M_YFGM_SoilMoss", interiorWallColor = new Color(0.8f, 0.72f, 0.55f)
                },
                new BuildingDef
                {
                    id = "ranger_outpost", name = "Ranger Outpost", type = BuildingType.Shop, style = BuildingStyle.Tower,
                    position = new Vector2(-18f, -25f), size = new Vector2(9f, 9f), facing = -90f,
                    bodyColor = new Color(0.5f, 0.38f, 0.25f), roofColor = new Color(0.2f, 0.4f, 0.2f),
                    stock = new[] { "twin", "repeater", "scatter", "dmg" },
                    shopkeeperLines = new[] { "A ranger travels light but casts heavy.", "Spitters keep their distance. Close in fast." },
                    interiorFloorColor = new Color(0.45f, 0.32f, 0.2f), interiorWallColor = new Color(0.5f, 0.4f, 0.28f)
                },
                new BuildingDef
                {
                    id = "hollow_stump", name = "Hollow Stump", type = BuildingType.Battle, style = BuildingStyle.Stump,
                    position = new Vector2(25f, 32f), size = new Vector2(14f, 14f), facing = 0f,
                    bodyColor = new Color(0.45f, 0.3f, 0.18f), roofColor = new Color(0.75f, 0.6f, 0.4f),
                    interiorFloorMaterial = "M_YFGM_SoilMoss", interiorWallColor = new Color(0.4f, 0.28f, 0.16f),
                    battle = new BattleDef
                    {
                        waves = new[] { W(S, S, P), W(C, C, P, S), W(P, P, S, S, C) },
                        reward = 55, repeatReward = 15, coverPillars = 6
                    }
                },
                new BuildingDef
                {
                    id = "beetle_den", name = "Beetle Den", type = BuildingType.Battle, style = BuildingStyle.Dome,
                    position = new Vector2(40f, -18f), size = new Vector2(12f, 12f), facing = 90f,
                    bodyColor = new Color(0.3f, 0.45f, 0.22f), roofColor = new Color(0.2f, 0.3f, 0.15f),
                    interiorFloorMaterial = "M_YFGM_Ground01", interiorWallColor = new Color(0.25f, 0.35f, 0.2f),
                    battle = new BattleDef
                    {
                        waves = new[] { W(C, C, C), W(C, C, C, C), W(B, C, C) },
                        reward = 60, repeatReward = 15, arenaSize = new Vector2(40f, 30f)
                    }
                }
            }
        };
    }

    static AreaDef SunscorchDunes()
    {
        return new AreaDef
        {
            name = "Sunscorch Dunes",
            tagline = "Endless sand under a blazing sky",
            theme = AreaTheme.Desert,
            size = new Vector2(90f, 140f),
            seed = 37,
            groundMaterial = "M_YFGM_SandySoil", groundColor = new Color(0.85f, 0.72f, 0.45f),
            wallMaterial = "M_YFGM_Clay", wallColor = new Color(0.7f, 0.45f, 0.3f),
            pathMaterial = "M_YFGM_Dry02", pathColor = new Color(0.7f, 0.6f, 0.45f),
            entrySide = WallSide.West, entryOffset = -40f,
            exitSide = WallSide.North, exitOffset = 15f,
            startPosition = new Vector2(-38f, -40f),
            skyColor = new Color(0.95f, 0.8f, 0.55f),
            ambientColor = new Color(0.65f, 0.55f, 0.45f),
            lightColor = new Color(1f, 0.9f, 0.7f), lightIntensity = 1.25f,
            paths = new[]
            {
                new PathDef(-45f, -40f, 0f, -40f),
                new PathDef(0f, -40f, 0f, 40f),
                new PathDef(0f, 40f, 15f, 40f),
                new PathDef(15f, 40f, 15f, 70f),
                new PathDef(-17f, 15f, 0f, 15f, 4f),
                new PathDef(-17f, -15f, 0f, -15f, 4f),
                new PathDef(0f, -10f, 16f, -10f, 4f),
                new PathDef(-11f, 52f, 15f, 52f, 4f)
            },
            buildings = new[]
            {
                new BuildingDef
                {
                    id = "sunset_bazaar", name = "Sunset Bazaar", type = BuildingType.Shop, style = BuildingStyle.Tent,
                    position = new Vector2(-22f, 15f), size = new Vector2(14f, 10f), facing = -90f,
                    bodyColor = new Color(0.9f, 0.3f, 0.25f), roofColor = new Color(0.95f, 0.85f, 0.4f),
                    stock = new[] { "scatter", "repeater", "rate", "dmg" },
                    shopkeeperLines = new[] { "Finest wares this side of the dunes!", "The Colosseum crowd loves a good Scatter Cannon." },
                    interiorFloorColor = new Color(0.75f, 0.35f, 0.25f), interiorWallColor = new Color(0.95f, 0.8f, 0.45f)
                },
                new BuildingDef
                {
                    id = "oasis_apothecary", name = "Oasis Apothecary", type = BuildingType.Shop, style = BuildingStyle.Dome,
                    position = new Vector2(-22f, -15f), size = new Vector2(10f, 10f), facing = -90f,
                    bodyColor = new Color(0.92f, 0.85f, 0.7f), roofColor = new Color(0.3f, 0.6f, 0.75f),
                    stock = new[] { "potion", "hp", "boots" },
                    shopkeeperLines = new[] { "Water and remedies. Both priceless out here.", "Stay hydrated, and stay out of the Scorpion Pit unless you mean it." },
                    interiorFloorColor = new Color(0.8f, 0.72f, 0.55f), interiorWallColor = new Color(0.9f, 0.88f, 0.8f)
                },
                new BuildingDef
                {
                    id = "scorpion_pit", name = "Scorpion Pit", type = BuildingType.Battle, style = BuildingStyle.Arena,
                    position = new Vector2(24f, -10f), size = new Vector2(16f, 16f), facing = 90f,
                    bodyColor = new Color(0.8f, 0.65f, 0.42f), roofColor = new Color(0.6f, 0.2f, 0.15f),
                    interiorFloorMaterial = "M_YFGM_Dry03", interiorWallColor = new Color(0.75f, 0.55f, 0.35f),
                    battle = new BattleDef
                    {
                        waves = new[] { W(C, C, P, P), W(B, S, S, S, S), W(C, C, C, P, P) },
                        reward = 80, repeatReward = 20
                    }
                },
                new BuildingDef
                {
                    id = "sun_colosseum", name = "Sun Colosseum", type = BuildingType.Battle, style = BuildingStyle.Arena,
                    position = new Vector2(-20f, 52f), size = new Vector2(18f, 18f), facing = -90f,
                    bodyColor = new Color(0.9f, 0.82f, 0.62f), roofColor = new Color(0.85f, 0.65f, 0.15f),
                    interiorFloorMaterial = "M_YFGM_SandySoil", interiorWallColor = new Color(0.88f, 0.78f, 0.58f),
                    battle = new BattleDef
                    {
                        waves = new[] { W(P, P, P), W(B, B), W(S, S, S, S, S, S), W(B, C, C, P, P) },
                        reward = 100, repeatReward = 25, arenaSize = new Vector2(42f, 34f), coverPillars = 6
                    }
                }
            }
        };
    }

    static AreaDef FrostpeakHollow()
    {
        return new AreaDef
        {
            name = "Frostpeak Hollow",
            tagline = "Snow falls forever in this frozen valley",
            theme = AreaTheme.Snow,
            size = new Vector2(110f, 110f),
            seed = 41,
            groundMaterial = "M_YFGM_Snow", groundColor = new Color(0.92f, 0.95f, 1f),
            wallMaterial = "M_YFGM_Salt", wallColor = new Color(0.8f, 0.85f, 0.9f),
            pathMaterial = "M_YFGM_FrozenGrass", pathColor = new Color(0.65f, 0.7f, 0.75f),
            entrySide = WallSide.South, entryOffset = 15f,
            exitSide = WallSide.West, exitOffset = 20f,
            startPosition = new Vector2(15f, -48f),
            skyColor = new Color(0.75f, 0.82f, 0.92f),
            ambientColor = new Color(0.6f, 0.65f, 0.75f),
            lightColor = new Color(0.85f, 0.9f, 1f), lightIntensity = 0.95f,
            fogDensity = 0.012f,
            paths = new[]
            {
                new PathDef(15f, -55f, 15f, 20f),
                new PathDef(35f, 20f, -55f, 20f),
                new PathDef(15f, -20f, 29f, -20f, 4f),
                new PathDef(-10f, -20f, 15f, -20f, 4f),
                new PathDef(-20f, 20f, -20f, 34f, 4f),
                new PathDef(35f, 20f, 35f, 30f, 4f)
            },
            buildings = new[]
            {
                new BuildingDef
                {
                    id = "igloo_armory", name = "Igloo Armory", type = BuildingType.Shop, style = BuildingStyle.Dome,
                    position = new Vector2(35f, -20f), size = new Vector2(12f, 12f), facing = 90f,
                    bodyColor = new Color(0.95f, 0.97f, 1f), roofColor = new Color(0.6f, 0.8f, 0.95f),
                    stock = new[] { "frost", "scatter", "rate", "dmg" },
                    shopkeeperLines = new[] { "Brr! The Frost Lance pierces right through a line of foes.", "Yetis hit hard. Keep moving." },
                    interiorFloorMaterial = "M_YFGM_FrozenGrass", interiorWallColor = new Color(0.85f, 0.92f, 1f)
                },
                new BuildingDef
                {
                    id = "cocoa_cabin", name = "Cocoa Cabin", type = BuildingType.Shop, style = BuildingStyle.House,
                    position = new Vector2(-15f, -20f), size = new Vector2(12f, 10f), facing = -90f,
                    bodyColor = new Color(0.45f, 0.3f, 0.2f), roofColor = new Color(0.95f, 0.97f, 1f), trimColor = new Color(0.9f, 0.2f, 0.2f),
                    stock = new[] { "potion", "hp", "boots" },
                    shopkeeperLines = new[] { "Warm up by the fire. Cocoa's on the house, tonics aren't.", "The west gate leads somewhere much, much hotter." },
                    interiorFloorColor = new Color(0.45f, 0.3f, 0.2f), interiorWallColor = new Color(0.6f, 0.42f, 0.28f)
                },
                new BuildingDef
                {
                    id = "yeti_lodge", name = "Yeti Lodge", type = BuildingType.Battle, style = BuildingStyle.House,
                    position = new Vector2(-20f, 40f), size = new Vector2(16f, 12f), facing = 0f,
                    bodyColor = new Color(0.4f, 0.28f, 0.2f), roofColor = new Color(0.95f, 0.97f, 1f), trimColor = new Color(0.3f, 0.5f, 0.7f),
                    interiorFloorMaterial = "M_YFGM_Snow", interiorWallColor = new Color(0.45f, 0.32f, 0.22f),
                    battle = new BattleDef
                    {
                        waves = new[] { W(B, S, S), W(B, B, P), W(B, B, C, C) },
                        reward = 120, repeatReward = 30
                    }
                },
                new BuildingDef
                {
                    id = "ice_cavern", name = "Ice Cavern", type = BuildingType.Battle, style = BuildingStyle.Dome,
                    position = new Vector2(35f, 38f), size = new Vector2(16f, 16f), facing = 0f,
                    bodyColor = new Color(0.6f, 0.8f, 0.95f), roofColor = new Color(0.4f, 0.6f, 0.85f),
                    interiorFloorMaterial = "M_YFGM_FrozenGrass", interiorWallColor = new Color(0.55f, 0.75f, 0.9f),
                    battle = new BattleDef
                    {
                        waves = new[] { W(P, P, P, P), W(C, C, C, C, C), W(P, P, B, B, C) },
                        reward = 130, repeatReward = 30, arenaSize = new Vector2(40f, 32f), coverPillars = 6
                    }
                }
            }
        };
    }

    static AreaDef MoltenCitadel()
    {
        return new AreaDef
        {
            name = "Molten Citadel",
            tagline = "Rivers of lava guard the final throne",
            theme = AreaTheme.Volcano,
            size = new Vector2(120f, 120f),
            seed = 53,
            groundMaterial = "M_YFGM_Burnt", groundColor = new Color(0.25f, 0.2f, 0.18f),
            wallMaterial = "M_YFGM_Mars", wallColor = new Color(0.45f, 0.2f, 0.12f),
            pathMaterial = "M_YFGM_GroundStones01", pathColor = new Color(0.35f, 0.32f, 0.3f),
            entrySide = WallSide.East, entryOffset = -30f,
            exitSide = WallSide.North, exitOffset = 0f,
            startPosition = new Vector2(52f, -30f),
            skyColor = new Color(0.3f, 0.12f, 0.1f),
            ambientColor = new Color(0.45f, 0.28f, 0.22f),
            lightColor = new Color(1f, 0.6f, 0.4f), lightIntensity = 0.8f,
            fogDensity = 0.015f,
            paths = new[]
            {
                new PathDef(60f, -30f, 0f, -30f),
                new PathDef(0f, -30f, 0f, 60f),
                new PathDef(-23f, -5f, 22f, -5f, 4f),
                new PathDef(-17f, 38f, 23f, 38f, 4f)
            },
            hazards = new[]
            {
                new HazardDef
                {
                    center = new Vector2(0f, 18f), rectSize = new Vector2(120f, 5f),
                    bridges = new[] { new Rect(-4f, 15f, 8f, 6f) }
                },
                new HazardDef { center = new Vector2(-40f, -40f), radius = 7f },
                new HazardDef { center = new Vector2(38f, -48f), radius = 6f },
                new HazardDef { center = new Vector2(45f, 48f), radius = 6f }
            },
            buildings = new[]
            {
                new BuildingDef
                {
                    id = "ember_forge", name = "Forge of Embers", type = BuildingType.Shop, style = BuildingStyle.Tower,
                    position = new Vector2(-28f, -5f), size = new Vector2(10f, 10f), facing = -90f,
                    bodyColor = new Color(0.2f, 0.18f, 0.18f), roofColor = new Color(1f, 0.45f, 0.1f),
                    stock = new[] { "ember", "frost", "dmg", "rate" },
                    shopkeeperLines = new[] { "Forged in the heart of the volcano. Handle with care.", "The Magma King summons slimes when wounded." },
                    interiorFloorMaterial = "M_YFGM_Burnt", interiorWallColor = new Color(0.3f, 0.22f, 0.2f)
                },
                new BuildingDef
                {
                    id = "ash_altar", name = "Ash Altar", type = BuildingType.Shop, style = BuildingStyle.Hut,
                    position = new Vector2(28f, 38f), size = new Vector2(10f, 10f), facing = 90f,
                    bodyColor = new Color(0.35f, 0.33f, 0.33f), roofColor = new Color(0.6f, 0.15f, 0.12f),
                    stock = new[] { "potion", "hp" },
                    shopkeeperLines = new[] { "Rest a moment. The throne room waits for no one... but it can wait for you.", "Beyond the north gate lies the road home." },
                    interiorFloorMaterial = "M_YFGM_Mars", interiorWallColor = new Color(0.3f, 0.25f, 0.25f)
                },
                new BuildingDef
                {
                    id = "magma_gauntlet", name = "Magma Gauntlet", type = BuildingType.Battle, style = BuildingStyle.Arena,
                    position = new Vector2(30f, -5f), size = new Vector2(16f, 16f), facing = 90f,
                    bodyColor = new Color(0.25f, 0.22f, 0.22f), roofColor = new Color(1f, 0.4f, 0.1f),
                    interiorFloorMaterial = "M_YFGM_Mars", interiorWallColor = new Color(0.3f, 0.2f, 0.18f),
                    battle = new BattleDef
                    {
                        waves = new[] { W(S, S, S, S, S, S, C, C), W(P, P, P, B, B), W(C, C, C, C, B, P, P) },
                        reward = 160, repeatReward = 40, arenaSize = new Vector2(40f, 32f)
                    }
                },
                new BuildingDef
                {
                    id = "citadel_throne", name = "Citadel Throne", type = BuildingType.Battle, style = BuildingStyle.Tower,
                    position = new Vector2(-25f, 38f), size = new Vector2(16f, 16f), facing = -90f,
                    bodyColor = new Color(0.15f, 0.12f, 0.14f), roofColor = new Color(0.85f, 0.15f, 0.1f),
                    interiorFloorMaterial = "M_YFGM_Burnt", interiorWallColor = new Color(0.2f, 0.14f, 0.14f),
                    battle = new BattleDef
                    {
                        waves = new[] { W(B, B, P, P), W(K) },
                        reward = 300, repeatReward = 60, arenaSize = new Vector2(44f, 36f), coverPillars = 4
                    }
                }
            }
        };
    }
}
