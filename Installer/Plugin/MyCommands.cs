// MyCommands.cs - AggioLabs.Assistant.AutoCAD: the user's own commands of the Assistant,
// written and kept by them, chosen in a list of the ribbon and run on a scope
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
// A command of the user is a name and a request written once (Renumber the doors...), kept in
// %APPDATA%\AggioLabs\Assistant\AutoCAD\MyCommands.json ({"commands":[{"name","text"}],
// "current":name}), for every drawing. The My Commands panel of the ribbon holds:
//   - Edit (AGLBMYCOMMANDS, in the CUIx): the window where they are written, saved, deleted
//     and run (MyCommandsWindow);
//   - the list of the commands and Run, a split button: on the selection, the current space,
//     the drawing or the project; both put on the panel by the plug-in (Ribbon.cs, MyRibbon),
//     since the CUIx cannot hold a list that changes. Run sends AGLBRUNSELECTION,
//     AGLBRUNSPACE, AGLBRUNDRAWING or AGLBRUNPROJECT, which send the current command.
// Running one sends its request to the palette as a quick action does (QuickActions.cs), with
// the scope said before it: its changes still go through their card, or the Auto mode.
//
// The project is the sheet set open in the Sheet Set Manager (the one of a project of AutoCAD
// Architecture too) and the drawings open: project_info, a tool that reads, lists them. The
// tools read and change the active drawing only, so for the others Claude says what to do.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using AggioLabs.Assistant.Core;

[assembly: CommandClass(typeof(AggioLabs.Assistant.AutoCAD.MyCommandsCommands))]

namespace AggioLabs.Assistant.AutoCAD
{
    sealed class MyCommand
    {
        public string Name, Text;
    }

    enum Scope { Selection, Space, Drawing, Project }

    static class MyCommands
    {
        static string File => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AggioLabs", "Assistant", "AutoCAD", "MyCommands.json");

        public static event Action Changed;

        public static List<MyCommand> List(out string current)
        {
            current = null;
            var l = new List<MyCommand>();
            try
            {
                if (!System.IO.File.Exists(File)) return l;
                var o = JsonText.Parse(System.IO.File.ReadAllText(File, Encoding.UTF8));
                current = JsonText.Text(o, "current");
                if (JsonText.Get(o, "commands") is List<object> cs)
                    foreach (var c in cs)
                    {
                        var n = (JsonText.Text(c, "name") ?? "").Trim();
                        if (n != "") l.Add(new MyCommand { Name = n, Text = JsonText.Text(c, "text") ?? "" });
                    }
            }
            catch { }
            var cur = current;
            if (cur == null || !l.Any(c => c.Name == cur)) current = l.FirstOrDefault()?.Name;
            return l;
        }

        public static List<MyCommand> List() => List(out _);

        public static MyCommand Current()
        {
            var l = List(out var cur);
            return l.FirstOrDefault(c => c.Name == cur);
        }

        public static void Save(List<MyCommand> l, string current)
        {
            var o = new Dictionary<string, object>
            {
                ["current"] = current,
                ["commands"] = l.Select(c => (object)new Dictionary<string, object> { ["name"] = c.Name, ["text"] = c.Text }).ToList(),
            };
            Directory.CreateDirectory(Path.GetDirectoryName(File));
            System.IO.File.WriteAllText(File, JsonText.Write(o), new UTF8Encoding(false));
            try { Changed?.Invoke(); } catch { }
        }

        public static void Choose(string name)
        {
            var l = List(out var cur);
            if (name == cur || !l.Any(c => c.Name == name)) return;
            Save(l, name);
        }

        public static string ScopeName(Scope s) => s switch
        {
            Scope.Selection => Texts.T("On Selection", "Sur la sélection"),
            Scope.Space => Texts.T("On Current Space", "Sur l'espace courant"),
            Scope.Drawing => Texts.T("On Drawing", "Sur le dessin"),
            _ => Texts.T("On Project", "Sur le projet"),
        };

        static string ScopeText(Scope s) => s switch
        {
            Scope.Selection => Texts.T(
                "On the selected objects only (get_selection):",
                "Sur les objets sélectionnés seulement (get_selection) :"),
            Scope.Space => Texts.T(
                "On the objects of the current space only (list_objects of the current space):",
                "Sur les objets de l'espace courant seulement (list_objects de l'espace courant) :"),
            Scope.Drawing => Texts.T(
                "On the whole drawing, the model space and every layout:",
                "Sur tout le dessin, l'espace objet et chaque présentation :"),
            _ => Texts.T(
                "On the whole project: the drawings of the sheet set and those open (project_info). The tools read and change the active drawing only: do it there, then list for each other drawing what to do in it.",
                "Sur tout le projet : les dessins du jeu de feuilles et ceux qui sont ouverts (project_info). Les outils lisent et changent le dessin actif seulement : fais-le là, puis liste pour chaque autre dessin ce qu'il faut y faire."),
        };

        // The current command, on its scope: the selection taken (or asked) first, as a quick
        // action does.
        public static void Run(Scope s, MyCommand c = null)
        {
            c = c ?? Current();
            if (c == null || string.IsNullOrWhiteSpace(c.Text))
            {
                Bridge.Say(Texts.T("\nNo command of yours yet: write one with My Commands > Edit.", "\nAucune commande à vous : écrivez-en une avec Mes commandes > Modifier."));
                MyCommandsWindow.Open();
                return;
            }
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            try
            {
                if (s == Scope.Selection)
                {
                    var ids = QuickActions.Picked(doc.Editor, Texts.T("Select the objects", "Sélectionnez les objets"), true);
                    if (ids == null) return;
                    Selection.Set(doc, ids);
                }
                Palette.Show(null);
                Palette.Send(ScopeText(s) + "\n" + c.Text.Trim());
            }
            catch (System.Exception e) { Bridge.Say("\n--> Unable to ask the Assistant: " + e.Message); }
        }
    }

    public class MyCommandsCommands
    {
        const CommandFlags Flags = CommandFlags.Modal | CommandFlags.UsePickSet | CommandFlags.Redraw;

        [CommandMethod("AGLBMYCOMMANDS")]
        public void Edit()
        {
            try { MyCommandsWindow.Open(); }
            catch (System.Exception e) { Bridge.Say("\n--> Unable to show My Commands: " + e.Message); }
        }

        [CommandMethod("AGLBRUNSELECTION", Flags)] public void OnSelection() => MyCommands.Run(Scope.Selection);
        [CommandMethod("AGLBRUNSPACE", Flags)] public void OnSpace() => MyCommands.Run(Scope.Space);
        [CommandMethod("AGLBRUNDRAWING", Flags)] public void OnDrawing() => MyCommands.Run(Scope.Drawing);
        [CommandMethod("AGLBRUNPROJECT", Flags)] public void OnProject() => MyCommands.Run(Scope.Project);
    }

    // project_info: the drawings open and the sheets of the sheet sets open in the Sheet Set
    // Manager (read through its COM objects, late bound: nothing when it is not there).
    static class Project
    {
        public const string Tool = "project_info";

        public static ToolSpec Spec() => new ToolSpec
        {
            Name = Tool,
            Writes = false,
            Activity = "Reading the project",
            Description = "The project around the active drawing: the drawings open in AutoCAD (name, path, active) and the sheet sets open in the Sheet Set Manager, with their sheets (number, title, drawing file, layout). The other tools read and change the active drawing only.",
            Schema = new Dictionary<string, object> { ["type"] = "object", ["properties"] = new Dictionary<string, object>() },
        };

        public static object Info() => Host.OnMain(() =>
        {
            var dm = AcApp.DocumentManager;
            var docs = new List<object>();
            foreach (Document d in dm)
                docs.Add(new Dictionary<string, object>
                {
                    ["name"] = Path.GetFileName(d.Name),
                    ["path"] = d.Name,
                    ["active"] = d == dm.MdiActiveDocument,
                });
            var o = new Dictionary<string, object> { ["open_drawings"] = docs };
            string note;
            o["sheet_sets"] = SheetSets(out note);
            if (note != null) o["note"] = note;
            return (object)JsonText.Write(o);
        });

        static List<object> SheetSets(out string note)
        {
            note = null;
            var l = new List<object>();
            try
            {
                var t = Type.GetTypeFromProgID("AcSmComponents.AcSmSheetSetMgr");
                if (t == null) { note = "The Sheet Set Manager is not available."; return l; }
                dynamic mgr = Activator.CreateInstance(t);
                dynamic en = mgr.GetDatabaseEnumerator();
                dynamic db;
                while ((db = en.Next()) != null)
                {
                    dynamic ss = db.GetSheetSet();
                    var sheets = new List<object>();
                    Sheets(ss, "", sheets);
                    l.Add(new Dictionary<string, object>
                    {
                        ["name"] = (string)ss.GetName(),
                        ["file"] = (string)db.GetFileName(),
                        ["sheets"] = sheets,
                    });
                }
                if (l.Count == 0) note = "No sheet set is open in the Sheet Set Manager.";
            }
            catch (System.Exception e) { note = "The sheet sets could not be read: " + e.Message; }
            return l;
        }

        // The sheets of a sheet set or a subset, the subsets in their order.
        static void Sheets(dynamic owner, string subset, List<object> into)
        {
            dynamic en = owner.GetSheetEnumerator();
            dynamic item;
            while ((item = en.Next()) != null)
            {
                string kind = "";
                try { kind = (string)item.GetTypeName(); } catch { }
                if (kind.IndexOf("Subset", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Sheets(item, (subset == "" ? "" : subset + " / ") + (string)item.GetName(), into);
                    continue;
                }
                var s = new Dictionary<string, object>
                {
                    ["number"] = Try(() => (string)item.GetNumber()),
                    ["title"] = Try(() => (string)item.GetTitle()),
                };
                if (subset != "") s["subset"] = subset;
                try
                {
                    dynamic lay = item.GetLayout();
                    s["file"] = Try(() => (string)lay.ResolveFileName());
                    s["layout"] = Try(() => (string)lay.GetName());
                }
                catch { }
                into.Add(s);
            }
        }

        static string Try(Func<string> f)
        {
            try { return f() ?? ""; } catch { return ""; }
        }
    }
}
