# AggioAssistant for AutoCAD - source

**English** · [Français](README.fr.md)

The source of **AggioAssistant for AutoCAD**, an AutoCAD palette that chats with **Claude** about the open drawing: Claude reads the drawing, suggests changes, and each change is applied only once the user approves it. This page is for **programmers and testers**: how the plug-in is made, how to run it from a git clone, build it and contribute.

To install AggioAssistant and use it, go to **[AggioAssistant-forAutocad](https://github.com/Aggio-Labs/AggioAssistant-forAutocad)** (the setup and the releases) and the **[User Guide](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/)**.

## The repositories

As [DynALisp](https://github.com/samagior/DynALisp.bundle), the plug-in is split in three:

| Repository | What it holds |
|---|---|
| **AggioAssistant-forAutocad.bundle** (this one) | The source, and the plug-in itself: the repository **is** the bundle, cloned as it is into the plug-ins folder of AutoCAD |
| [AggioAssistant-forAutocad](https://github.com/Aggio-Labs/AggioAssistant-forAutocad) | For the users: install, update, uninstall, and the releases (the setup) |
| [AggioAssistant-forAutocad.docs](https://github.com/Aggio-Labs/AggioAssistant-forAutocad.docs) | The docs website, generated from this repository: [User Guide](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/) and [Developer docs](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/dev/) |

## Run it from a git clone

1. Close AutoCAD. If AggioAssistant was installed by its setup, uninstall it first (Windows **Settings > Apps**): the setup never installs over a clone, and a clone never goes over a setup.
2. Clone the repository into the plug-ins folder of AutoCAD, under the name of the repository:

   ```powershell
   git clone https://github.com/Aggio-Labs/AggioAssistant-forAutocad.bundle.git "$env:APPDATA\Autodesk\ApplicationPlugins\AggioAssistant-forAutocad.bundle"
   ```

3. Start AutoCAD and accept the security prompt if it asks to load AggioAssistant. The **AggioAssistant** tab is on the ribbon.

**Updates:** close AutoCAD (it keeps the DLLs open), `git pull`, start AutoCAD again. To try a work branch: `git checkout <branch>`, then `git pull`. The DLLs and the CUIx are committed, so a clone runs without building anything; `AGLBINFO` says the plug-in is a clone and looks for no release.

## What it does

- **A chat palette** docked in AutoCAD, with *Resume last chat*.
- **Free reads** of the drawing: drawing information, the list and details of objects (with the extended data of every application), the selection.
- **Approved writes**: every change goes through an approval card in the palette and is undone with a single `U`. No write while a command is running.
- **Quick actions**: ribbon buttons that ask the Assistant a question that comes back often about the selection or the drawing (fix, describe, correct or translate texts, align, dimension, count blocks, clean layers, check the drawing).
- **My Commands**: the user writes and saves their own requests, picks one in a list of the ribbon and runs it on the selection, the current space, the drawing or the project (sheet set and open drawings, read by `project_info`).
- **Auto mode**, opt-in: the changes and AutoCAD commands go through without a card, each one said on the command line and undone by one `U`; *Auto with plan* asks the plan of the request first, on one card. AutoLISP stays asked unless *Auto Lisp* is on too.
- **Optional AutoLISP**: the `run_lisp` tool waits for the *Allow Lisp* setting, off on installation, in the palette menu.
- **A single request** in Lisp (`Agl:Run`), used by other programs such as DynALisp's Text Fix.
- **Extensions**: a Lisp or .NET program registers with `(Agl:Extension ...)` and adds its tools and instructions to the conversation. [DynALisp](https://github.com/samagior/DynALisp) is the first extension (materials, assemblies, presets, Quick Draw).

Claude Code runs isolated, signed in with the user's own Claude account, never with an API key; it reaches the drawing only through the plug-in's MCP server on `127.0.0.1`, with a token of its own for each session. Nothing in the drawing is changed without the user's approval.

## Commands

| Command | Role |
|---|---|
| `AGLBASSISTANT` | Opens the palette |
| `AGLBAUTO` | Turns the Auto mode on or off |
| `AGLBAUTOPLAN` | Turns the Auto mode with plan on or off |
| `AGLBFIXSELECTION` | Asks to fix the drafting errors of the selection |
| `AGLBDESCRIBE` | Asks what the selected objects are |
| `AGLBFIXTEXT` | Asks to correct the spelling of the selected texts |
| `AGLBTRANSLATE` | Asks to translate the selected texts between English and French |
| `AGLBALIGN` | Asks to straighten and line up the selection |
| `AGLBDIMENSION` | Asks to dimension the selection |
| `AGLBCOUNTBLOCKS` | Asks to count the blocks of the selection or of the drawing |
| `AGLBCLEANLAYERS` | Asks to clean up the layers |
| `AGLBCHECKDRAWING` | Asks to check the drawing for common problems |
| `AGLBSETTINGS` | Shows every setting of the Assistant in one window |
| `AGLBMYCOMMANDS` | Writes, saves and runs your own requests |
| `AGLBINFO` | Shows the state of the plug-in and of Claude Code |
| `AGLBBUBBLES` | Opens the bubble diagram of Aggio Labs in the browser |
| `AGLBHELP` | Opens the help |

The `AGLB` prefix is provisional until it is registered with Autodesk.

## Layout

| Where | What |
|---|---|
| `PackageContents.xml`, `Contents` | The bundle, as AutoCAD loads it: the DLLs (`Contents/Win64/Net8` for AutoCAD 2025 and 2026, `Net10` for 2027), the Lisp side, the CUIx of the tab and its translations, the help |
| `Installer/Plugin` | The plug-in (C#), on the [`AggioLabs.Assistant.Core`](https://www.nuget.org/packages/AggioLabs.Assistant.Core) package of [AggioAssistant-Core](https://github.com/Aggio-Labs/AggioAssistant-Core) |
| `Installer/Ribbon` | The tab of the ribbon: `Ribbon.csv`, its icons and translations, `BuildRibbon.py` |
| `Installer/Docs` | `BuildSite.py`, the docs website |
| `Installer/Build.ps1`, `Setup.iss` | The setup (Inno Setup 6) |
| `Installer/Tests` | The test bench: tries the plug-in in AutoCAD with nobody at the keyboard (`Run-AutoCADTests.ps1`, [its README](Installer/Tests/README.md)) |
| `DevDocs` | The Developer docs |

## Build

With the .NET 10 SDK (on Linux or macOS too) and Python 3:

```
dotnet build Installer/Plugin -c Release
python Installer/Ribbon/BuildRibbon.py
```

Both write into the bundle; commit what they changed with the change of the code. On a work branch, CI builds them again on Windows and commits what changed: pull before pushing again. `pwsh Installer/Build.ps1` builds the setup as well. Pushing a tag `v<version>` publishes the setup to the releases of [AggioAssistant-forAutocad](https://github.com/Aggio-Labs/AggioAssistant-forAutocad/releases); a push to `main` that changes the docs publishes the website.

The conventions of the repository are in [CLAUDE.md](CLAUDE.md), how the code works in [DevDocs/Developer.md](DevDocs/Developer.md), what each version brings in [What's New](CHANGELOG.md).

## The AggioAssistant family

| Repository | Role |
|---|---|
| [AggioAssistant-Core](https://github.com/Aggio-Labs/AggioAssistant-Core) | The shared core, independent of any Autodesk software |
| [AggioAssistant-forAutocad.bundle](https://github.com/Aggio-Labs/AggioAssistant-forAutocad.bundle) | The AutoCAD plug-in (this repository) |
| [AggioAssistant-forRevit.bundle](https://github.com/Aggio-Labs/AggioAssistant-forRevit.bundle) | The Revit plug-in (later) |
| [AggioAssistant-Connector](https://github.com/Aggio-Labs/AggioAssistant-Connector) | The Claude directory plugin |

## License

Copyright © 2026 Aggio Labs. Released under the GNU General Public License, version 3 ([GPL v3](LICENSE)): anyone may use, modify and redistribute this code, provided that any distributed version stays under GPL v3 with its source code.
