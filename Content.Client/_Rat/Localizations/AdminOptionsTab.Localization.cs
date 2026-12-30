namespace Content.Client.Options.UI.Tabs;

public sealed partial class AdminOptionsTab
{
    /// <summary>
    /// Updates admin settings labels and drop-down entries for the current language.
    /// Unapplied settings are preserved.
    /// </summary>
    public void ReloadLocalization()
    {
        AdminPlayerPanelLabel.Text = Loc.GetString("ui-options-admin-player-panel");
        DropDownPlayerTabSymbolSetting.Title = Loc.GetString("ui-options-admin-player-tab-symbol-setting");
        DropDownPlayerTabRoleSetting.Title = Loc.GetString("ui-options-admin-player-tab-role-setting");
        DropDownPlayerTabColorSetting.Title = Loc.GetString("ui-options-admin-player-tab-color-setting");
        AdminOverlayTitleLabel.Text = Loc.GetString("ui-options-admin-overlay-title");
        DropDownOverlayAntagFormat.Title = Loc.GetString("ui-options-admin-overlay-antag-format");
        DropDownOverlayAntagSymbol.Title = Loc.GetString("ui-options-admin-overlay-antag-symbol");
        EnableOverlayPlaytimeCheckBox.Text = Loc.GetString("ui-options-admin-enable-overlay-playtime");
        EnableOverlayStartingJobCheckBox.Text = Loc.GetString("ui-options-admin-enable-overlay-starting-job");
        OverlayMergeDistanceSlider.Title = Loc.GetString("ui-options-admin-overlay-merge-distance");
        OverlayGhostFadeSlider.Title = Loc.GetString("ui-options-admin-overlay-ghost-fade-distance");
        OverlayGhostHideSlider.Title = Loc.GetString("ui-options-admin-overlay-ghost-hide-distance");
        AdminStripOverlayTitleLabel.Text = Loc.GetString("ui-options-admin-strip-overlay-title");
        EnableAdminStripOverlayDefault.Text = Loc.GetString("ui-options-admin-strip-overlay-setting");
        Control.ReloadLocalization();
    }

}
