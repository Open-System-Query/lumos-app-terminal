# LUMOS-App-Terminal

Interactive Linux command shell application for [LUMOS](https://github.com/Open-System-Query/lumos).

[![License: GPL-3.0-only](https://img.shields.io/badge/License-GPL--3.0--only-blue.svg)](LICENSE)

<p>
  <img src="docs/media/preview.png" alt="LUMOS Terminal" width="280" />
</p>

---

## Features

- Executes local Linux shell commands with scrollable monospace output.
- Maintains command history and integrates directly with the LUMOS on-screen keyboard.
- Useful for on-device diagnostics, log inspection, and developer workflows.

## Manifest

| Field | Value |
| --- | --- |
| **App ID** | `terminal` |
| **Category** | Developer |
| **Permissions** | `system.process`, `storage.files` |
| **SDK Services** | `Display`, `System` |

## Building

Built independently against `LUMOS.Sdk` and packaged as a `.lumos` app:

```sh
# Standalone check
dotnet build Source/LUMOS.App.Terminal/LUMOS.App.Terminal.csproj -c Release

# Package and install over USB
ldb pack . ./terminal.lumos
ldb install ./terminal.lumos
```

## License

GPL-3.0-only. See [LICENSE](LICENSE).
