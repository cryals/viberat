using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Rat.Factions;

/// <summary>
/// Stores the faction prototype ID assigned to a spawned player entity for downstream mechanics.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CharacterFactionComponent : Component
{
    /// <summary>
    /// Prototype ID of the character's faction.
    /// </summary>
    [DataField(required: true), AutoNetworkedField]
    public ProtoId<CharacterFactionPrototype> Faction;
}
