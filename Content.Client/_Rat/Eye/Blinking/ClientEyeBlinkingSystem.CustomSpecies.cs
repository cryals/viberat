using Content.Shared.Eye.Blinking;

namespace Content.Client.Eye.Blinking;

public sealed partial class ClientEyeBlinkingSystem
{
    /// <summary>
    /// Rebuilds eyelid layers or updates their color for a local preview entity when donor eyes or skin color change
    /// without a network state update.
    /// </summary>
    public void RefreshCustomEyelids(Entity<EyeBlinkingComponent> ent, Color skinColor)
    {
        SetEyelidsColor(ent, skinColor);
        SyncEyelids(ent);
    }

    private void SyncEyelids(Entity<EyeBlinkingComponent> ent)
    {
        if (ent.Comp.LastEyelidsSprite != ent.Comp.EyelidsSprite)
        {
            ent.Comp.LastEyelidsSprite = ent.Comp.EyelidsSprite;
            ent.Comp.LastEyelidsColor = ent.Comp.EyelidsColor;
            InitEyeBlinking(ent, GetActiveEntity(ent));
        }
        else if (ent.Comp.LastEyelidsColor != ent.Comp.EyelidsColor)
        {
            ent.Comp.LastEyelidsColor = ent.Comp.EyelidsColor;
            UpdateEyelidsColor(ent, GetActiveEntity(ent));
        }
    }
}
