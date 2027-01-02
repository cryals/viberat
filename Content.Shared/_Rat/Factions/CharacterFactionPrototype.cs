using Robust.Shared.Maths;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Rat.Factions;

/// <summary>
/// Defines a playable character faction selectable during character creation.
/// </summary>
[Prototype]
public sealed partial class CharacterFactionPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = string.Empty;

    /// <summary>
    /// Localized display name of the faction.
    /// </summary>
    [DataField(required: true)]
    public LocId Name = string.Empty;

    /// <summary>
    /// Short localized summary displayed on the faction card.
    /// </summary>
    [DataField(required: true)]
    public LocId Summary = string.Empty;

    /// <summary>
    /// Detailed localized description displayed in the faction description window.
    /// </summary>
    [DataField(required: true)]
    public LocId Description = string.Empty;

    /// <summary>
    /// Classification separating major superpowers from minor factions.
    /// </summary>
    [DataField(required: true)]
    public CharacterFactionType FactionType = CharacterFactionType.Minor;

    /// <summary>
    /// Illustration texture path shown on the faction card and description window.
    /// </summary>
    [DataField(required: true)]
    public ResPath Illustration;

    /// <summary>
    /// Accent color used on the faction card and status badges when enabled.
    /// </summary>
    [DataField]
    public Color Color = Color.FromHex("#7A8499");

    /// <summary>
    /// Controls whether players can join this faction.
    /// Disabled factions appear desaturated and cannot be joined.
    /// </summary>
    [DataField]
    public bool Enabled = true;

    /// <summary>
    /// Sort weight within the faction's tier (higher values appear first).
    /// </summary>
    [DataField]
    public int Weight;
}
