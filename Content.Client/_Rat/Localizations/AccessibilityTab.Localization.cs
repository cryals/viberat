namespace Content.Client.Options.UI.Tabs;

public sealed partial class AccessibilityTab
{
    public void ReloadLocalization()
    {
        AccessibilityHeaderReducedMotionLabel.Text = Loc.GetString("ui-options-accessibility-header-reduced-motion");
        ReducedMotionCheckBox.Text = Loc.GetString("ui-options-reduced-motion");
        ReducedMotionCheckBox.ToolTip = Loc.GetString("ui-options-reduced-motion-tooltip");
        DisableAiStaticCheckBox.Text = Loc.GetString("ui-options-disable-ai-static");
        DisableAiStaticCheckBox.ToolTip = Loc.GetString("ui-options-disable-ai-static-tooltip");
        DisableBlurryVisionCheckBox.Text = Loc.GetString("ui-options-disable-blurry-vision");
        DisableBlurryVisionCheckBox.ToolTip = Loc.GetString("ui-options-disable-blurry-vision-tooltip");
        DisableDrunkOverlayCheckBox.Text = Loc.GetString("ui-options-disable-drunk-overlay");
        DisableDrunkOverlayCheckBox.ToolTip = Loc.GetString("ui-options-disable-drunk-overlay-tooltip");
        DisableFlashEffectCheckBox.Text = Loc.GetString("ui-options-disable-flash-effect");
        DisableFlashEffectCheckBox.ToolTip = Loc.GetString("ui-options-disable-flash-effect-tooltip");
        DisableHeatDistortionCheckBox.Text = Loc.GetString("ui-options-disable-heat-distortion");
        DisableHeatDistortionCheckBox.ToolTip = Loc.GetString("ui-options-disable-heat-distortion-tooltip");
        DisableNightVisionNoiseCheckBox.Text = Loc.GetString("ui-options-disable-nv-noise");
        DisableNightVisionNoiseCheckBox.ToolTip = Loc.GetString("ui-options-disable-nv-noise-tooltip");
        DisableRainbowOverlayCheckBox.Text = Loc.GetString("ui-options-disable-rainbow-overlay");
        DisableRainbowOverlayCheckBox.ToolTip = Loc.GetString("ui-options-disable-rainbow-overlay-tooltip");
        DisableSinguloWarpCheckBox.Text = Loc.GetString("ui-options-disable-singulo-warp");
        DisableSinguloWarpCheckBox.ToolTip = Loc.GetString("ui-options-disable-singulo-warp-tooltip");
        AccessibilityHeaderVisualsLabel.Text = Loc.GetString("ui-options-accessibility-header-visuals");
        EnableColorNameCheckBox.Text = Loc.GetString("ui-options-enable-color-name");
        ColorblindFriendlyCheckBox.Text = Loc.GetString("ui-options-colorblind-friendly");
        ScreenShakeIntensitySlider.Title = Loc.GetString("ui-options-screen-shake-intensity");
        ChatWindowOpacitySlider.Title = Loc.GetString("ui-options-chat-window-opacity");
        SpeechBubbleTextOpacitySlider.Title = Loc.GetString("ui-options-speech-bubble-text-opacity");
        SpeechBubbleSpeakerOpacitySlider.Title = Loc.GetString("ui-options-speech-bubble-speaker-opacity");
        SpeechBubbleBackgroundOpacitySlider.Title = Loc.GetString("ui-options-speech-bubble-background-opacity");
        EnableChatTypingPreview.Text = Loc.GetString("ui-options-chat-preview");
        PreviewBubbleBackgroundOpacitySlider.Title = Loc.GetString("ui-options-preview-bubble-background-opacity");
        VacuumOverlayIntensityOpacitySlider.Title = Loc.GetString("ui-options-vacuum-overlay-intensity");
        AutoFillHighlightsCheckBox.Text = Loc.GetString("ui-options-auto-fill-highlights");
        HighlightsColorSlider.Title = Loc.GetString("ui-options-highlights-color");
        HighlightsColorSlider.Example = Loc.GetString("ui-options-highlights-color-example");
        AccessibilityHeaderContentLabel.Text = Loc.GetString("ui-options-accessibility-header-content");
        CensorNudityCheckBox.Text = Loc.GetString("ui-options-censor-nudity");
        Control.ReloadLocalization();
    }
}
