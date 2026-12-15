// Plugin.cs - AggioLabs.Assistant.AutoCAD: the Lisp functions of the Assistant
// Copyright (C) 2026  Samuel Martineau
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.
//
// The Lisp functions of the Assistant (Aga:, the prefix of AggioAssistant):
// (Aga:Show docs)             shows the Assistant palette: docs, what its Open Docs
//                                   button opens (nil: the docs of the Assistant). T, or nil
//                                   when it could not be shown.
// (Aga:Run input system model schema timeout)
//                                   one request, without the palette: input, the text sent;
//                                   system, the instructions (a text, or nil); model
//                                   ("haiku", "sonnet"...); schema, a JSON Schema the answer
//                                   follows (a text, or nil); timeout in seconds (nil: 120).
//                                   (T text) or (nil error): the text of the answer, or the
//                                   JSON of the answer that follows the schema.
// (Aga:Info)                  what the Diagnostics report: (("path" . p) ("version" . v)
//                                   ("loggedIn" . "1"|"0") ("authMethod" . m) ("apiKey" .
//                                   "1"|"0") ("server" . port) ("lisp" . "1"|"0")
//                                   ("extensions" . "dynalisp,...") ("plugin" . version)), only
//                                   path, apiKey, server, lisp, extensions and plugin when
//                                   Claude Code is not found; server, the port of the server of
//                                   the tools, empty until the palette starts a conversation.
// (Aga:Extension name fn tools prompt)
//                                   a program adds its tools to the Assistant (Extensions.cs):
//                                   T, or nil when it did not answer.
// (Aga:Selection)             the handles of the objects selected in the active drawing,
//                                   as the Assistant keeps them (the palette has the focus when
//                                   a tool asks), nil when none.
//
// The names of DynALisp before (Dyl:AssistantShow docs prompt), (Dyl:ClaudeRun ...) and
// (Dyl:ClaudeInfo), and the names AggioLabs:Show, Run, Info, Extension and Selection (before 2026-12-03) and
// Agl:Show... (before 2026-12-12), are kept for one version, for an older DynALisp or AggioCad.
//
// The commands: Aga-Assistant shows the palette, Aga-Info says on the command line what
// Aga:Info gives and whether a new version is out (Updates.cs), Aga-Help opens the
// help (Help.cs), Aga-Bubbles opens the bubble diagram, a web tool of its own (Bubbles.cs).
// Aga is the prefix of the commands of the plugin, to register with Autodesk.
//
// The Lisp checks (if Aga:Run ...) first: the plugin loads in AutoCAD 2025 and later.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using AggioLabs.Assistant.Core;

[assembly: ExtensionApplication(typeof(AggioLabs.Assistant.AutoCAD.Plugin))]
[assembly: CommandClass(typeof(AggioLabs.Assistant.AutoCAD.Bridge))]

namespace AggioLabs.Assistant.AutoCAD
{
    public class Plugin : IExtensionApplication
    {
        // Loaded on the main thread of AutoCAD: its Dispatcher runs the work of the tools
        // (Host.cs), and the selection of each drawing is kept as it changes (Tools.cs).
        public void Initialize()
        {
            CoreHost.Current = new AutoCadHost();
            ModelCatalog.ShowPreview = Settings.ShowPreview;
            Settings.Migrate();
            Host.Main = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            try { Selection.Watch(); } catch { }
            Ribbon.Start();
            MyRibbon.Start();
            Agents.Start();
        }

        // AutoCAD closes: Claude Code and the server with it.
        public void Terminate()
        {
            Palette.Close();
            Agents.Stop();
            Server.Stop();
        }
    }

    public class Bridge
    {
        [CommandMethod("Aga-Assistant")]
        public void ShowCommand()
        {
            try { Palette.Show(null); }
            catch (System.Exception e) { Say("\n--> Unable to show the Assistant: " + e.Message); }
        }

        [CommandMethod("Aga-Info")]
        public void InfoCommand()
        {
            var i = InfoPairs().ToDictionary(kv => kv.Key, kv => kv.Value);
            string V(string k) => i.TryGetValue(k, out var v) ? v : "";
            Say("\nAssistant " + V("plugin")
                + "\n  Claude Code: " + (V("path") == "" ? "not installed (Aga-Assistant installs it)" : V("path") + " " + V("version")
                    + (V("loggedIn") == "1" ? ", signed in (" + V("authMethod") + ")" : V("loggedIn") == "0" ? ", not signed in" : ""))
                + (V("apiKey") == "1" ? "\n  ANTHROPIC_API_KEY is set: Claude Code bills that key, not the subscription" : "")
                + "\n  Allow Lisp: " + (V("lisp") == "1" ? "on" : "off")
                + "\n  Extensions: " + (V("extensions") == "" ? "none" : V("extensions"))
                + "\n  Server: " + (V("server") == "" ? "not started" : "127.0.0.1:" + V("server"))
                + "\n  External agents: " + Agents.Line()
                + "\n  Update: " + Updates.Line(typeof(Plugin).Assembly.GetName().Version) + "\n");
        }

        [CommandMethod("Aga-Help")]
        public void HelpCommand()
        {
            try { Help.Open(); }
            catch (System.Exception e) { Say("\n--> Unable to open the help: " + e.Message); }
        }

        [CommandMethod("Aga-Bubbles")]
        public void BubblesCommand()
        {
            try { Bubbles.Open(); }
            catch (System.Exception e) { Say("\n--> Unable to open the bubble diagram: " + e.Message); }
        }

        [LispFunction("Aga:Show")]
        public object Show(ResultBuffer args)
        {
            try
            {
                var a = Read(args);
                Palette.Show(Arg(a, 0));
                return true;
            }
            catch (System.Exception e)
            {
                Say("\n--> Unable to show the Assistant: " + e.Message);
                return null;
            }
        }

        // The name of DynALisp before: (Dyl:AssistantShow docs prompt), prompt no longer read
        // (the instructions of DynALisp come with its extension).
        [LispFunction("Dyl:AssistantShow")]
        public object AssistantShow(ResultBuffer args)
        {
            try
            {
                var a = Read(args);
                Palette.Show(Arg(a, 0));
                return true;
            }
            catch (System.Exception e)
            {
                Say("\n--> Unable to show the Assistant: " + e.Message);
                return null;
            }
        }

        [LispFunction("Dyl:ClaudeRun")]
        public object ClaudeRun(ResultBuffer args) => Run(args);

        [LispFunction("Aga:Run")]
        public object Run(ResultBuffer args)
        {
            string tmp = null;
            try
            {
                var a = Read(args);
                string input = Arg(a, 0), system = Arg(a, 1), model = Arg(a, 2), schema = Arg(a, 3);
                int timeout = 120;
                if (a.Count > 4 && a[4] != null)
                    timeout = Math.Max(5, (int)Convert.ToDouble(a[4], CultureInfo.InvariantCulture));
                if (string.IsNullOrEmpty(input)) return Answer(false, "Nothing to send.");
                var exe = Cli.Find();
                if (exe == null) return Answer(false, "Claude Code is not installed: open the Assistant (Aga-Assistant) to install it.");
                var cmd = new List<string> { "-p", "--output-format", "json", "--model", string.IsNullOrEmpty(model) ? "haiku" : model };
                cmd.AddRange(Cli.Isolated);
                cmd.Add("--no-session-persistence");
                if (!string.IsNullOrEmpty(system))
                {
                    tmp = Path.Combine(Cli.Workspace(), "System-" + Guid.NewGuid().ToString("N") + ".txt");
                    File.WriteAllText(tmp, system, new System.Text.UTF8Encoding(false));
                    cmd.Add("--system-prompt-file");
                    cmd.Add(tmp);
                }
                if (!string.IsNullOrEmpty(schema)) { cmd.Add("--json-schema"); cmd.Add(schema); }
                var o = Cli.Run(exe, cmd, input, timeout * 1000);
                if (o.TimedOut) return Answer(false, "Claude Code did not answer in " + timeout + " s.");
                var r = JsonText.TryParse(o.Out.Trim());
                if (r == null)
                {
                    var err = (o.Err.Trim() != "" ? o.Err : o.Out).Trim();
                    return Answer(false, err == "" ? "Claude Code returned nothing (exit code " + o.Exit + ")." : err);
                }
                if (JsonText.Get(r, "is_error") is bool bad && bad)
                    return Answer(false, JsonText.Text(r, "result") ?? JsonText.Text(r, "subtype") ?? "Claude Code returned an error.");
                if (!string.IsNullOrEmpty(schema))
                {
                    var so = JsonText.Get(r, "structured_output");
                    if (so != null) return Answer(true, JsonText.Write(so));
                }
                return Answer(true, JsonText.Text(r, "result") ?? "");
            }
            catch (System.Exception e)
            {
                return Answer(false, e.Message);
            }
            finally
            {
                if (tmp != null) try { File.Delete(tmp); } catch { }
            }
        }

        [LispFunction("Dyl:ClaudeInfo")]
        public object ClaudeInfo(ResultBuffer args) => Info(args);

        // The names before Aga: (Agl: until 2026-12-12, AggioLabs: until 2026-12-03), kept for one
        // version, for a program that calls them (AggioCad calls AggioLabs:Extension):
        [LispFunction("Agl:Show")]
        public object AglShow(ResultBuffer args) => Show(args);
        [LispFunction("Agl:Run")]
        public object AglRun(ResultBuffer args) => Run(args);
        [LispFunction("Agl:Info")]
        public object AglInfo(ResultBuffer args) => Info(args);
        [LispFunction("Agl:Extension")]
        public object AglExtension(ResultBuffer args) => Extension(args);
        [LispFunction("Agl:Selection")]
        public object AglSelection(ResultBuffer args) => SelectionOf(args);
        [LispFunction("AggioLabs:Show")]
        public object OldShow(ResultBuffer args) => Show(args);
        [LispFunction("AggioLabs:Run")]
        public object OldRun(ResultBuffer args) => Run(args);
        [LispFunction("AggioLabs:Info")]
        public object OldInfo(ResultBuffer args) => Info(args);
        [LispFunction("AggioLabs:Extension")]
        public object OldExtension(ResultBuffer args) => Extension(args);
        [LispFunction("AggioLabs:Selection")]
        public object OldSelection(ResultBuffer args) => SelectionOf(args);

        [LispFunction("Aga:Info")]
        public object Info(ResultBuffer args)
        {
            var rb = new ResultBuffer();
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            foreach (var kv in InfoPairs())
            {
                rb.Add(new TypedValue((int)LispDataType.ListBegin));
                rb.Add(new TypedValue((int)LispDataType.Text, kv.Key));
                rb.Add(new TypedValue((int)LispDataType.Text, kv.Value));
                rb.Add(new TypedValue((int)LispDataType.DottedPair));
            }
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return rb;
        }

        [LispFunction("Aga:Extension")]
        public object Extension(ResultBuffer args)
        {
            try
            {
                return Extensions.Register(Lisp.Args(args)) ? (object)true : null;
            }
            catch (System.Exception e)
            {
                Say("\n--> The Assistant could not add the tools of " + (args == null ? "an extension" : Convert.ToString(Read(args).FirstOrDefault(), CultureInfo.InvariantCulture)) + ": " + e.Message);
                return null;
            }
        }

        [LispFunction("Aga:Selection")]
        public object SelectionOf(ResultBuffer args)
        {
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            var ids = doc == null ? null : Selection.Of(doc);
            if (ids == null || ids.Length == 0) return null;
            var rb = new ResultBuffer();
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            foreach (var id in ids)
                if (!id.IsErased && id.Database == doc.Database) rb.Add(new TypedValue((int)LispDataType.Text, id.Handle.ToString()));
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return rb;
        }

        static List<KeyValuePair<string, string>> InfoPairs()
        {
            var pairs = new List<KeyValuePair<string, string>>();
            var exe = Cli.Find();
            pairs.Add(new KeyValuePair<string, string>("path", exe ?? ""));
            if (exe != null)
            {
                pairs.Add(new KeyValuePair<string, string>("version", Cli.Version(exe) ?? ""));
                var st = Cli.AuthStatus(exe);
                if (st != null)
                {
                    pairs.Add(new KeyValuePair<string, string>("loggedIn", JsonText.Get(st, "loggedIn") is bool b && b ? "1" : "0"));
                    pairs.Add(new KeyValuePair<string, string>("authMethod", JsonText.Text(st, "authMethod") ?? ""));
                }
            }
            pairs.Add(new KeyValuePair<string, string>("apiKey", Cli.ApiKeySet() ? "1" : "0"));
            pairs.Add(new KeyValuePair<string, string>("server", Server.Running ? Server.Port.ToString(CultureInfo.InvariantCulture) : ""));
            pairs.Add(new KeyValuePair<string, string>("lisp", Settings.AllowLisp ? "1" : "0"));
            pairs.Add(new KeyValuePair<string, string>("extensions", string.Join(",", Extensions.Names())));
            pairs.Add(new KeyValuePair<string, string>("plugin", typeof(Plugin).Assembly.GetName().Version?.ToString(3) ?? ""));
            return pairs;
        }

        static ResultBuffer Answer(bool ok, string text)
        {
            var rb = new ResultBuffer();
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            rb.Add(new TypedValue((int)(ok ? LispDataType.T_atom : LispDataType.Nil)));
            rb.Add(new TypedValue((int)LispDataType.Text, text ?? ""));
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return rb;
        }

        // The arguments of a Lisp function, flat: strings, numbers, null for nil.
        static List<object> Read(ResultBuffer rb)
        {
            var l = new List<object>();
            if (rb == null) return l;
            foreach (TypedValue tv in rb)
            {
                switch ((LispDataType)tv.TypeCode)
                {
                    case LispDataType.Nil: l.Add(null); break;
                    case LispDataType.T_atom: l.Add(true); break;
                    case LispDataType.ListBegin:
                    case LispDataType.ListEnd:
                    case LispDataType.DottedPair: break;
                    default: l.Add(tv.Value); break;
                }
            }
            return l;
        }

        static string Arg(List<object> a, int i) => i < a.Count ? a[i] as string : null;

        internal static void Say(string msg)
        {
            try { AcApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(msg); } catch { }
        }
    }
}
