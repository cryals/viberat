using Content.Client.UserInterface.Screens;

namespace Content.Client.Gameplay
{
    public partial class GameplayState
    {
        public void ReloadLocalization()
        {
            switch (_uiManager.ActiveScreen)
            {
                case DefaultGameScreen defaultScreen:
                    defaultScreen.TopBar.ReloadLocalization();
                    break;
                case SeparatedChatGameScreen separatedScreen:
                    separatedScreen.TopBar.ReloadLocalization();
                    break;
            }
        }
    }
}
