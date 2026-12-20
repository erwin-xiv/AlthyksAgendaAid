# Althyk's Agenda Aid

A Dalamud plugin for Final Fantasy XIV Online.

## Commands

| Command | Description |
| --- | --- |
| `/agenda` | Toggle the main window |
| `/aaa` | Alias for `/agenda` |
| `/agenda config` | Toggle the settings window |

## Building

Requirements:

- XIVLauncher with Dalamud installed, and the game launched at least once (provides the Dalamud dev assemblies in `%APPDATA%\XIVLauncher\addon\Hooks\dev`)
- .NET 10 SDK or newer (Visual Studio 2022 17.14+ / Visual Studio 2026)

Open `AlthyksAgendaAid.sln` in Visual Studio and build (`Debug|x64` or `Release|x64`), or run `dotnet build`.

The output lands in `AlthyksAgendaAid\bin\x64\<Configuration>\`.

## Loading in-game

1. `/xlsettings` → *Experimental* → *Dev Plugin Locations*: add the full path to `AlthyksAgendaAid\bin\x64\Debug\AlthyksAgendaAid.dll`, save.
2. `/xlplugins` → *Dev Tools* → *Installed Dev Plugins* → enable **Althyk's Agenda Aid**.
