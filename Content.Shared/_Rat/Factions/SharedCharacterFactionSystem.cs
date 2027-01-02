using System.Diagnostics.CodeAnalysis;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Rat.Factions;

/// <summary>
/// Shared helper API for character faction lookup, validation, and role access checks.
/// </summary>
public abstract partial class SharedCharacterFactionSystem : EntitySystem
{
    /// <summary>
    /// Tries to read the faction ID from an entity's <see cref="CharacterFactionComponent"/>.
    /// </summary>
    public bool TryGetFaction(
        Entity<CharacterFactionComponent?> ent,
        out ProtoId<CharacterFactionPrototype> faction)
    {
        if (!Resolve(ent, ref ent.Comp, false) || string.IsNullOrEmpty(ent.Comp.Faction.Id))
        {
            faction = default;
            return false;
        }

        faction = ent.Comp.Faction;
        return true;
    }

    /// <summary>
    /// Returns true if the entity belongs to the specified faction.
    /// </summary>
    public bool HasFaction(
        Entity<CharacterFactionComponent?> ent,
        ProtoId<CharacterFactionPrototype> faction)
    {
        return TryGetFaction(ent, out var current) && current == faction;
    }

    /// <summary>
    /// Assigns a faction ID to an entity, ensuring <see cref="CharacterFactionComponent"/> exists and is dirtied.
    /// </summary>
    public void SetFaction(EntityUid uid, ProtoId<CharacterFactionPrototype> faction)
    {
        var comp = EnsureComp<CharacterFactionComponent>(uid);
        if (comp.Faction == faction)
            return;

        comp.Faction = faction;
        Dirty(uid, comp);
    }

    /// <summary>
    /// Returns true if the faction prototype exists and is currently enabled for joining.
    /// </summary>
    public bool IsFactionJoinable(ProtoId<CharacterFactionPrototype> factionId)
    {
        return ProtoMan.TryIndex(factionId, out var faction) && faction.Enabled;
    }

    /// <summary>
    /// Checks whether a job is accessible for the given character profile's faction.
    /// </summary>
    public bool IsJobAllowed(
        JobPrototype job,
        HumanoidCharacterProfile? profile,
        [NotNullWhen(false)] out FormattedMessage? reason)
    {
        return IsJobAllowed(job, profile?.Faction, out reason);
    }

    /// <summary>
    /// Checks whether a job prototype ID is accessible for the given character profile's faction.
    /// </summary>
    public bool IsJobAllowed(
        ProtoId<JobPrototype> jobId,
        HumanoidCharacterProfile? profile,
        [NotNullWhen(false)] out FormattedMessage? reason)
    {
        if (!ProtoMan.TryIndex(jobId, out var job))
        {
            reason = null;
            return true;
        }

        return IsJobAllowed(job, profile?.Faction, out reason);
    }

    /// <summary>
    /// Checks whether a job is accessible for the given faction ID.
    /// </summary>
    public bool IsJobAllowed(
        JobPrototype job,
        ProtoId<CharacterFactionPrototype>? characterFaction,
        [NotNullWhen(false)] out FormattedMessage? reason)
    {
        if (job.Faction == null || characterFaction == job.Faction)
        {
            reason = null;
            return true;
        }

        var requiredFactionName = ProtoMan.TryIndex(job.Faction.Value, out var factionProto)
            ? Loc.GetString(factionProto.Name)
            : Loc.GetString("character-faction-unknown");

        var locKey = characterFaction == null
            ? "character-faction-job-requires-faction-none"
            : "character-faction-job-requires-faction";

        reason = FormattedMessage.FromMarkupPermissive(
            Loc.GetString(locKey, ("faction", requiredFactionName)));
        return false;
    }

    /// <summary>
    /// Returns all defined character factions ordered by tier (Major first), descending weight, then ID.
    /// </summary>
    public List<CharacterFactionPrototype> GetSortedFactions(CharacterFactionType? typeFilter = null)
    {
        var result = new List<CharacterFactionPrototype>();
        foreach (var faction in ProtoMan.EnumeratePrototypes<CharacterFactionPrototype>())
        {
            if (typeFilter != null && faction.FactionType != typeFilter.Value)
                continue;

            result.Add(faction);
        }

        result.Sort(CompareFactions);
        return result;
    }

    private static int CompareFactions(CharacterFactionPrototype x, CharacterFactionPrototype y)
    {
        var tierCmp = x.FactionType.CompareTo(y.FactionType);
        if (tierCmp != 0)
            return tierCmp;

        var weightCmp = -x.Weight.CompareTo(y.Weight);
        return weightCmp != 0 ? weightCmp : string.Compare(x.ID, y.ID, StringComparison.Ordinal);
    }
}
