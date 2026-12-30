namespace Content.Client.Options.UI;

public sealed partial class OptionsTabControlRow
{
    /// <summary>
    /// Updates the settings buttons and option labels without applying or resetting edits.
    /// </summary>
    public void ReloadLocalization()
    {
        DefaultButton.Text = _loc.GetString("ui-options-default");
        ResetButton.Text = _loc.GetString("ui-options-reset-all");
        ApplyButton.Text = _loc.GetString("ui-options-apply");
        foreach (var option in _options)
            option.ReloadLocalization();
    }
}
