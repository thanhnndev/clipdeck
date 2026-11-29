# Contributing to ClipDeck

Thanks for helping! Bug reports and ideas go to [Issues](https://github.com/thanhnndev/clipdeck/issues). For code, open a pull request against `main`.

*Tiếng Việt: bạn có thể viết issue / PR bằng tiếng Việt.*

## Translating ClipDeck

ClipDeck ships in **English** and **Tiếng Việt**. Every UI string lives in one JSON file per language in [`Strings/`](Strings/):

```
Strings/
  en.json   ← source of truth (fallback for any missing key)
  vi.json
```

### Add a language

1. Copy `Strings/en.json` to `Strings/<code>.json`, where `<code>` is a language tag:
   `fr`, `de`, `ja`, `zh-Hans`, `pt-BR`… Use the bare language (`fr`) unless the regional variant really differs (`pt-BR` vs `pt-PT`).
2. Set `"_language.name"` to the language's own name — e.g. `"Français"`, `"日本語"`. This is what appears in **Settings → Language**.
3. Translate the values. **Don't change the keys.**
4. Build and check it (below), then open a pull request.

The file is picked up automatically — no code changes needed. With **Settings → Language → Use Windows language**, ClipDeck chooses your file when Windows is set to that language.

### Rules for values

- **Placeholders** `{0}`, `{1}` must stay. Formats like `{0:N0}` (number with separators) must keep the part after the colon.
- **Plurals:** keys ending in `.one` / `.other`. `.one` is used when the count is exactly 1, `.other` for everything else. If your language has no plural forms (Vietnamese, Japanese, Chinese…), write only `.other`.
- Keep `\n` (line break) and `\"` (quote) escapes.
- Keyboard keys (`Ctrl`, `Shift`, `Win+V`, `Enter`…) stay as they are.
- A missing key falls back to English, so a partial translation is fine to start with.

### Try it

```powershell
dotnet build -c Release
& "$env:LOCALAPPDATA\ClipDeckBuild\bin\ClipDeck\release_win-x64\ClipDeck.exe" --settings
```

Choose your language in **Settings → Language** and press **Restart now**. Check the popup (`Win+Shift+V`), its right-click menu, the preview pane, every Settings section, and the tray menu — long translations should still fit.

### Microsoft Store

For the Store listing to show your language, also add it to `<Resources>` in [`Package.appxmanifest`](Package.appxmanifest), e.g. `<Resource Language="fr-FR" />`. Store descriptions are maintained separately (see [store/STORE.md](store/STORE.md)); feel free to include a translated description in your PR.

## Code

- .NET 10 SDK, Windows 10 19041+ — see the build steps in [README.md](README.md).
- Keep the app dependency-light and native (WinUI 3). Prefer small, focused PRs.
- New UI text goes into `Strings/en.json` (and `vi.json` if you can) — never hard-code strings in XAML or C#:
  - XAML: `Text="{local:L Key=Settings.Theme.Title}"`
  - C#: `Loc.T("Key")`, `Loc.F("Key", arg)`, `Loc.P("Key", count)` for plurals.
