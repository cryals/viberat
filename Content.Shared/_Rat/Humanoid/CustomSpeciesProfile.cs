using System.Linq;
using Content.Shared.Body;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared.Humanoid;

/// <summary>
/// Optional cosmetic overrides. Species remains the sole source of physiology and job restrictions.
/// </summary>
[DataDefinition, Serializable, NetSerializable]
public sealed partial class CustomSpeciesProfile
{
    public const int NameLimit = 32;
    public const int MinSize = 80;
    public const int MaxSize = 120;

    /// <summary>
    /// Horizontal sprite scale in percent. Old profiles retain the base proportions.
    /// </summary>
    [DataField]
    public int Width = 100;

    /// <summary>
    /// Vertical sprite scale in percent, independent of collision geometry.
    /// </summary>
    [DataField]
    public int Height = 100;

    /// <summary>
    /// Display name after validation. Empty names use the localized base species.
    /// </summary>
    [DataField]
    public string Name = string.Empty;

    /// <summary>
    /// External organ categories mapped to playable donor species. Missing slots use the original body.
    /// </summary>
    [DataField]
    public Dictionary<ProtoId<OrganCategoryPrototype>, ProtoId<SpeciesPrototype>> Parts = new();

    public CustomSpeciesProfile Clone() => new() { Name = Name, Parts = new(Parts), Width = Width, Height = Height };

    public bool Matches(CustomSpeciesProfile? other) =>
        other != null && Width == other.Width && Height == other.Height && Name == other.Name && Parts.Count == other.Parts.Count &&
        Parts.All(p => other.Parts.TryGetValue(p.Key, out var value) && value == p.Value);

    public static string NormalizeName(string? input)
    {
        if (string.IsNullOrWhiteSpace(input) || input.Length > 128)
            return string.Empty;

        var name = string.Join(" ", input.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (name.Length > NameLimit || !name.Any(char.IsLetter))
            return string.Empty;

        foreach (var c in name)
        {
            if (c is not (>= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= 'А' and <= 'я'
                or 'ё' or 'Ё' or ' ' or '-' or '\''))
                return string.Empty;
        }

        return name;
    }

    public static bool IsExternal(string slot) => slot is "Head" or "Torso" or "Eyes" or
        "ArmLeft" or "ArmRight" or "HandLeft" or "HandRight" or
        "LegLeft" or "LegRight" or "FootLeft" or "FootRight";

    public void Validate(ProtoId<SpeciesPrototype> species, IPrototypeManager prototypes, MarkingManager markings)
    {
        Width = Math.Clamp(Width, MinSize, MaxSize);
        Height = Math.Clamp(Height, MinSize, MaxSize);
        Name = NormalizeName(Name);
        var organs = markings.GetOrgans(species);
        foreach (var (slot, donor) in Parts.ToArray())
        {
            if (!IsExternal(slot.Id) || !organs.ContainsKey(slot) || donor == species ||
                !prototypes.TryIndex(donor, out var source) || !source.RoundStart ||
                !markings.GetOrgans(donor).ContainsKey(slot))
                Parts.Remove(slot);
        }
    }
}
