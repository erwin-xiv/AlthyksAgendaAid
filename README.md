# Althyk's Agenda Aid

A Dalamud plugin for Final Fantasy XIV Online.

⚠️ ***This plugin is in early development and may be unstable. Use at your own risk.*** ⚠️


## Commands

| Command | Description |
| --- | --- |
| `/agenda` | Toggle the main window |
| `/aaa` | Alias for `/agenda` |
| `/agenda config` | Toggle the settings window |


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
