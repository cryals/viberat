namespace Content.Client.Options.UI.Tabs;

public sealed partial class GraphicsTab
{
    public void ReloadLocalization()
    {
        DisplayLabelLabel.Text = Loc.GetString("ui-options-display-label");
        FullscreenCheckBox.Text = Loc.GetString("ui-options-fullscreen");
        VSyncCheckBox.Text = Loc.GetString("ui-options-vsync");
        MaxFpsContainer.ToolTip = Loc.GetString("ui-options-max-fps-tooltip");
        MaxFpsLabel.Text = Loc.GetString("ui-options-max-fps");
        MaxFpsDisplayRateButton.Text = Loc.GetString("ui-options-max-fps-display-rate");
        QualityLabelLabel.Text = Loc.GetString("ui-options-quality-label");
        DropDownLightingQuality.Title = Loc.GetString("ui-options-lighting-label");
        ViewportLowResCheckBox.Text = Loc.GetString("ui-options-vp-low-res");
        ParallaxLowQualityCheckBox.Text = Loc.GetString("ui-options-parallax-low-quality");
        AmbientOcclusionCheckBox.Text = Loc.GetString("ui-options-ambient-occlusion");
        SharpnessSlider.Title = Loc.GetString("ui-options-sharpness");
        InterfaceLabelLabel.Text = Loc.GetString("ui-options-interface-label");
        DropDownUIScale.Title = Loc.GetString("ui-options-scale-label");
        ViewportStretchCheckBox.Text = Loc.GetString("ui-options-vp-stretch");
        IntegerScalingCheckBox.Text = Loc.GetString("ui-options-vp-integer-scaling");
        IntegerScalingCheckBox.ToolTip = Loc.GetString("ui-options-vp-integer-scaling-tooltip");
        DropDownFilterMode.Title = Loc.GetString("ui-options-filter-label");
        ViewportVerticalFitCheckBox.Text = Loc.GetString("ui-options-vp-vertical-fit");
        ViewportVerticalFitCheckBox.ToolTip = Loc.GetString("ui-options-vp-vertical-fit-tooltip");
        MiscLabelLabel.Text = Loc.GetString("ui-options-misc-label");
        FpsCounterCheckBox.Text = Loc.GetString("ui-options-fps-counter");
        Control.ReloadLocalization();
    }
}
