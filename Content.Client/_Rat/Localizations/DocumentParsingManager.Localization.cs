using Robust.Shared.ContentPack;
using Robust.Shared.Utility;

namespace Content.Client.Guidebook;

public sealed partial class DocumentParsingManager
{
    internal static ResPath LocalizedPath(IResourceManager resources, ResPath original)
    {
        if (System.Globalization.CultureInfo.CurrentUICulture.Name != "ru-RU")
            return original;

        var translated = new ResPath(original.ToString().Replace("/ServerInfo/Guidebook/", "/ServerInfo/_Rat/ru-RU/Guidebook/"));
        return resources.ContentFileExists(translated) ? translated : original;
    }
}
