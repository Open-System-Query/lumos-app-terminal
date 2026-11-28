using LUMOS.Sdk;
using LUMOS.UI;
using LUMOS.Core;

namespace LUMOS.App.Terminal;

public static class AppModule
{
    public static readonly LumosAppManifest Manifest = new(
        Id: "terminal",
        DisplayName: "Terminal",
        Version: "1.0.0",
        Category: "Developer",
        BrandHex: "#1F2937",
        IconGlyph: LumuiDesignTokens.Glyphs.Terminal,
        RequiredPermissions: [LumosPermission.SystemProcessControl, LumosPermission.StorageFiles]);

    public static void Register() =>
        LumosAppRegistry.Register(Manifest, static (ctx, _) => new LumosTerminalApp(ctx));
}
