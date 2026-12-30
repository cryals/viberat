namespace Content.Client.Options.UI.Tabs;

public sealed partial class AudioTab
{
    /// <summary>
    /// Updates audio controls and volume labels for the current language.
    /// Unapplied settings are preserved.
    /// </summary>
    public void ReloadLocalization()
    {
        VolumeLabel.Text = Loc.GetString("ui-options-volume-label");
        DropDownAudioDevice.Title = Loc.GetString("ui-options-audio-device");
        SliderVolumeMaster.Title = Loc.GetString("ui-options-master-volume");
        SliderVolumeMidi.Title = Loc.GetString("ui-options-midi-volume");
        SliderVolumeAmbientMusic.Title = Loc.GetString("ui-options-ambient-music-volume");
        SliderVolumeAmbience.Title = Loc.GetString("ui-options-ambience-volume");
        SliderVolumeLobby.Title = Loc.GetString("ui-options-lobby-volume");
        SliderVolumeInterface.Title = Loc.GetString("ui-options-interface-volume");
        SliderMaxAmbienceSounds.Title = Loc.GetString("ui-options-ambience-max-sounds");
        LobbyMusicCheckBox.Text = Loc.GetString("ui-options-lobby-music");
        RestartSoundsCheckBox.Text = Loc.GetString("ui-options-restart-sounds");
        EventMusicCheckBox.Text = Loc.GetString("ui-options-event-music");
        AdminSoundsCheckBox.Text = Loc.GetString("ui-options-admin-sounds");
        BwoinkSoundCheckBox.Text = Loc.GetString("ui-options-bwoink-sound");
        AudioHrtfCheckBox.Text = Loc.GetString("ui-options-audio-hrtf");
        MuteUnfocusedCheckBox.Text = Loc.GetString("ui-options-mute-unfocused");
        Control.ReloadLocalization();
    }

}
