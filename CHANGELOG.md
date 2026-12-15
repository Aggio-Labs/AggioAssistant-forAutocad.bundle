# What's New

**English** · [Français](CHANGELOG.fr.md)

What each version of AggioAssistant for AutoCAD brings you. A version not released yet is under *Next*.

## Next

### New: work in AutoCAD from a project folder

Run Claude Code (with your own subscription) or Codex in your project folder, and it works in the drawings open in AutoCAD, with the files and the instructions of that folder. Type `Aga-Connect` to allow it and to set up the folder; AutoCAD asks you to accept each connection in the palette, and each change still gets its card. Off until you turn it on.

### Change: the commands are named Aga-*

Every command of AggioAssistant now starts with `Aga-`: `Aga-Assistant` opens the palette, `Aga-Settings`, `Aga-Info`, `Aga-Help`, `Aga-FixSelection`... They no longer share a prefix with the commands of AggioCad (`Agl-*`). The former names (`AGLBASSISTANT`...) are gone; the buttons of the ribbon are the same.

### New: Quick actions on the ribbon

Select objects and click one button: *Fix Selection*, *Describe*, *Fix Texts*, *Translate*, *Align*, *Dimension*, *Count Blocks*, *Clean Layers* or *Check Drawing* asks the Assistant for you, without typing the question. They are on the *Selection* and *Drawing* panels of the *AggioAssistant* tab.

### New: My Commands

Write your own requests once and run them in one click. *Edit* on the *My Commands* panel saves them under a name; choose one in the list beside it, then *Run* it on the selection, or from its arrow on the current space, the whole drawing or the project (the sheet set and the drawings open).

### New: Auto mode

Tired of clicking *Allow*? Choose *Auto* in the *Mode* list on top of the palette: the Assistant's changes go through without asking, each one written on the command line and still undone with one `U`. *Auto with Plan* shows you the whole plan first, on one card, then does it. AutoLISP is still asked unless you also turn on *Auto Lisp*. Choose the mode on top of the palette, or in the new *Settings* window (a button of the ribbon), which holds every setting of the Assistant.

### A tab of its own

AggioAssistant has its own **AggioAssistant** tab on the ribbon, as DynALisp has: *AggioAssistant* opens the palette, *Info* says which version you have and whether Claude Code is ready, *Help* opens the help. In a French AutoCAD, the tab is in French.

### New: the bubble diagram

*Bubble Diagram*, in the *Design* panel of the tab (or `Aga-Bubbles`), opens the bubble diagram of Aggio Labs in your browser: draw the programme of a building, its rooms and their links, and see the schematic plan of each floor on its lot.

The help is also on the web: [AggioAssistant for AutoCAD - User Guide](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/).

### Local models

Besides Claude, the palette offers models that run on your own computer, through Ollama (free, no account): **Qwen3 8B**, **Qwen3 14B** and **Llama 3.1 8B**. Nothing you type or the drawing holds leaves your computer. Choose one in the list at the top of the palette: it helps you install Ollama and download the model. Every change is still shown on a card first. See [Local Models](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/en/index.html#local-models) in the help.

## 1.0.0

### AggioAssistant, on its own

The Assistant that started in DynALisp is now a plug-in of its own, installed by its setup, with or without DynALisp. Ask Claude about AutoCAD, AutoLISP and your drawing in a palette: it reads the drawing, and changes it once you approve each change, undone with one `U`.

- Its panel is on the **Add-ins** tab: *AggioAssistant* opens the palette, *Help* its help, in English or French.
- `AGLBINFO` says whether a new version is out.
- Your last conversation in the Assistant of DynALisp is taken up: click *Resume last chat*.
- With DynALisp, the Assistant still knows its materials, assemblies and presets.
