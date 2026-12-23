using System.Drawing;
using PwWorldGen.App.Services;

namespace PwWorldGen.App.CaveGame;

/// <summary>
/// A themed set of changes to the <see cref="WorldGeneratorOptions"/> of a round.
/// </summary>
/// <param name="Name">Shown to the players when the preset is picked, emoji included.</param>
/// <param name="Description">One line that tells the players what is different this round.</param>
/// <param name="Apply">
/// Changes the round's options, given the size of the world in blocks. Only touches what makes the preset different.
/// </param>
public record WorldPreset(string Name, string Description, Action<WorldGeneratorOptions, Size> Apply)
{
    /// <summary>A preset that does not depend on the size of the world.</summary>
    public WorldPreset(string name, string description, Action<WorldGeneratorOptions> apply)
        : this(name, description, (options, _) => apply(options))
    {
    }
}

/// <summary>
/// The presets a round can be played with. Most rounds use <see cref="Default"/>;
/// the others each replace it with a chance of <see cref="SpecialChance"/>.
/// </summary>
public static class WorldPresets
{
    /// <summary>The chance that a round uses one of the <see cref="Special"/> presets instead of the default.</summary>
    public const double SpecialChance = 0.4;

    public static readonly WorldPreset Default = new("Normal", "A regular cave world.", _ => { });

    public static readonly IReadOnlyList<WorldPreset> Special = new[]
    {
        new WorldPreset("🌊 Flooded Caves", "The caves are full of water.", o =>
        {
            o.WaterBodyAmountModifier = 2.0;
            o.LiquidPoolCountModifier = 2.5;
            o.LavaPools = false;
            o.ToxicPools = false;
            o.LavaLayerHeight = 10;
        }),
        new WorldPreset("🌋 Molten Depths", "Lava rises high from the depths.", o =>
        {
            o.LavaLayerHeight = 70;
            o.LiquidPoolCountModifier = 1.5;
            o.WaterPools = false;
            o.ToxicPools = false;
            o.WaterBodyAmountModifier = 0.3;
        }),
        new WorldPreset("☣️ Toxic Wasteland", "Toxic waste pools everywhere.", o =>
        {
            o.LiquidPoolCountModifier = 2.5;
            o.LavaPools = false;
            o.WaterPools = false;
        }),
        new WorldPreset("🕯️ Pitch Black", "You can barely see a thing.", o =>
        {
            o.LightMinBrightness = 0;
            o.LightMaxBrightness = 10;
        }),
        new WorldPreset("🧀 Swiss Cheese", "Tunnels and holes all over the place.", o =>
        {
            o.CaveAmountModifier = 1.6;
            o.CaveSizeModifier = 0.7;
        }),
        new WorldPreset("🪨 Solid Rock", "Hardly any caves: start digging.", o =>
        {
            o.CaveAmountModifier = 0.4;
            o.BigCavernMinCount = 0;
            o.BigCavernMaxCount = 0;
            o.StonePatchAmountModifier = 2.0;
            o.WaterBodyAmountModifier = 0.5;
        }),
        new WorldPreset("🏟️ Grand Caverns", "Huge glowing caverns underground.", o =>
        {
            o.BigCavernMinCount = 2;
            o.BigCavernMaxCount = 3;
            o.BigCavernSizeModifier = 1.3;
        }),
        new WorldPreset("💎 Rich Veins", "The rock is packed with ore.", o =>
        {
            o.OreVeinCountModifier = 5.0;
            o.OreVeinSizeModifier = 3.0;
        }),
        new WorldPreset("🌳 Overgrown", "Giant trees and thick plants on the surface.", o =>
        {
            o.HugeTreeSpawnModifier = 3.0;
            o.HugeTreeMinHeight = 60;
            o.FoliageAmountModifier = 1.5;
            o.SmallTreeAmountModifier = 2.0;
        }),
        new WorldPreset("🏛️ Ancient Ruins", "The dungeons stretch much further.", o =>
        {
            o.DungeonRoomsCountModifiers = 4.0;
        }),
        new WorldPreset("☁️ Sky Realm", "The ground lies far below a huge open sky.", (o, size) =>
        {
            o.GroundBaseY = (int)(size.Height * 0.8);
            o.CloudAmountModifier = 2.5;
            o.HugeTreeSpawnModifier = 3.0;
            o.HugeTreeMaxHeight = (int) (size.Height * 0.8);
        }),
        new WorldPreset("🔥 Magma Rising", "Lava fills the whole lower half of the world.", (o, size) =>
        {
            o.LavaLayerHeight = (int)(size.Height * 0.45);
            o.LavaPools = true;
            o.WaterPools = false;
            o.ToxicPools = false;
            o.WaterBodyAmountModifier = 0.5;
        }),
        new WorldPreset("❄️ Frozen Depths", "Large parts of the underground are frozen solid.", o =>
        {
            o.IceCaveMinCount = 3;
            o.IceCaveMaxCount = 5;
            o.IceCaveSizeModifier = 1.3;
            o.LavaPools = false;
            o.LavaLayerHeight = 10;
        }),
        new WorldPreset("⛰️ Mountains", "Steep hills and deep valleys.", o =>
        {
            o.GroundMaxVariationModifier = 3.0;
            o.GroundFreqModifier = 1.5;
        }),
    };

    /// <summary>The default preset followed by all special ones.</summary>
    public static IEnumerable<WorldPreset> All => Special.Prepend(Default);

    /// <summary>
    /// Finds a preset by (part of) its name, case ignored: "flooded" finds "🌊 Flooded Caves". Null if none matches.
    /// </summary>
    public static WorldPreset? Find(string name)
    {
        name = name.Trim();
        if (name.Length == 0) return null;

        return All.FirstOrDefault(p => p.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Picks the preset for a round: one of the <see cref="Special"/> presets with a chance of
    /// <see cref="SpecialChance"/>, otherwise <see cref="Default"/>.
    /// </summary>
    public static WorldPreset Pick(Random random)
    {
        if (Special.Count == 0 || random.NextDouble() >= SpecialChance)
        {
            return Default;
        }

        return Special[random.Next(Special.Count)];
    }
}
