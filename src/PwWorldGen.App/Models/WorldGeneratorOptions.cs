namespace PwWorldGen.App.Services;

/// <summary>
/// Tuning for <see cref="Generator.WorldGeneratorService"/>.
/// Every default matches the generator's original hardcoded behaviour, so a seed keeps producing the same world
/// unless an option is changed. "Modifier" options scale a feature: 1 = default, 0 = off (where noted), 2 = double.
/// </summary>
public class WorldGeneratorOptions
{
    // ---------------------------------------------------------------- Terrain

    /// <summary>The average height of the surface, in blocks from the top of the world.</summary>
    public required int GroundBaseY { get; set; }

    /// <summary>Scales how far the surface moves up and down around <see cref="GroundBaseY"/>.</summary>
    public double GroundMaxVariationModifier { get; set; } = 1.0;

    /// <summary>Scales how quickly the surface changes height: higher = bumpier hills, lower = wide rolling hills.</summary>
    public double GroundFreqModifier { get; set; } = 1.0;

    /// <summary>Scales how often stone patches (gray, blue, green) show up in the deep layers. 0 = none.</summary>
    public double StonePatchAmountModifier { get; set; } = 1.0;

    // ---------------------------------------------------------------- Ores

    /// <summary>Scales the number of ore clusters.</summary>
    public double OreVeinCountModifier { get; set; } = 1.0;

    /// <summary>Scales the number of blocks in each ore cluster.</summary>
    public double OreVeinSizeModifier { get; set; } = 1.0;

    // ---------------------------------------------------------------- Caves

    /// <summary>
    /// How much of the underground the caves hollow out. 0 = almost none, 1 = default, 2 = mostly hollow.
    /// </summary>
    public double CaveAmountModifier { get; set; } = 1.0;

    /// <summary>Scales the size of the caves: higher = wider caves and longer tunnels, lower = small pockets.</summary>
    public double CaveSizeModifier { get; set; } = 1.0;

    /// <summary>Caves in this many rows at the bottom of the world fill with lava. 0 = no lava layer.</summary>
    public int LavaLayerHeight { get; set; } = 30;

    /// <summary>
    /// Smallest number of big caverns per world. 0 with <see cref="BigCavernMaxCount"/> 0 turns them off.
    /// </summary>
    public int BigCavernMinCount { get; set; } = 1;

    /// <summary>Largest number of big caverns per world.</summary>
    public int BigCavernMaxCount { get; set; } = 2;

    /// <summary>Scales the size of the big caverns.</summary>
    public double BigCavernSizeModifier { get; set; } = 1.0;

    /// <summary>
    /// Smallest number of frozen areas per world. 0 with <see cref="IceCaveMaxCount"/> 0 turns them off.
    /// </summary>
    public int IceCaveMinCount { get; set; } = 0;

    /// <summary>Largest number of frozen areas per world.</summary>
    public int IceCaveMaxCount { get; set; } = 1;

    /// <summary>Scales the size of the frozen areas.</summary>
    public double IceCaveSizeModifier { get; set; } = 1.0;

    // ---------------------------------------------------------------- Liquids

    /// <summary>Scales how much of the caves fill up with underground lakes of water. 0 = none.</summary>
    public double WaterBodyAmountModifier { get; set; } = 1.0;

    /// <summary>Scales the number of liquid pools. 0 = none.</summary>
    public double LiquidPoolCountModifier { get; set; } = 1.0;

    /// <summary>Scales the width and height of liquid pools.</summary>
    public double LiquidPoolSizeModifier { get; set; } = 1.0;

    /// <summary>Whether liquid pools can contain lava.</summary>
    public bool LavaPools { get; set; } = true;

    /// <summary>Whether liquid pools can contain toxic waste.</summary>
    public bool ToxicPools { get; set; } = true;

    /// <summary>Whether liquid pools can contain water.</summary>
    public bool WaterPools { get; set; } = true;

    // ---------------------------------------------------------------- Surface

    /// <summary>Scales how many flowers, bushes and mushrooms grow on the surface. 0 = none.</summary>
    public double FoliageAmountModifier { get; set; } = 1.0;

    /// <summary>Scales how many small trees grow on the surface. 0 = none.</summary>
    public double SmallTreeAmountModifier { get; set; } = 1.0;

    /// <summary>Scales the most huge trees a world can get (4 at 1.0). 0 = none.</summary>
    public double HugeTreeSpawnModifier { get; set; } = 1.0;

    /// <summary>Smallest height of a huge tree, in blocks.</summary>
    public int HugeTreeMinHeight { get; set; } = 40;

    /// <summary>Largest height of a huge tree, in blocks.</summary>
    public int HugeTreeMaxHeight { get; set; } = 89;

    /// <summary>Scales how many clouds float in the sky. 0 = none.</summary>
    public double CloudAmountModifier { get; set; } = 1.0;

    // ---------------------------------------------------------------- Dungeons

    /// <summary>Whether the jungle temple is generated near the bottom of the world.</summary>
    public bool JungleTemple { get; set; } = true;

    /// <summary>Whether the vines dungeon is generated just below the surface.</summary>
    public bool VinesDungeon { get; set; } = true;

    /// <summary>Scales the number of rooms in every dungeon.</summary>
    public double DungeonRoomsCountModifiers { get; set; } = 1.0;

    // ---------------------------------------------------------------- Structures

    /// <summary>The number of treasure chests hidden in the world.</summary>
    public required int TreasureAmount { get; set; }

    /// <summary>
    /// The highest a treasure can be placed, as a y coordinate (smaller = higher up).
    /// Raise it to keep treasures out of the sky in worlds with low ground.
    /// </summary>
    public int TreasureMinY { get; set; } = 25;

    // ---------------------------------------------------------------- Lighting

    /// <summary>
    /// Minimum underground light brightness (0-100). The light color is an overlay:
    /// 100 = white (no darkness), 0 = black (fully dark).
    /// </summary>
    public int LightMinBrightness { get; set; } = 60;

    /// <summary>
    /// Maximum underground light brightness (0-100). A random value between min and max is picked per world.
    /// </summary>
    public int LightMaxBrightness { get; set; } = 85;
}
