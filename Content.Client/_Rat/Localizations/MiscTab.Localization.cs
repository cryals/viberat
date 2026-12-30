namespace Content.Client.Options.UI.Tabs;

public sealed partial class MiscTab
{
    public void ReloadLocalization()
    {
        GeneralUiStyleLabel.Text = Loc.GetString("ui-options-general-ui-style");
        DropDownLanguage.Title = Loc.GetString("ui-options-language");
        DropDownHudTheme.Title = Loc.GetString("ui-options-hud-theme");
        DropDownHudLayout.Title = Loc.GetString("ui-options-hud-layout");
        GeneralDiscordLabel.Text = Loc.GetString("ui-options-general-discord");
        DiscordRich.Text = Loc.GetString("ui-options-discordrich");
        GeneralSpeechLabel.Text = Loc.GetString("ui-options-general-speech");
        ShowOocPatronColor.Text = Loc.GetString("ui-options-show-ooc-patron-color");
        ShowLoocAboveHeadCheckBox.Text = Loc.GetString("ui-options-show-looc-on-head");
        FancySpeechBubblesCheckBox.Text = Loc.GetString("ui-options-fancy-speech");
        FancyNameBackgroundsCheckBox.Text = Loc.GetString("ui-options-fancy-name-background");
        GeneralCursorLabel.Text = Loc.GetString("ui-options-general-cursor");
        ShowHeldItemCheckBox.Text = Loc.GetString("ui-options-show-held-item");
        ShowCombatModeIndicatorsCheckBox.Text = Loc.GetString("ui-options-show-combat-mode-indicators");
        GeneralStorageLabel.Text = Loc.GetString("ui-options-general-storage");
        OpaqueStorageWindowCheckBox.Text = Loc.GetString("ui-options-opaque-storage-window");
        StaticStorageUI.Text = Loc.GetString("ui-options-static-storage-ui");
        Control.ReloadLocalization();
    }
}
