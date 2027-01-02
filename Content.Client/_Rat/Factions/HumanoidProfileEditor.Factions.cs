using Content.Shared._Rat.Factions;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.Client.Lobby.UI;

public sealed partial class HumanoidProfileEditor
{
    public event Action? OnOpenFactionSelection;
    public event Action<ProtoId<CharacterFactionPrototype>>? OnOpenFactionDescription;

    private void InitializeFactionControls()
    {
        ChooseFactionButton.OnPressed += _ => OnOpenFactionSelection?.Invoke();
        FactionInfoButton.OnPressed += _ =>
        {
            if (Profile?.Faction is { } factionId)
                OnOpenFactionDescription?.Invoke(factionId);
        };
    }

    public void UpdateFactionControls()
    {
        FactionTitleLabel.Text = Loc.GetString("humanoid-profile-editor-faction-label");
        ChooseFactionButton.Text = Loc.GetString("humanoid-profile-editor-choose-faction-button");
        FactionInfoButton.Text = Loc.GetString("character-faction-description-button");

        if (Profile?.Faction is { } factionId && _prototypeManager.TryIndex(factionId, out var factionProto))
        {
            var tier = factionProto.FactionType == CharacterFactionType.Major
                ? Loc.GetString("character-faction-type-major-badge")
                : Loc.GetString("character-faction-type-minor-badge");

            FactionValueLabel.Text = Loc.GetString(
                "humanoid-profile-editor-faction-locked-value",
                ("faction", Loc.GetString(factionProto.Name)),
                ("tier", tier));
            FactionValueLabel.FontColorOverride = factionProto.Enabled
                ? factionProto.Color
                : Color.FromHex("#8D9096");
            FactionValueLabel.ToolTip = Loc.GetString("humanoid-profile-editor-faction-locked-tooltip");

            FactionInfoButton.Visible = true;
            ChooseFactionButton.Visible = false;
        }
        else
        {
            FactionValueLabel.Text = Loc.GetString("humanoid-profile-editor-faction-none");
            FactionValueLabel.FontColorOverride = Color.FromHex("#D4A037");
            FactionValueLabel.ToolTip = Loc.GetString("humanoid-profile-editor-faction-none-tooltip");

            FactionInfoButton.Visible = false;
            ChooseFactionButton.Visible = Profile != null;
        }
    }
}
