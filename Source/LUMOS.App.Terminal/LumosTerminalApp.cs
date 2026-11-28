using LUMOS.Sdk;
using LUMOS.UI;
using LUMOS.Core;

namespace LUMOS.App.Terminal;

public sealed class LumosTerminalApp : ILumosApp
{
    private readonly ILumosAppContext _ctx;
    private readonly List<String> _termLines = [];
    private readonly List<String> _termHistory = [];
    private Int32 _termHistIdx = -1;
    private String _termInput = String.Empty;
    private Boolean _termKeyboardOpen = true;

    public LumosTerminalApp(ILumosAppContext ctx)
    {
        _ctx = ctx;
        RunTerminalCommand("uname -sr");
    }

    public String AppId => AppModule.Manifest.Id;
    public LumosAppManifest Manifest => AppModule.Manifest;

    public IReadOnlyList<LumosContextMenuItem>? GetContextMenuAt(Int32 x, Int32 y)
    {
        List<LumosContextMenuItem> items = [new("copy", "Copy output", LumuiDesignTokens.Glyphs.FileLines)];
        if (LumosClipboardStore.Current.Kind == LumosClipboardKind.Text)
        {
            items.Add(new("paste", "Paste", LumuiDesignTokens.Glyphs.Plus));
        }

        return items;
    }

    public Boolean HandleContextMenuAction(String actionId, Int32 x, Int32 y) => actionId switch
    {
        "copy" => TryCopySelection(),
        "paste" => TryPasteClipboard(),
        _ => false
    };

    public Boolean TryCopySelection()
    {
        String text = !String.IsNullOrEmpty(_termInput)
            ? _termInput
            : (_termLines.Count > 0 ? String.Join("\n", _termLines) : String.Empty);
        if (String.IsNullOrEmpty(text)) return false;
        LumosClipboardStore.SetText(text);
        return true;
    }

    public Boolean TryCutSelection()
    {
        if (String.IsNullOrEmpty(_termInput)) return false;
        LumosClipboardStore.SetText(_termInput);
        _termInput = String.Empty;
        return true;
    }

    public Boolean TryPasteClipboard()
    {
        LumosClipboardData clip = LumosClipboardStore.Current;
        if (clip.Kind != LumosClipboardKind.Text || String.IsNullOrEmpty(clip.Text)) return false;
        String clean = clip.Text.Replace("\r", String.Empty).Replace("\n", " ");
        _termInput += clean;
        return true;
    }

    public Boolean OnHardwareBack()
    {
        if (_termKeyboardOpen) { _termKeyboardOpen = false; return true; }
        return false;
    }

    public void Render(FramebufferCanvas fb, List<HitBox> hits, LiteTheme th, Int32 barH, Int32 navH)
    {
        fb.FillRect(0, 0, fb.Width, fb.Height, th.Bg);
        Int32 pad = LumuiChrome.PagePad(fb);
        Int32 fw = fb.Width - (pad * 2);
        Int32 y = LumuiChrome.DrawPageHeader(fb, hits, th, barH, "SHELL", "Terminal");

        if (!_ctx.System.Permissions.IsGranted(AppId, LumosPermission.SystemProcessControl))
        {
            DrawPermissionBlocked(fb, hits, th, pad, y, fw, "Process & shell permission is disabled.");
            return;
        }

        Int32 kbH = _termKeyboardOpen ? LiteUiPrimitives.KeyboardHeight(fb, showSuggestions: false) : 0;
        Int32 kbTop = fb.Height - navH - kbH;
        Int32 ch = Math.Max(fb.Sc(110), kbTop - y - fb.Sc(8));

        // Full-height interactive terminal console — tap anywhere inside to focus directly
        fb.FillRect(pad, y, fw, ch, FramebufferCanvas.Hex(0x0B0E14));
        fb.FillRect(pad, y + ch - fb.Sc(2), fw, fb.Sc(2), _termKeyboardOpen ? th.Accent : th.Hairline);
        LiteUiPrimitives.AddHit(fb, hits, pad, y, fw, ch, LiteAction.ToggleKeyboard, 1);

        // Compact inline Clear button in top-right corner of the console surface (zero header overhead)
        Int32 clrSz = fb.Sc(28);
        Int32 clrX = pad + fw - clrSz - fb.Sc(6);
        Int32 clrY = y + fb.Sc(6);
        LiteUiPrimitives.DrawIconButton(fb, hits, clrX, clrY, clrSz, clrSz, FramebufferCanvas.Rgba(255, 255, 255, 22), 0, FramebufferCanvas.Hex(0x9FB0C4), LumuiDesignTokens.Glyphs.Trash, fb.Sc(11.5f), 3, LiteAction.TermClear);

        Int32 monoPx = fb.Sc(LumuiDesignTokens.Typography.MonoDp);
        Int32 lineH = fb.Sc(18);
        Int32 maxRows = Math.Max(1, (ch - fb.Sc(22)) / lineH);
        Int32 historyRows = Math.Max(0, maxRows - 1);
        Int32 startIdx = Math.Max(0, _termLines.Count - historyRows);

        Int32 ly = y + fb.Sc(20);
        for (Int32 i = startIdx; i < _termLines.Count && ly < y + ch - lineH; i++)
        {
            Int32 rowMaxW = (ly < y + fb.Sc(42)) ? (fw - clrSz - fb.Sc(28)) : (fw - fb.Sc(20));
            fb.DrawText(pad + fb.Sc(10), ly, _termLines[i], monoPx, 7, FramebufferCanvas.Hex(0xDCE6F2), Math.Max(fb.Sc(40), rowMaxW));
            ly += lineH;
        }

        // Inline interactive prompt directly inside the terminal buffer
        String promptDisp = _termKeyboardOpen
            ? $"$ {_termInput}_"
            : (String.IsNullOrEmpty(_termInput) ? "$ " : $"$ {_termInput}");
        fb.DrawText(pad + fb.Sc(10), ly, promptDisp, monoPx, 7, FramebufferCanvas.Hex(0x6CE095), fw - fb.Sc(20));

        if (_termKeyboardOpen)
        {
            LiteUiPrimitives.DrawWp75Keyboard(fb, hits, th, kbTop, _ctx.Display.KeyboardLayer, LiteUiPrimitives.LangNames[_ctx.Display.LanguageIndex], suggestions: null, kbState: _ctx.Display.KeyboardInteraction);
        }
    }

    public Boolean HandleAction(HitBox hit, Int32 tapX = 0, Int32 tapY = 0)
    {
        _ = tapX;
        _ = tapY;
        switch (hit.Action)
        {
            case LiteAction.PermJumpSettings:
                _ctx.System.RequestLaunchApp("settings:permissions");
                return true;
            case LiteAction.ToggleKeyboard:
                _termKeyboardOpen = hit.Param != 0;
                return true;
            case LiteAction.TermQuick:
                if (!String.IsNullOrEmpty(hit.StrParam)) RunTerminalCommand(hit.StrParam);
                return true;
            case LiteAction.TermClear:
                _termLines.Clear();
                return true;
            case LiteAction.TermHistoryPrev:
                if (_termHistory.Count > 0) { _termHistIdx = Math.Max(0, _termHistIdx - 1); _termInput = _termHistory[_termHistIdx]; }
                return true;
            case LiteAction.KeyChar:
                _termInput += (Char)hit.Param;
                return true;
            case LiteAction.KeyBackspace:
                if (_termInput.Length > 0) _termInput = _termInput[..^1];
                return true;
            case LiteAction.KeyEnter:
                if (_termInput.Length > 0)
                {
                    RunTerminalCommand(_termInput);
                    _termInput = String.Empty;
                }
                return true;
            default:
                return false;
        }
    }

    private void RunTerminalCommand(String cmd)
    {
        if (String.IsNullOrWhiteSpace(cmd)) return;
        _termHistory.Add(cmd);
        _termHistIdx = _termHistory.Count;
        if (String.Equals(cmd.Trim(), "clear", StringComparison.OrdinalIgnoreCase))
        {
            _termLines.Clear();
            return;
        }
        PushTermLine($"$ {cmd}");
        String output = _ctx.System.RunShellCapture($"{cmd} 2>&1");
        String[] lines = output.Split('\n');
        for (Int32 i = 0; i < lines.Length && i < 32; i++)
        {
            String trimmed = lines[i].TrimEnd('\r');
            if (trimmed.Length > 0) PushTermLine(trimmed);
        }
    }

    private void PushTermLine(String line)
    {
        _termLines.Add(line);
        while (_termLines.Count > 48) _termLines.RemoveAt(0);
    }

    private static void DrawPermissionBlocked(FramebufferCanvas fb, List<HitBox> hits, LiteTheme th, Int32 pad, Int32 y, Int32 fw, String message)
    {
        fb.FillRect(pad, y, fw, fb.Sc(136), th.Surface);
        fb.FillRect(pad, y, fb.Sc(4), fb.Sc(136), th.Danger);
        fb.DrawGlyphCentered(pad + fb.Sc(26), y + fb.Sc(30), LumuiDesignTokens.Glyphs.Shield, fb.Sc(18), 3, th.Danger);
        fb.DrawText(pad + fb.Sc(48), y + fb.Sc(36), "Permission required", fb.Sc(16), 1, th.Ink, fw - fb.Sc(60));
        fb.DrawText(pad + fb.Sc(16), y + fb.Sc(66), message, fb.Sc(12.5f), 0, th.Ink2, fw - fb.Sc(32));
        LumuiChrome.DrawIconLabelButton(fb, hits, pad + fb.Sc(16), y + fb.Sc(84), fb.Sc(164), fb.Sc(38), th.Accent, 0, FramebufferCanvas.Hex(0xFFFFFF), LumuiDesignTokens.Glyphs.Gear, 3, "Permissions", LiteAction.PermJumpSettings);
    }

    public void Dispose() { }
}
