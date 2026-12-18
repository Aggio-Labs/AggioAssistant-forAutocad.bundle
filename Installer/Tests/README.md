# Testing AggioAssistant in AutoCAD

A test bench that tries the plug-in in AutoCAD itself, with nobody at the keyboard, and writes a report that a person, or Claude, reads afterwards. It runs on a Windows computer with AutoCAD 2025, 2026 or 2027 and the bundle cloned in ApplicationPlugins ([README](../../README.md), *Run it from a git clone*).

```powershell
pwsh Installer/Tests/Run-AutoCADTests.ps1
```

It takes about two minutes, opens an AutoCAD of its own, closes it at the end without saving anything, and prints where the report is (`%LOCALAPPDATA%\AggioLabs\AssistantTests\<date>\summary.md`). Exit code 0 when nothing failed.

| Option | What it does |
|---|---|
| `-StaticOnly` | Only the checks of the files (no AutoCAD): what CI runs |
| `-NoAcad` | The files and accoreconsole, no AutoCAD window |
| `-WithClaude` | Also sends one short request to Claude (`Aga:Run`, Haiku), with your own Claude Code |
| `-KeepOpen` | Leaves AutoCAD open at the end, to look at it |
| `-Acad <path to acad.exe>` | The AutoCAD to use (default: the newest under `Program Files\Autodesk`) |
| `-Product ACA` | Starts a vertical (`acad.exe /product`) |
| `-Out <folder>` | Where the report goes |
| `-TimeoutMinutes 10` | When AutoCAD is stopped if it hangs (a picture of the screen is taken first) |

## The stages

1. **static**: the files of the bundle. Every file named by `PackageContents.xml` exists, each component has a SeriesMin and a SeriesMax, every button of `Ribbon.csv` runs a command the plug-in defines, each translation of the ribbon has every button, the Lisp files have their parentheses balanced.
2. **accoreconsole**: the Lisp side (`AggioAssistant.lsp`: Eval and Call) in the engine of AutoCAD, without a window (`Lisp/LispTests.lsp`). The palette, the ribbon and the tools need the window of AutoCAD: `accoreconsole` cannot load them.
3. **acad**: an AutoCAD started for the tests (`acad.exe /b`). The script loads `Lisp/LispTests.lsp` again, now with the plug-in (its Lisp functions, the former names kept, a test extension registered), then the test bench (`AutoCAD/`, built for the version of AutoCAD found) and its command `AgaTest-Run`, which:
   - checks the plug-in is loaded, from which folder, branch and commit, and that it gave its host to the core;
   - finds its tab on the ribbon, checks each button runs a command that exists, and takes a picture of the tab;
   - calls every tool **as Claude does** (`ToolCalls.Run` of the core, approvals included) and answers each card as a test user would: reads without a card, writes allowed and denied, one `U` undoes a change, 500 objects at most, 200 a page, the commands refused by `run_command`, `run_lisp` and *Allow Lisp*, a change refused while a command runs or once the drawing changed under its card, the selection, `capture_view`;
   - calls the tool of the test extension;
   - opens the palette and takes a picture of it.

Only the bench answers the cards, by putting its own user before the host of the plug-in for the time of the tests (`AutoCAD/TestUser.cs`). The bench is never part of the bundle: it is built in the report folder and loaded by `NETLOAD` in that AutoCAD only. Its objects are made on layers `AGATEST-*` in the new drawing AutoCAD opens, closed without saving. To load the test files, the scripts set `SECURELOAD` to 0 for the time of the load and put it back at once.

## What stays for a person

The bench says what works; it does not judge how it looks. A person still checks:

- the pictures in `screens\` marked **REVIEW** in the report: the tab of the ribbon (texts in the language of AutoCAD, icons), the palette (welcome, texts), what `capture_view` sends to the model;
- the cards themselves in the palette: their text, the objects highlighted, the buttons *Allow*, *Deny*, *Allow for this chat*: the bench answers the card in place of the palette;
- a real conversation with Claude in the palette (the bench sends at most one request, with `-WithClaude`), the Auto mode and *Auto with plan*, which the user turns on themselves;
- the windows (Settings, My Commands), the setup, an external agent connecting through the bridge (its card).

## Claude runs the tests

A Claude Code session on the computer with AutoCAD (Remote Control from the Claude app, or Claude Code in a terminal) can run the bench, read the report, fix the code, run it again, and push the branch, so a change is tried in AutoCAD without you. Start it in the clone of the bundle:

```
%APPDATA%\Autodesk\ApplicationPlugins\AggioAssistant-forAutocad.bundle
```

and ask, for example:

> Check out the branch `<branch>`, build the plug-in (`dotnet build Installer/Plugin -c Release`), run `pwsh Installer/Tests/Run-AutoCADTests.ps1`, and read `summary.md`. For each FAIL, find the cause in the code, fix it, build, and run the tests again, until nothing fails or a failure needs my decision. Look at the pictures marked REVIEW and tell me what looks wrong. Commit each fix on the branch following CLAUDE.md, push it, and give me the summary.

What the session needs: AutoCAD closed before each run (the plug-in DLLs are held while it runs, and the bench opens its own), the .NET 10 SDK (`winget install Microsoft.DotNet.SDK.10`) and PowerShell 7 (`winget install Microsoft.PowerShell`). If a run stops on a dialog of AutoCAD (licence, a security prompt), the report has a picture of the screen: answer the dialog once, by hand, and run it again.

## Adding a case

- A case of the plug-in in AutoCAD goes in `AutoCAD/Cases.cs`: `C.Case("tools.my_case", "What it checks", () => ...)` answers `""` when it passes, `"skip: why"`, `"review: what to look at"`, or the reason it failed. Call the tools with `Call(tool, json, "allow" | "deny")`, as Claude would.
- A case of the Lisp side goes in `Lisp/LispTests.lsp`: `(agt:case "lsp.my_case" '(lambda () ...))` answers nil when it passes.
- A check of the files goes in `Test-Static` of `Run-AutoCADTests.ps1`.
- A new tool of the plug-in gets its case in the same change.
