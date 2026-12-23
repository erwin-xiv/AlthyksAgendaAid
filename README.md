# Althyk's Agenda Aid

A Dalamud plugin for Final Fantasy XIV Online.

⚠️ ***This plugin is in early development and may be unstable. Use at your own risk.*** ⚠️


## Commands

| Command | Description |
| --- | --- |
| `/agenda` | Toggle the main window |
| `/aaa` | Alias for `/agenda` |
| `/agenda config` | Toggle the settings window |
| `/agenda keys` | Debug: show translation keys instead of texts (toggle, not saved) |


## Languages

The plugin is available in **English**, **German** (Deutsch) and **French** (Français). By default it follows the
game client's language; any other client language (e.g. Japanese) falls back to English. The language can be changed
at any time under *Settings → Language*.

Preset task names use the official in-game terms.


## Installation

In Dalamud's plugin installer, you can add this repository by adding the following URL:  
*(Settings > Dalamud Settings > Experimental > Custom Plugin Repository URL)*

```
https://raw.githubusercontent.com/erwin-xiv/DalamudPlugins/main/repo.json
```

Search for **Althyk's Agenda Aid** and install it.


## Development

### Building

Requirements:

- XIVLauncher with Dalamud installed, and the game launched at least once (provides the Dalamud dev assemblies in `%APPDATA%\XIVLauncher\addon\Hooks\dev`)
- .NET 10 SDK or newer (Visual Studio 2022 17.14+ / Visual Studio 2026)

Open `AlthyksAgendaAid.sln` in Visual Studio and build (`Debug|x64` or `Release|x64`), or run `dotnet build`.

The output lands in `AlthyksAgendaAid\bin\x64\<Configuration>\`.


### Loading in-game

1. `/xlsettings` → *Experimental* → *Dev Plugin Locations*: add the full path to `AlthyksAgendaAid\bin\x64\Debug\AlthyksAgendaAid.dll`, save.
2. `/xlplugins` → *Dev Tools* → *Installed Dev Plugins* → enable **Althyk's Agenda Aid**.


## Contributing

Pull requests are welcome! Please ensure that your code adheres to the existing style and conventions.

### Translations

All texts live in `AlthyksAgendaAid/Localization/`: `en.json` is the reference, `de.json` and `fr.json` are the
translations. Each file is a flat list of `"key": "text"` pairs, one per line.

- Placeholders (`{0}`, `{1}`, ...) must be kept; word order may change. Plural forms use the key suffixes `_one` and
  `_other` (French treats 0 and 1 as singular).
- Preset task names should use the game's own terms, not a free translation.
- The build fails if `de.json` or `fr.json` miss a key, have an extra one, or differ in placeholders, and if code uses a
  key that `en.json` does not define.
- `/agenda keys` shows the translation keys instead of the texts in game, which helps to spot missing translations.
- A new language needs a `Language` entry and a mapping in `Localization/Loc.cs`, a `<language>.json` file and an
  entry in the language setting.
- Stored data never contains translated text; user-entered texts are never translated.
