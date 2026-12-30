namespace Content.Client.Lobby.UI;

public sealed partial class LobbyCharacterPreviewPanel
{
    public void ReloadLocalization()
    {
        Header.Text = Loc.GetString("lobby-character-preview-panel-header");
        CharacterSetup.Text = Loc.GetString("lobby-character-preview-panel-character-setup-button");
        Unloaded.Text = Loc.GetString("lobby-character-preview-panel-unloaded-preferences-label");
    }
}
