# Developer docs

How AggioAssistant for AutoCAD is made: its files and how its code works. What it does and how to use it is in its help (`Contents/Help`, `Aga-Help` in AutoCAD). The rules every change follows are in [CLAUDE.md](../CLAUDE.md).

## Files

| Where | What |
|---|---|
| `Installer/Plugin` | The plug-in (`AggioLabs.Assistant.AutoCAD.dll`): the Lisp functions and commands (`Plugin.cs`), the tab in the language of AutoCAD (`Ribbon.cs`), the `IHost` and `IHostView` of AutoCAD (`AutoCadHost.cs`), its settings (`Settings.cs`), the palette (`Palette.cs`), the tools of the drawing (`Tools.cs` reads, `Writes.cs` changes, `View.cs` a picture of the view), the thread of AutoCAD (`Host.cs`), the calls to Lisp (`Lisp.cs`), the extensions (`Extensions.cs`), the help (`Help.cs`), the check for a new version (`Updates.cs`), the instructions of the Assistant (`Prompt.txt`, in the DLL) |
| [AggioLabs.Assistant.Core](https://www.nuget.org/packages/AggioLabs.Assistant.Core) | The core, a package of [AggioAssistant-Core](https://github.com/Aggio-Labs/AggioAssistant-Core): Claude Code (`Cli`), the conversation (`Chat`), the MCP server (`Server`), the approvals (`Approvals`), the view (`ChatView`), the contract (`IHost`, `IHostView`, `CoreHost`) |
| The root | The bundle, what is installed: `PackageContents.xml`, `Contents/Resources/AggioAssistant.lsp` (the Lisp side), `Contents/Help` (the help, English and French); built into it: `Contents/Win64/Net8` and `Net10` (the DLLs), `Contents/Resources/AggioAssistant.cuix` |
| `Installer/Ribbon/BuildRibbon.py` | Writes the CUIx from `Ribbon.csv`: the *AggioAssistant* tab, and its translations (`Ribbon.<code>.csv`) |
| `Installer` | `Build.ps1` builds the bundle and the setup, `Setup.iss` (Inno Setup 6) is the setup |
| `.github/workflows` | `ci.yml` builds the bundle and the setup on every push, `release.yml` publishes a release from a tag |

Data on the computer of the user: the working folder `%LOCALAPPDATA%\AggioLabs\Assistant\AutoCAD` (`Last.json`, the last conversation; `Instructions.txt`, written at each start), the conversations Claude Code keeps for it (`%USERPROFILE%\.claude\projects\*-AggioLabs-Assistant-AutoCAD`), the setting `AggioLabsAssistantLisp` (*Allow Lisp*) in the `FixedProfile\General` key of each AutoCAD.

## Loading

`PackageContents.xml` loads, in AutoCAD 2025 and later and its verticals: the DLL for .NET 8 (R25.0 to R25.1) or .NET 10 (R26.0), at startup; the Lisp side in each drawing; the CUIx. `Plugin.Initialize` gives the core its host (`CoreHost.Current = new AutoCadHost()`), takes once the settings and the last conversation of the Assistant of DynALisp (`Settings.Migrate`), keeps the `Dispatcher` of the main thread (`Host.Main`) and follows the selection of each drawing (`Selection.Watch`).

The CUIx is named after its menu group (`AggioAssistant.cuix` for `AGGIOASSISTANT`): AutoCAD did not load it from the bundle under another name. Its tab, *AggioAssistant* (`RBN_AGLB_TAB`), has `WorkspaceBehavior="MergeOrAddTab"`, so AutoCAD adds it to the workspaces of its main CUIx; its panels and buttons are the rows of `Installer/Ribbon/Ribbon.csv`. In an AutoCAD of another language, `Ribbon.cs` puts the texts of `Contents/Resources/AggioAssistant.Ribbon.<code>.csv` on it (found by UID, or by English text), when AutoCAD is idle with no command running. `BuildRibbon.py --addins` writes one panel on the Add-ins tab instead (alias `ID_ADDINSTAB`); with it, AutoCAD merges it into its own Add-ins tab. The menu group of the versions before 2026-12-03, `AGGIOLABSASSISTANT`, is unloaded when AutoCAD is first idle (`Ribbon.cs`), so its tab never shows beside the new one.

## The palette and Claude Code

`Aga-Assistant` (or `(Aga:Show docs)`) shows the palette: a `PaletteSet` holding the `ChatView` of the core. It looks for Claude Code (`Cli.Find`: the PATH, `%USERPROFILE%\.local\bin`, the Links folder of WinGet), its version and whether it is signed in (`claude auth status --json`). Until both are there it shows a banner: *Install Claude Code* runs the installer of Anthropic in a console, *Sign in* runs `claude auth login --claudeai`.

The first message starts one Claude Code for the conversation (`Chat` of the core): `claude -p --input-format stream-json --output-format stream-json`, isolated (`Cli.Isolated`: `--tools ""`, `--strict-mcp-config`, `--setting-sources project`, `--disable-slash-commands`, in the working folder, without the `CLAUDE_CODE_*` variables of a Claude app), with the instructions of the Assistant (`Prompt.txt`, then those of each extension) in `--append-system-prompt-file`. It also starts the MCP server and gives it by `--mcp-config`, its token in the variable `AGGIOLABS_ASSISTANT_TOKEN` of the process of Claude Code only, the tools that read in `--allowedTools`, and `--permission-prompt-tool mcp__aggiolabs-autocad__approve` for those that write. *Stop* ends the process, the next message resumes the session (`--resume`); *New chat* forgets it. At the end of each turn the conversation is written to `Last.json`, which *Resume last chat* takes up.

The user signs in to the official Claude Code with their own Claude account: the plug-in never reads, copies or sends its credentials, never calls the API with them, never runs it with `--bare`. When `ANTHROPIC_API_KEY` is set, Claude Code bills that key, and the palette says so.

## Other models

The list of models comes from `ModelCatalog` of the core: Claude Sonnet and Opus through Claude Code, and the local models of Ollama (Qwen3 8B, Qwen3 14B, Llama 3.1 8B) through `ApiChat`, which runs the loop of the agent itself: the conversation and the tools go to `http://localhost:11434/api/chat` (context of 16k, the thinking of Qwen3 off), each tool the model asks for runs through `ToolCalls.Run`, as for any MCP client. `capture_view` (`ToolSpec.Image`) is given only to a model that sees images. The banner of the palette offers *Install Ollama* (its page) or *Download model* (`ollama pull <model>` in a console).

GPT of OpenAI is prepared but hidden: it shows only when `AggioLabsAssistantPreview` is `1` (`(setenv "AggioLabsAssistantPreview" "1")`, then AutoCAD started again), with *OpenAI API key...* and *Allow pay-per-use billing* in the menu of the palette. The key is kept encrypted for the Windows user (DPAPI, `OpenAI.key` of the working folder) and GPT is refused while pay-per-use billing is off. The model chosen and that box are in `Preferences.json` of the working folder.

## The tools of the drawing

The MCP server of the core listens on `http://127.0.0.1:<free port>/mcp/`, a new token at each start (401 without it, 403 for a request from a web page). `Host.cs` runs each tool on the main thread of AutoCAD: a read in a transaction that changes nothing, at any time; a write in the command context (`ExecuteInCommandContextAsync`) between `_.UNDO _Begin` and `_End`, one U, refused while a command runs (`CMDACTIVE`) or when the active drawing is not the one approved.

| Tool | What it does |
|---|---|
| `drawing_info` | Name, units, current layer and layout, extents, objects of the current space by type |
| `get_selection` | The objects selected (kept for each drawing: the palette has the focus when Claude asks) |
| `list_objects` | The objects of a space, filtered by type, layer and window, 200 a page |
| `get_object` | 50 handles at most: properties, geometry, texts, attributes, hatches, extended data |
| `list_layers`, `list_blocks` | The layers; the blocks, their attributes and how many times each is inserted |
| `capture_view` | The view as a picture, with its centre and size in drawing units |
| `create_entities` | Lines, polylines, circles, arcs, points, texts, inserts, hatches |
| `modify_entities` | Layer, color, linetype, lineweight, move, rotate, scale, texts, attributes |
| `erase_entities` | Erases objects by handle |
| `set_layers` | Creates or changes layers, makes one current |
| `run_command` | One command and its answers; the commands that leave the drawing are refused (`Tools.Refused`), and so is an answer that names a file (`Tools.NamesFile`) |
| `run_lisp` | AutoLISP evaluated by `Aga:Eval` of the Lisp side, only while *Allow Lisp* is on |

A list gives 200 items a page at most, a write 500 objects at most; an item that fails stops the whole change.

## Approval

Before a tool that writes, Claude Code calls `approve`; another model, or another MCP client, gets the same card when the tool is called (`Approvals.Ensure` in `ToolCalls.Run`). `Approvals` of the core asks the host whether to refuse it before any card (`IHost.Refuse`: `run_lisp` while *Allow Lisp* is off), then for its card (`Tools.Summary`, or *Card* of an extension). `Palette.Ask` shows the card (the sentence, the drawing, the command line, the whole code of `run_lisp`; *Allow*, *Allow for this chat*, *Deny*) and highlights the objects it changes, 9 minutes at most. The tool then runs in that drawing only. *Allow for this chat* is never offered for `run_command` and `run_lisp`.

**Auto mode** (`QuickActions.cs`, class `Auto`; setting `AggioLabsAssistantAuto`: `1` Auto, `2` Auto with plan). `AutoCadHost.Ask` returns *allow* without a card when `Auto.Allows(tool)`, and writes the title of the card on the command line. With plan, `propose_plan` (a tool that writes nothing, `Writes` so it goes through `approve`) shows the steps on one card without *Allow for this chat*; once allowed, `Auto.Arm` lets the changes through until the turn ends (`Chat.TurnEnd`, hooked in `Palette.Show`, calls `Auto.Disarm`). Without a plan, each change has its card. `run_lisp` also needs `AggioLabsAssistantAutoLisp` and *Allow Lisp*. `drawing_info` gives Claude the mode (`auto_mode`), and `Palette.Refresh` shows it in the title of the palette, its mode bar and the Settings window.

**Settings** (`SettingsWindow.cs`): `Aga-Settings` shows every setting of the plug-in in one WPF window made in code (the mode, *Allow Lisp*, *Auto Lisp*), in French or English after the AutoCAD installed, in the colours of the palette (`Look.Apply`: the theme of the host, else the plain colours of the core). `ModeBar`, a line the plug-in puts on top of the `ChatView` in the `PaletteSet`, chooses the mode and opens the window.

## My Commands

The user's own requests are kept in `%APPDATA%\AggioLabs\Assistant\AutoCAD\MyCommands.json` (`MyCommands.cs`), written in `MyCommandsWindow` (`Aga-MyCommands`, *Edit* of the *My Commands* panel). The CUIx cannot hold a list that changes, so `MyRibbon.cs` adds to that panel, when AutoCAD is idle, a `RibbonCombo` of the commands (the current one) and a `RibbonSplitButton` *Run* (its icon embedded in the DLL) whose items send `Aga-RunSelection`, `Aga-RunSpace`, `Aga-RunDrawing` or `Aga-RunProject`; checked again every 2 s, since AutoCAD rebuilds the ribbon when the workspace changes. Each sends the request to the palette after a line that names its scope. `project_info`, a read tool, lists the drawings open and the sheet sets open in the Sheet Set Manager (its COM objects, late bound) with their sheets; the tools still reach the active drawing only.

## Quick actions

The buttons of the *Selection* and *Drawing* panels are commands of `QuickActions.cs` (`Aga-FixSelection`, `Aga-Describe`, `Aga-FixText`, `Aga-Translate`, `Aga-Align`, `Aga-Dimension`, `Aga-CountBlocks`, `Aga-CleanLayers`, `Aga-CheckDrawing`), each a question in English and French (`Ribbon.Language`). An action on the selection takes the PICKFIRST set, else asks for one, and keeps it with `Selection.Set` so `get_selection` gives it. `Palette.Send` sends the question with `ChatView.Ask` of the core (0.1.2 and later: at once, or once Claude Code is ready or the answer running ends); with an older core it fills the box of the palette and sends it by reflection. A new action is a row of `Actions`, a command, a row of `Ribbon.csv` and of each `Ribbon.<code>.csv`, and its icon.

## Extensions

A Lisp program adds its tools while it is loaded, announced in each drawing with `(Aga:Extension name fn tools prompt)`: `fn` the name of its function (made callable by `vl-acad-defun`), `tools` and `prompt` its answers to *Tools* and *Prompt* (left out, the plug-in asks `fn`). The plug-in calls `(fn op args)` through `(Aga:Call fn op text)` of the Lisp side, the arguments as the text of a Lisp expression (AutoLISP refuses a dotted pair inside the arguments of `Application.Invoke`):

| op | args | Answer |
|---|---|---|
| `"Tools"` | nil | `(("tools" tool ...))`, each `(("name" . n) ("description" . d) ("schema" . json) ("write" . T) ("activity" . a))` |
| `"Prompt"` | nil | `(("prompt" . text))` or `(("file" . path))`, added to the instructions |
| `"Card"` | `(tool input)` | `(("title" . sentence) ("handles" h ...) ("code" . text))` |
| `"Call"` | `(tool input)` | A list of pairs, read as a JSON object |

`(("error" . message))` is given to Claude as the error of the tool, or refuses the card. A tool of an extension follows the rules of every tool: a read is allowed, a write approved on a card and run in one undo group of the plug-in. DynALisp is the extension `dynalisp` (`Remote\Dyl-Assistant.lsp` of DynALisp).

## Lisp functions

- `(Aga:Show docs)`: shows the palette, `docs` the page of its *Open Docs* button (nil: the help).
- `(Aga:Run input system model schema timeout)`: one request without the palette (`claude -p --output-format json`, isolated, `--no-session-persistence`, `--json-schema` when a schema is given). `(T text)` or `(nil error)`. Check `(if Aga:Run ...)` first.
- `(Aga:Info)`: the state of the plug-in and of Claude Code, as `Aga-Info` says it.
- `(Aga:Extension name fn tools prompt)`: an extension, above.
- `(Aga:Selection)`: the handles of the objects selected in the active drawing.
- `Dyl:AssistantShow`, `Dyl:ClaudeRun`, `Dyl:ClaudeInfo`: the names of DynALisp before, kept for one version.

## Commands

**External agents** (`Agents.cs`): while *Allow external agents* is on (`Preferences.ExternalAgents` of the core), the plug-in starts the named pipe of the core (`Pipe.Start`, at startup and when the setting is turned on; `Pipe.Stop` when it is turned off and when AutoCAD closes). An agent reaches it through the bridge, `Contents/Win64/Bridge/AggioLabs.Assistant.Bridge.exe autocad`, copied from the package by the target `CopyBridge` of the project (`$(PkgAggioLabs_Assistant_Core)/tools/bridge`, built once for .NET 8 and later). The card of its connection (tool `connect`) goes to the palette whatever the mode, the palette shown for it (`AutoCadHost.Ask`). `Aga-Connect` turns the setting on, writes `.mcp.json` (`mcpServers.aggioassistant-autocad`, `type` `stdio`, the bridge and `["autocad"]`, the other servers kept), copies `claude mcp add ...`, lists the agents (`Clients.List`) and disconnects one (`Clients.Disconnect`). `Aga-Info` says whether they are on and who is connected.

`Aga-Assistant` shows the palette, `Aga-Info` the state of the plug-in and whether a new version is out (`Updates.cs`: the latest release of this repository on GitHub, asked only then), `Aga-Help` the help in the language of AutoCAD (`Help.cs`, `LOCALE`). `Aga-Bubbles` opens the bubble diagram (`Bubbles.cs`), a web tool of its own in `Aggio-Labs/AggioBubbles`, published at its GitHub Pages address: the plug-in only opens its page in the default browser.

## Setup, release and uninstall

`Installer/Build.ps1` builds the DLLs and the CUIx into the bundle, checks it is whole, then the setup (`Releases\AggioAssistant-forAutocad-Setup-<version>.exe`): for the current user, into `%APPDATA%\Autodesk\ApplicationPlugins\AggioAssistant-forAutocad.bundle` (the folder of the versions before, `AggioLabs.Assistant.AutoCAD.bundle`, removed; refused if it is a git clone), AutoCAD 2025 or later required, AutoCAD waited for. Its uninstall removes the bundle, the working folder, the conversations Claude Code kept for it and the `AggioLabsAssistant*` settings of every AutoCAD; Claude Code and its sign-in stay.

A release: raise `AppVersion` in `PackageContents.xml` with its section of `CHANGELOG.md` and `CHANGELOG.fr.md`, merge, then push the tag `v<version>`: `release.yml` builds the setup and publishes the release with it and What's New.

## Limits

- The palette is built in code and in English.
- A command of `run_command` that does not get all its answers stays active for the user to finish.
- `capture_view` shows the view as `CapturePreviewImage` renders it.
- Claude Code installed with npm (`claude.cmd`) is not found: the native installer or WinGet is needed.
- The plug-in may load after the first drawing opened: an extension announces itself again in the next drawing, or from its own command.
