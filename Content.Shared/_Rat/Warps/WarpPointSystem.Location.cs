using Content.Shared.Pinpointer;

namespace Content.Shared.Warps;

public sealed partial class WarpPointSystem
{
    public string GetDisplayLocation(EntityUid uid, WarpPointComponent component)
    {
        if (component.Location is not { } location)
            return Name(uid);

        // Configurable beacons copy their displayed (or player-edited) label into Location.
        // Ordinary warp points instead store a localization key.
        if (HasComp<ConfigurableNavMapBeaconComponent>(uid) &&
            TryComp<NavMapBeaconComponent>(uid, out var beacon) &&
            beacon.Text == location.Id)
            return location.Id;

        return Loc.GetString(location.Id);
    }
}
