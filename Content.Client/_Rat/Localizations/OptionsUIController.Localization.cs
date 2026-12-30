namespace Content.Client.UserInterface.Systems.EscapeMenu;

public sealed partial class OptionsUIController
{
    /// <summary>
    /// Updates the settings window for the current language if it is already open.
    /// </summary>
    public void ReloadLocalization()
    {
        if (_optionsWindow is { Disposed: false, IsOpen: true })
            _optionsWindow.ReloadLocalization();
    }
}
