using Content.Shared.CCVar;

namespace Content.Client.Lobby
{
    public sealed partial class LobbyState
    {
        public void ReloadLocalization()
        {
            if (Lobby == null)
                return;

            Lobby.ReloadLocalization();
            _userInterfaceManager.GetUIController<LobbyUIController>().RefreshFactionLocalization();
            var lobbyNameCvar = _cfg.GetCVar(CCVars.ServerLobbyName);
            var serverName = _baseClient.GameInfo?.ServerName ?? string.Empty;

            Lobby.ServerName.Text = string.IsNullOrEmpty(lobbyNameCvar)
                ? Loc.GetString("ui-lobby-title", ("serverName", serverName))
                : lobbyNameCvar;

            UpdateLobbyUi();
        }
    }
}
