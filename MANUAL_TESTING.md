# Manual test matrix

In-game checks for the due time, lead time and alarm features, to be run before a release. The pure logic is covered
by the unit tests (`dotnet test AlthyksAgendaAid.Tests`); this matrix covers what only the running game can show:
the status bar, sounds, login handling and the layout.

Each item reads `step → expected result`. Tick the box once it matches.

## Setup

- Load the **Debug** build as a dev plugin (see *Loading in-game* in the README).
- Open the Dalamud log with `/xllog` and filter for `Alarm`. Triggers and acknowledgements are logged as
  `Alarm triggered by N task(s): …` and `Alarm acknowledged.`
- Use two characters, A and B, for the per-character checks.
- Use `/agenda debugtime` to jump around: `+10m`, `-2h`, `+1d`, an absolute `2026-12-26 14:00`, and `off` to return to
  real time. Run `/agenda debugtime off` at the end of every section so that one test does not spill into the next.
- While the clock is shifted, the status bar tooltip shows a `[debugtime …]` note.
- One-time due times are in **local time**; repetition times (and thus lead times) are in **server time (ST)**.

## 1. One-time due times (local time)

- [ ] Create a task with the due date set to today and the time about 5 minutes ahead. → The editor shows separate
  date and time boxes, the label says "(local time)", and the task saves.
- [ ] Wait, or run `/agenda debugtime +6m`. → The task turns red with the "due" text, and the status bar due count goes
  up by 1 within about a second.
- [ ] Open an existing task that has a date-only due date. → The time box shows `00:00`, and the task behaves exactly as
  before.
- [ ] Enter an invalid date, then an invalid time. → A red hint appears, and Save stays blocked until both are valid.
- [ ] Copy a task with a due time and paste it into a new task. → The time survives. Then import an older export that
  has a date-only `due`. → It imports as `00:00`.
- [ ] Look at the task cards. → The dim "due … (local time)" line appears only when the time is not `00:00`.

## 2. Lead time for repeating tasks

- [ ] Create a daily task at 15:00 ST with "Mark as due before reset: 2 hours". Jump to just before 13:00 ST, then to
  13:00. → The task is not due before 13:00 and is due from 13:00; the overview text reads "… - due!".
- [ ] Set the task to In Progress inside the window. → It stays due.
- [ ] Mark it Done inside the window. → It is not due.
- [ ] Jump past 15:00 ST. → It resets to Open and is not due again until 13:00 the next day.
- [ ] Set a lead of a day or more on a daily task. → The red hint "as long as the repetition: always due" appears.
- [ ] Repeat the first four checks with minutes and days as the unit, and with a weekly task.
- [ ] Give the repeating task an end date and jump past it. → It is never due after the end date.

## 3. Alarm flag

- [ ] Open a plain task with no due date. → "Alarm when due" is greyed out, and the hover text explains why.
- [ ] Add a due date, or a lead time on a repeating task. → The checkbox becomes enabled.
- [ ] Tick it, untick the due date, save and reopen. → The alarm box is off, so there is no hidden alarm.
- [ ] Export a task with an alarm. → The export contains `alarm: true`. Import it. → The alarm is on.

## 4. Triggering and acknowledging

- [ ] Make a task with an alarm become due (see section 1). → The log shows one trigger line, the status bar entry
  flickers between normal and all red about every 0.6 s, and the sound plays once (see section 6).
- [ ] Wait. → The flicker continues, but the sound does not repeat.
- [ ] Click the status bar entry. → The flicker stops at once, the overview opens, and the log shows
  `Alarm acknowledged.`
- [ ] Make a second alarm task become due. → The alarm starts again, for that task only.
- [ ] Make an alarm task due and mark it Done while it flickers. → The flicker stops within about a second, without
  acknowledging.
- [ ] Re-open that task and make it due again. → A fresh trigger, even if it had been acknowledged before.
- [ ] Hide an alarm task for the current character (visibility off). → It does not trigger.
- [ ] Let a due task without the alarm flag become due. → Nothing flickers and nothing plays.
- [ ] Run the flicker with *Use colored details* both on and off. → The normal phase looks as before, and the red phase
  is all red.

## 5. Login, character switch, reload

- [ ] Make an alarm task due on character A and log out. Log in again. → Within about a second a trigger appears and
  the sound plays (the check resets on login).
- [ ] Switch to character B. → B gets its own trigger for shared repeating tasks. A one-time task owned by A does not
  alarm on B.
- [ ] Reload the plugin while an alarm is flickering. → No errors in the log, and the status bar entry looks normal
  afterwards.
- [ ] Run `/agenda debugsound 6` and unload the plugin within 1.5 seconds. → The sound does not play after the unload.

## 6. Sound settings (Settings → Alarms)

- [ ] Open the "Sound" box. → It lists Type 1 to Type 16. Select one and press the play icon. → It plays the selected
  type, matching `<se.N>` in chat, and the tooltip reads "Play the selected sound".
- [ ] With the sound checkbox off, press play. → It still plays. Then trigger an alarm. → The status bar flickers, but
  no sound plays.
- [ ] With the checkbox on, trigger an alarm. → One sound plays, of the selected type.
- [ ] Pick Type 3 on character A and Type 12 on character B, and relog between them. → Each keeps its own choice and
  its own on/off value.
- [ ] Use a character that has never touched the setting. → The sound is on and Type 6 is selected.
- [ ] Open the settings while logged out. → The sound controls are disabled, and the hint says to log in.

## 7. Languages

Switch between English, German and French under *Settings → Language* and check:

- [ ] The editor rows: due date and time, lead time, alarm checkbox and tooltips, and the lead hint. Use
  `/agenda keys` as a cross-check for missing texts.
- [ ] The settings box and the "Type N" names.
- [ ] The card texts "due …", "due … (local time)" and "… - due!".
- [ ] The import error for an invalid lead time, for example `"dueBefore": "5x"`.

## 8. Debug clock and saved data

- [ ] Run `/agenda debugtime +1d` and complete a repeating task. Then run `/agenda debugtime off`. → The task is not
  stuck as Done for a day: within about 10 seconds the completion time is set back, and it resets at its next real
  reset.
- [ ] Run `/agenda debugtime -2h`. → Due states recalculate and nothing breaks.
- [ ] Run `/agenda debugtime foo`. → An error message appears and the clock is unchanged.
- [ ] Run `/agenda debugtime` with no value. → It shows the current state in chat.

## 9. Layout and UI scale

- [ ] Check the editor rows (due date and time, lead time, alarm checkbox, end date) and the settings "Alarms" box at
  100 %, and at a larger and a smaller global font scale. → Nothing overlaps or is cut off, and the play icon is
  square next to the combo.
- [ ] Repeat with two or three Dalamud themes. → Colours and the red phase stay readable.
- [ ] Switch to compact mode. → Due and "due!" text still show correctly.

## 10. Regression and timing

- [ ] Mark tasks Open, In Progress and Done. → The status bar counts match the overview.
- [ ] Let a Done repeating task reach its reset time. → It resets, up to about 10 seconds late.
- [ ] Let an alarm become due just by the clock passing its time, with nothing else happening. → It triggers within
  about a minute. This is by design; any change to a task checks immediately.
- [ ] Leave the game running with several tasks for a while. → No errors in the log and no noticeable frame-time
  change.
