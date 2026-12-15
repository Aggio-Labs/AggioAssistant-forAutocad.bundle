// AutoCadHost.cs - AggioLabs.Assistant.AutoCAD: what AutoCAD gives the core of the Assistant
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
// The IHost and IHostView of AutoCAD (the contract of AggioLabs.Assistant.Core), given to the
// core when the plugin loads (Plugin.Initialize). Its names are new, so that nothing crosses
// the Assistant that shipped with DynALisp (dynalisp, %LOCALAPPDATA%\DynALisp\Assistant):
//
//   ServerName      aggiolabs-autocad: the tools are mcp__aggiolabs-autocad__<name>
//   TokenVariable   AGGIOLABS_ASSISTANT_TOKEN
//   Workspace       %LOCALAPPDATA%\AggioLabs\Assistant\AutoCAD
//   Tools           those of AutoCAD (Tools.cs), then those of the extensions (Extensions.cs)
//   Prompt          Prompt.txt of this folder (in the DLL), then the instructions of the
//                   extensions
//   Theme           the theme of the windows of DynALisp when DynALisp.Windows.dll is loaded
//                   (found by reflection), else the plain colours of the core

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using AggioLabs.Assistant.Core;

namespace AggioLabs.Assistant.AutoCAD
{
    sealed class AutoCadHost : IHost, IHostView
    {
        // The page the Open Docs button opens: the one given by the command that showed the
        // palette (Dyl-Assistant of DynALisp gives its own page), else the help (Help.cs).
        public static string Docs;

        public string ServerName => "aggiolabs-autocad";
        public string TokenVariable => "AGGIOLABS_ASSISTANT_TOKEN";
        public string Workspace => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AggioLabs", "Assistant", "AutoCAD");

        public string Welcome =>
            "Ask about AutoCAD or AutoLISP, or about the drawing: the Assistant reads it, and changes it or runs a command once you allow it. Select objects before asking about them."
            + (Extensions.Any ? " It also knows what " + string.Join(", ", Extensions.Names().Select(Pretty)) + " knows." : "");

        static string Pretty(string name) => name.Equals("dynalisp", StringComparison.OrdinalIgnoreCase) ? "DynALisp" : name;

        public List<ToolSpec> Tools()
        {
            var l = new List<ToolSpec>(AggioLabs.Assistant.AutoCAD.Tools.List());
            l.AddRange(Extensions.Tools());
            l.Add(Auto.Spec());
            l.Add(Project.Spec());
            return l;
        }

        public object Call(string name, Dictionary<string, object> args, string useId) =>
            name == Auto.PlanTool ? Auto.Run(useId) :
            name == Project.Tool ? Project.Info() :
            Extensions.Has(name) ? Extensions.Call(name, args, useId) : AggioLabs.Assistant.AutoCAD.Tools.Call(name, args, useId);

        public string Refuse(string tool) =>
            tool == Auto.PlanTool ? Auto.Refuse() :
            tool == "run_lisp" && !Settings.AllowLisp
                ? "Allow Lisp is off in the menu of the Assistant palette: the Assistant does not run AutoLISP. Tell the user, who can turn it on; do not try another way."
                : null;

        public Card Summary(string tool, Dictionary<string, object> input) =>
            tool == Auto.PlanTool ? Auto.Summary(input) :
            Extensions.Has(tool)
                ? Extensions.Summary(tool, input)
                : Host.Read((doc, tr) => AggioLabs.Assistant.AutoCAD.Tools.Summary(tool, input, doc, tr));

        public object Target() => Host.OnMain(() => Host.Doc());

        // The card of a change, or nothing in the Auto mode (QuickActions.cs): the change is
        // only said on the command line.
        public string Ask(Card c)
        {
            // The connection of an external agent (Agents.cs) is always asked, the Auto mode
            // never passes it, and the palette is shown for it if it was not yet.
            if (c.Tool == "connect")
            {
                if (!Palette.Ready) try { Host.OnMain(() => { Palette.Show(null); return true; }, 10000); } catch { }
                return Palette.Ask(c);
            }
            if (c.Tool == Auto.PlanTool || !Auto.Allows(c.Tool)) return Palette.Ask(c);
            Say("\nAggioAssistant (Auto): " + (string.IsNullOrEmpty(c.Title) ? c.Tool : c.Title) + (string.IsNullOrEmpty(c.Where) ? "" : " - " + c.Where));
            return "allow";
        }

        // The instructions of the Assistant in AutoCAD, then those of the extensions.
        public string Prompt()
        {
            string text = "";
            using (var s = typeof(AutoCadHost).Assembly.GetManifestResourceStream("AggioLabs.Assistant.AutoCAD.Prompt.txt"))
                if (s != null) using (var r = new StreamReader(s, Encoding.UTF8)) text = r.ReadToEnd();
            var ext = Extensions.Prompt();
            return string.IsNullOrWhiteSpace(ext) ? text : text.TrimEnd() + "\n\n" + ext;
        }

        // ---- the palette ------------------------------------------------------------

        string _themeKey;
        ResourceDictionary[] _theme;

        public ResourceDictionary[] Theme(bool dark)
        {
            var t = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "DynALisp.Windows")?.GetType("DynALisp.Windows.Theme");
            if (t == null) return null;
            // The look of the Interface of DynALisp (DynALisp Dark, Midnight...), which colours
            // the dark theme:
            string look = null;
            try { look = dark ? t.GetMethod("Look", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null) as string : null; }
            catch { }
            string key = (dark ? "dark" : "light") + (look != null ? " " + look : "");
            if (key == _themeKey) return _theme;
            ResourceDictionary brushes = null, styles = null;
            try
            {
                brushes = t.GetMethod("Brushes", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { dark }) as ResourceDictionary;
                styles = t.GetMethod("Styles", BindingFlags.NonPublic | BindingFlags.Static)?.Invoke(null, null) as ResourceDictionary;
            }
            catch { }
            if (brushes == null) return null;
            _themeKey = key;
            _theme = styles != null ? new[] { styles, brushes } : new[] { brushes };
            return _theme;
        }

        public bool Dark() => Palette.Dark();

        public List<Toggle> Toggles() => new List<Toggle>
        {
            new Toggle
            {
                Label = "Allow Lisp",
                Note = "Lets the Assistant run AutoLISP, each code shown whole and approved on its card.",
                Get = () => Settings.AllowLisp,
                Set = on =>
                {
                    Settings.AllowLisp = on;
                    SettingsWindow.RefreshOpen();
                    Say(on ? "\nAllow Lisp on: the Assistant may run AutoLISP, each code approved in its palette." : "\nAllow Lisp off.");
                },
            },
            new Toggle
            {
                Label = "Allow external agents",
                Note = "Lets an agent of a project folder (Claude Code, Codex) ask to work in AutoCAD: each connection and each change approved here (Aga-Connect).",
                Get = () => Agents.Allowed,
                Set = on => Agents.Set(on),
            },
            new Toggle
            {
                Label = "Auto mode",
                Note = "The changes and the AutoCAD commands go through without asking, each one said on the command line and undone by one U.",
                Get = () => Settings.AutoMode == 1,
                Set = on => Auto.Set(on ? 1 : 0),
            },
            new Toggle
            {
                Label = "Auto mode with plan",
                Note = "The Assistant shows its plan first; once you approve it, its changes go through without asking until its answer ends.",
                Get = () => Settings.AutoMode == 2,
                Set = on => Auto.Set(on ? 2 : 0),
            },
            new Toggle
            {
                Label = "Auto Lisp",
                Note = "In the Auto mode, AutoLISP goes through without asking too (with Allow Lisp on).",
                Get = () => Settings.AutoLisp,
                Set = on =>
                {
                    Settings.AutoLisp = on;
                    SettingsWindow.RefreshOpen();
                    Say(on ? "\nAuto Lisp on: in the Auto mode, AutoLISP runs without asking (with Allow Lisp on)." : "\nAuto Lisp off: AutoLISP is asked each time.");
                },
            },
        };

        public void OpenDocs()
        {
            if (!string.IsNullOrEmpty(Docs)) Process.Start(new ProcessStartInfo(Docs) { UseShellExecute = true });
            else Help.Open();
        }

        public void Say(string msg) => Bridge.Say(msg);
    }
}
