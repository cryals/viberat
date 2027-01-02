using Robust.Shared.Serialization;

namespace Content.Shared._Rat.Factions;

/// <summary>
/// Tier classification for playable character factions.
/// </summary>
[Serializable, NetSerializable]
public enum CharacterFactionType : byte
{
    Major,
    Minor,
}
