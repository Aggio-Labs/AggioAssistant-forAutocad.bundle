# What's New

**English** · [Français](CHANGELOG.fr.md)

What each version of Aggio Assistant for AutoCAD brings you. A version not released yet is under *Next*.

## Next

### A tab of its own

Aggio Assistant has its own **Aggio Assistant** tab on the ribbon, as DynALisp has: *Aggio Assistant* opens the palette, *Info* says which version you have and whether Claude Code is ready, *Help* opens the help. In a French AutoCAD, the tab is in French.

The help is also on the web: [Aggio Assistant for AutoCAD - User Guide](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/).

### Local models

Besides Claude, the palette offers models that run on your own computer, through Ollama (free, no account): **Qwen3 8B**, **Qwen3 14B** and **Llama 3.1 8B**. Nothing you type or the drawing holds leaves your computer. Choose one in the list at the top of the palette: it helps you install Ollama and download the model. Every change is still shown on a card first. See [Local Models](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/en/index.html#local-models) in the help.

## 1.0.0

### Aggio Assistant, on its own

The Assistant that started in DynALisp is now a plug-in of its own, installed by its setup, with or without DynALisp. Ask Claude about AutoCAD, AutoLISP and your drawing in a palette: it reads the drawing, and changes it once you approve each change, undone with one `U`.

- Its panel is on the **Add-ins** tab: *Aggio Assistant* opens the palette, *Help* its help, in English or French.
- `AGLBINFO` says whether a new version is out.
- Your last conversation in the Assistant of DynALisp is taken up: click *Resume last chat*.
- With DynALisp, the Assistant still knows its materials, assemblies and presets.
