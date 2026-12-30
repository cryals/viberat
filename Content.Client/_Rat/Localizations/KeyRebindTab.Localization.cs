namespace Content.Client.Options.UI.Tabs
{
    public sealed partial class KeyRebindTab
    {
        /// <summary>
        /// Updates key-binding labels and reset buttons for the current language.
        /// Unapplied settings are preserved.
        /// </summary>
        public void ReloadLocalization()
        {
            BindsExplanationLabel.Text = Loc.GetString("ui-options-binds-explanation");
            ResetAllButton.Text = Loc.GetString("ui-options-binds-reset-all");
            foreach (var refresh in _reloadLocalizedText)
                refresh();
            foreach (var control in _keyControls.Values)
            {
                control.ResetButton.Text = Loc.GetString("ui-options-bind-reset");
                control.BindButton1.UpdateText();
                control.BindButton2.UpdateText();
            }
            if (_currentlyRebinding != null)
                _currentlyRebinding.Button.Text = Loc.GetString("ui-options-key-prompt");
        }

    }
}
