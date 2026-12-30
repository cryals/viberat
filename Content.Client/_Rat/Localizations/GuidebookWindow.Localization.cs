namespace Content.Client.Guidebook.Controls;

public sealed partial class GuidebookWindow
{
    protected override void EnteredTree()
    {
        base.EnteredTree();
        _languages.CultureChanged += RefreshLanguage;
    }

    protected override void ExitedTree()
    {
        _languages.CultureChanged -= RefreshLanguage;
        base.ExitedTree();
    }

    private void RefreshLanguage(System.Globalization.CultureInfo previous, System.Globalization.CultureInfo current)
    {
        Title = Loc.GetString("guidebook-window-title");
        BackButton.ToolTip = Loc.GetString("guidebook-history-back-tooltip");
        ForwardButton.ToolTip = Loc.GetString("guidebook-history-forward-tooltip");
        HomeButton.Text = Loc.GetString("ui-rules-button-home");
        SearchBar.PlaceHolder = Loc.GetString("guidebook-filter-placeholder-text");
        RepopulateTree(_roots, _forcedRoot);
        if (Selected is { } id && _entries.TryGetValue(id, out var entry))
            ShowGuide(entry);
    }
}
