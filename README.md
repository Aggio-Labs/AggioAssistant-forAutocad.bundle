# Aggio Assistant for AutoCAD

**English** · [Français](README.fr.md)

An AutoCAD palette that chats with **Claude** about the open drawing: Claude reads the drawing, suggests changes, and each change is applied only once the user approves it.

> **Status: under construction.** The Assistant is being moved out of [DynALisp](https://github.com/samagior/DynALisp), where it started. This repository fills up step by step as the migration plan goes.

## What it does

- **A chat palette** docked in AutoCAD, with *Resume last chat*.
- **Free reads** of the drawing: drawing information, the list and details of objects (with the extended data of every application), the selection.
- **Approved writes**: every change goes through an approval card in the palette and is undone with a single `U`. No write while a command is running.
- **Optional AutoLISP**: the `run_lisp` tool waits for the *Allow Lisp* setting, off on installation, in the palette menu.
- **A single request** in Lisp (`AggioLabs:Run`), used by other programs such as DynALisp's Text Fix.
- **Extensions**: a Lisp or .NET program registers with `(AggioLabs:Extension ...)` and adds its tools and instructions to the conversation. [DynALisp](https://github.com/samagior/DynALisp) is the first extension (materials, assemblies, presets, Quick Draw).

## Requirements

- AutoCAD 2025 or later (and its verticals, such as AutoCAD Architecture), on Windows.
- [Claude Code](https://claude.com/claude-code), installed and signed in with the user's own Claude account. The plug-in can install it for the user; it never uses an API key.

## Privacy and security

- Claude Code runs isolated: without its tools, and without the user's settings or MCP servers. It reaches the drawing only through the plug-in's MCP server, on `127.0.0.1`, with a token of its own for each session.
- Nothing in the drawing is changed without the user's approval.
- What the user writes and what Claude reads from the drawing are sent to Claude by Claude Code, under the user's account and terms.

## Commands

| Command | Role |
|---|---|
| `AGLBASSISTANT` | Opens the palette |
| `AGLBINFO` | Shows the state of the plug-in and of Claude Code |

The `AGLB` prefix is provisional until it is registered with Autodesk.

## AutoCAD versions

| AutoCAD | .NET | Component |
|---|---|---|
| 2025, 2026 | .NET 8 | `Win64/Net8` |
| 2027 | .NET 10 | `Win64/Net10` |

## Install

The plug-in is installed by its setup (`AggioLabs.Assistant.AutoCAD.bundle` in `%APPDATA%\Autodesk\ApplicationPlugins`, for the current user), later through the Autodesk App Store. The DLLs are not committed to this repository: they are built by CI.

## Build

The plug-in is built on the [`AggioLabs.Assistant.Core`](https://www.nuget.org/packages/AggioLabs.Assistant.Core) package, for .NET 8 and .NET 10, with the .NET 10 SDK (on Linux or macOS too), and its ribbon panel with Python 3:

```
dotnet build -c Release
python Installer/Ribbon/BuildRibbon.py
```

Both write into the bundle (the root of the repository: `PackageContents.xml` and `Contents`): copy it to `%APPDATA%\Autodesk\ApplicationPlugins\AggioLabs.Assistant.AutoCAD.bundle` to try it. Each run of CI keeps the bundle as an artifact. The conventions of the repository are in [CLAUDE.md](CLAUDE.md), how the code works in [DevDocs/Developer.md](DevDocs/Developer.md), what each version brings in [What's New](CHANGELOG.md). `pwsh Installer/Build.ps1` builds the setup as well (Inno Setup 6).

## The Aggio Assistant family

| Repository | Role |
|---|---|
| [AggioAssistant-Core](https://github.com/Aggio-Labs/AggioAssistant-Core) | The shared core, independent of any Autodesk software |
| [AggioAssistant-forAutocad](https://github.com/Aggio-Labs/AggioAssistant-forAutocad) | The AutoCAD plug-in |
| [AggioAssistant-forRevit.bundle](https://github.com/Aggio-Labs/AggioAssistant-forRevit.bundle) | The Revit plug-in (later) |
| [AggioAssistant-Connector](https://github.com/Aggio-Labs/AggioAssistant-Connector) | The Claude directory plugin |

## License

Copyright © 2026 Aggio Labs. Released under the GNU General Public License, version 3 ([GPL v3](LICENSE)): anyone may use, modify and redistribute this code, provided that any distributed version stays under GPL v3 with its source code.

