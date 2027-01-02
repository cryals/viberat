using System.Linq;
using Content.Client._Rat.Factions.UI;
using Content.Shared._Rat.Factions;
using Content.Shared.Preferences;
using Robust.Shared.Prototypes;

namespace Content.Client.Lobby;

public sealed partial class LobbyUIController
{
    private FactionSelectionWindow? _factionSelectionWindow;
    private FactionDescriptionWindow? _factionDescriptionWindow;
    private int? _dismissedFactionPromptSlot;
    private bool _closingFactionSelectionProgrammatically;

    private bool IsCharacterSetupOpen =>
        _stateManager.CurrentState is LobbyState { Lobby.CharacterSetupState.Visible: true };

    internal void OnCharacterSetupOpened()
    {
        _dismissedFactionPromptSlot = null;
        ShowFactionSelectionIfNeeded();
    }

    internal void CloseFactionWindows()
    {
        CloseFactionSelectionWindow();
        CloseFactionDescriptionWindow();
        _dismissedFactionPromptSlot = null;
    }

    private void ShowFactionSelectionIfNeeded()
    {
        if (!_preferencesManager.ServerDataLoaded || !IsCharacterSetupOpen)
        {
            CloseFactionSelectionWindow();
            return;
        }

        if (EditedProfile == null || EditedSlot == null)
        {
            CloseFactionSelectionWindow();
            return;
        }

        if (EditedProfile.Faction != null)
        {
            _dismissedFactionPromptSlot = null;
            CloseFactionSelectionWindow();
            return;
        }

        if (_dismissedFactionPromptSlot == EditedSlot)
            return;

        if (!_prototypeManager.EnumeratePrototypes<CharacterFactionPrototype>().Any())
            return;

        OpenFactionSelectionWindow();
    }

    private void OpenFactionSelectionWindow()
    {
        if (EditedProfile is not { Faction: null } || EditedSlot is null)
            return;

        if (_factionSelectionWindow == null || _factionSelectionWindow.Disposed)
        {
            _factionSelectionWindow = new FactionSelectionWindow();
            _factionSelectionWindow.OnFactionSelected += HandleFactionSelected;
            _factionSelectionWindow.OnClose += HandleFactionSelectionClosed;
        }
        else
        {
            _factionSelectionWindow.RebuildFactions();
        }

        if (!_factionSelectionWindow.IsOpen)
            _factionSelectionWindow.OpenCenteredClamped();
        else
            _factionSelectionWindow.MoveToFront();
    }

    private void HandleFactionSelectionClosed()
    {
        if (!_closingFactionSelectionProgrammatically && EditedProfile is { Faction: null })
            _dismissedFactionPromptSlot = EditedSlot;

        _factionSelectionWindow = null;
    }

    private void HandleFactionSelected(ProtoId<CharacterFactionPrototype> factionId)
    {
        if (EditedProfile is not { Faction: null } || EditedSlot is not { } slot)
            return;

        if (!EntityManager.System<SharedCharacterFactionSystem>().IsFactionJoinable(factionId))
            return;

        var updatedProfile = EditedProfile.WithFaction(factionId);
        _dismissedFactionPromptSlot = null;
        CloseFactionSelectionWindow();

        _preferencesManager.UpdateCharacter(updatedProfile, slot);
        ReloadCharacterSetup();
    }

    private void OpenFactionDescriptionWindow(ProtoId<CharacterFactionPrototype> factionId)
    {
        if (!_prototypeManager.TryIndex(factionId, out var factionProto))
            return;

        if (_factionDescriptionWindow == null || _factionDescriptionWindow.Disposed)
        {
            _factionDescriptionWindow = new FactionDescriptionWindow();
            _factionDescriptionWindow.OnClose += () => _factionDescriptionWindow = null;
        }

        _factionDescriptionWindow.SetFaction(factionProto);
        if (!_factionDescriptionWindow.IsOpen)
            _factionDescriptionWindow.OpenCenteredClamped();
        else
            _factionDescriptionWindow.MoveToFront();
    }

    internal void RefreshFactionLocalization()
    {
        _profileEditor?.UpdateFactionControls();
        _profileEditor?.RefreshJobs();
        _characterSetup?.ReloadCharacterPickers();
    }

    private void RefreshFactionUi()
    {
        _profileEditor?.UpdateFactionControls();
        _profileEditor?.RefreshJobs();

        if (_factionSelectionWindow is { Disposed: false })
        {
            _factionSelectionWindow.RebuildFactions();
            _factionSelectionWindow.RefreshLocalization();
        }

        if (_factionDescriptionWindow is { Disposed: false, IsOpen: true }
            && EditedProfile?.Faction is { } factionId
            && _prototypeManager.TryIndex(factionId, out var factionProto))
        {
            _factionDescriptionWindow.SetFaction(factionProto);
        }
    }

    private void CreateNewCharacterForSetup()
    {
        var newProfile = HumanoidCharacterProfile.Random().WithJobFromCvar(_configurationManager);
        _preferencesManager.CreateCharacter(newProfile);

        if (_preferencesManager.Preferences?.TryIndexOfCharacter(newProfile, out var newSlot) == true)
            _preferencesManager.SelectCharacter(newSlot);

        _dismissedFactionPromptSlot = null;
        ReloadCharacterSetup();
    }

    private void CloseFactionSelectionWindow()
    {
        if (_factionSelectionWindow == null)
            return;

        var window = _factionSelectionWindow;
        _factionSelectionWindow = null;

        if (!window.Disposed)
        {
            _closingFactionSelectionProgrammatically = true;
            try
            {
                window.Close();
            }
            finally
            {
                _closingFactionSelectionProgrammatically = false;
            }
        }
    }

    private void CloseFactionDescriptionWindow()
    {
        if (_factionDescriptionWindow == null)
            return;

        var window = _factionDescriptionWindow;
        _factionDescriptionWindow = null;

        if (!window.Disposed)
            window.Close();
    }
}
