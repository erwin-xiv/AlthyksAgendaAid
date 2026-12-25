<p align="center">
  <img src="images/icon.png" alt="Althyk's Agenda Aid icon" width="128">
</p>

<h1 align="center">Althyk's Agenda Aid</h1>

<p align="center"><em>Keep your agenda in order.</em></p>

<p align="center">A Dalamud plugin for Final Fantasy XIV Online.</p>


## What it does

Althyk's Agenda Aid is an in-game to-do list for everything you have to remember in Eorzea: daily and weekly resets,
weekly rewards, event deadlines and your own errands. Repeating tasks reset on their schedule, so you can see at a
glance what is still open.

- **Presets** for common recurring activities (Duty Roulette bonuses, Jumbo Cactpot, Wondrous Tails, Custom Deliveries,
  Weekly Hunt targets, Fashion Report and more), using the official in-game terms.
- **Your own tasks** with title, description, due date and time (local time) and labels.
- **Flexible repetition**: daily, weekly, monthly or custom intervals, resetting at a time you choose (Server Time).
  Repeating tasks can be marked as due a set time (minutes, hours or days) before their next reset.
- **Alarms**: tasks can raise an alarm when they become due. The status bar entry flashes red, with an optional sound
  (chosen per character). See [Alarms](#alarms).
- **Task states** (open, in progress, done), plus filters by state, repetition and label.
- **Per-character tracking**: tasks can be hidden for characters where they don't apply.
- **Status bar entry** showing your open tasks at a glance.
- **Import and export** of tasks via the clipboard.
- **Two view modes**: a full view with filters and navigation, and a compact list to keep an eye on things while you play.


## Screenshots

| Full view | Compact mode |
| :---: | :---: |
| <img src="images/01-preview-fullview.png" alt="Full view with filters and navigation" width="420"> | <img src="images/02-preview-compact.png" alt="Compact mode" width="282"> |


## Commands

| Command | Description |
| --- | --- |
| `/agenda` | Toggle the main window |
| `/aaa` | Alias for `/agenda` |
| `/agenda config` | Toggle the settings window |
| `/agenda keys` | Debug: show translation keys instead of texts (toggle, not saved) |
| `/agenda debugtime <value>` | Testing aid: shift the plugin's clock to try out due dates, resets and alarms without waiting. `+90m`, `-2h` and `+1d` move it relative to now; `2026-12-26 14:00` sets it to a local date and time; `off` returns to real time; without a value it shows the current state. The shift is not saved, and the status bar tooltip shows a note while it is active. |
| `/agenda debugsound <1-16>` | Testing aid: play the sound of `<se.N>` in chat after 1.5 seconds. `/agenda debugsound raw <id>` plays an internal sound effect id instead. |


## Alarms

A task becomes **due** when
- its due date and time (in your local time) have been reached, or
- for a repeating task with a lead time set, the time is within that lead before its next reset.

Done tasks are never due. Completing a repeating task ends its due state until the next window begins: after a reset
the task is open again and becomes due once more at the start of its next lead time.

Tick **Alarm when due** in the task editor (it needs a due date or a lead time) to be alerted when such a task becomes
due:

- The status bar entry flickers between its normal look and all red.
- If *Settings → Alarms → Play a sound* is on, a sound plays once. The sound is one of the game's 16 interface sounds
  (the ones behind `<se.1>` to `<se.16>` in chat); the choice and the on/off setting are saved per character.
- Click the status bar entry to acknowledge the alarm. It stays quiet until another task becomes due.
- Alarms are checked right after you log in with a character, then about once a minute and whenever a task changes,
  so an alarm can be up to a minute late. Hidden tasks do not raise alarms.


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


### Running the tests

`dotnet test AlthyksAgendaAid.Tests` runs the unit tests for the pure logic (repetition and due calculation, alarm
tracking, task exchange format, settings).


### Manual testing

Due times, lead times and alarms depend on the running game (status bar, sounds, login handling, layout). Before a
release, go through the checklist in [MANUAL_TESTING.md](MANUAL_TESTING.md); the `/agenda debugtime` and
`/agenda debugsound` commands make this possible without waiting.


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
