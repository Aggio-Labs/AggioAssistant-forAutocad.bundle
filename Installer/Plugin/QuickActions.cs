// QuickActions.cs - AggioLabs.Assistant.AutoCAD: the buttons of the ribbon that ask the
// Assistant a question that comes back often (Fix the selection...), and the Auto mode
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
// A quick action is a command (AGLB<name>, a button of the ribbon) that opens the palette
// and sends it a question written once, as if the user had typed it (in the language of the
// AutoCAD installed, French or English): Claude answers it with the tools of the drawing, and
// every change still goes through its card, or through the Auto mode when it is on. An action
// on the selection takes the objects selected before the command (PICKFIRST), else asks the
// user to select them, and keeps them as the selection of the drawing (Selection.Set), which
// get_selection gives Claude.
//
//   Selection   Aga-FixSelection, Aga-Describe, Aga-FixText, Aga-Translate, Aga-Align,
//               Aga-Dimension
//   Drawing     Aga-CountBlocks (the selection, else the drawing), Aga-CleanLayers,
//               Aga-CheckDrawing
//   Assistant   Aga-Auto turns the Auto mode on or off, Aga-AutoPlan the Auto mode with plan
//               (Settings.AutoMode, also in the menu of the palette): the changes go through
//               without their card (Auto.Allows), each one said on the command line and undone
//               by one U, and the title of the palette says Auto while it is on. With plan,
//               Claude first gives its plan to propose_plan, approved on one card; the changes
//               of that request then go through, until its answer ends (Auto.Armed). AutoLISP
//               goes through too only when Auto Lisp is on as well (Settings.AutoLisp, in the
//               menu of the palette, with Allow Lisp). The mode is also chosen on top of
//               the palette, and Aga-Settings shows every setting in one window
//               (SettingsWindow.cs).
//
// A new quick action is a row of Actions, a command below, a row of Installer/Ribbon/Ribbon.csv
// and of each Ribbon.<code>.csv, and its icon.

using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using AggioLabs.Assistant.Core;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: CommandClass(typeof(AggioLabs.Assistant.AutoCAD.QuickActions))]

namespace AggioLabs.Assistant.AutoCAD
{
    public class QuickActions
    {
        enum Needs { Selection, SelectionOrDrawing, Nothing }

        sealed class Action
        {
            public Needs Needs;
            public string English, French, Select;
        }

        static readonly Dictionary<string, Action> Actions = new Dictionary<string, Action>
        {
            ["FIXSELECTION"] = new Action
            {
                Needs = Needs.Selection, Select = "Select the objects to fix",
                English = "Fix the selection: check the selected objects for drafting errors (duplicate or overlapping objects, zero-length or tiny segments, polylines that should be closed, corners that do not meet, objects on the wrong layer, colour or linetype not ByLayer, text heights or styles that differ from the others) and fix what is wrong, in one change. Say what you found first.",
                French = "Corrige la sélection : vérifie les objets sélectionnés (objets en double ou superposés, segments nuls ou minuscules, polylignes qui devraient être fermées, coins qui ne se rejoignent pas, objets sur le mauvais calque, couleur ou type de ligne qui n'est pas DuCalque, hauteurs ou styles de texte qui diffèrent des autres) et corrige ce qui ne va pas, en un seul changement. Dis d'abord ce que tu as trouvé.",
            },
            ["DESCRIBE"] = new Action
            {
                Needs = Needs.Selection, Select = "Select the objects to describe",
                English = "Describe the selection: what the selected objects are, their layers, sizes and positions, and anything unusual about them.",
                French = "Décris la sélection : ce que sont les objets sélectionnés, leurs calques, leurs dimensions et positions, et ce qu'ils ont d'inhabituel.",
            },
            ["FIXTEXT"] = new Action
            {
                Needs = Needs.Selection, Select = "Select the texts to correct",
                English = "Correct the spelling and grammar of the selected texts (texts, mtexts, attributes, multileaders, dimension overrides), keeping their formatting and the abbreviations of drafting, in one change. List the corrections first.",
                French = "Corrige l'orthographe et la grammaire des textes sélectionnés (textes, textes multilignes, attributs, multirepères, textes de cotes remplacés), en gardant leur mise en forme et les abréviations de dessin, en un seul changement. Liste d'abord les corrections.",
            },
            ["TRANSLATE"] = new Action
            {
                Needs = Needs.Selection, Select = "Select the texts to translate",
                English = "Translate the selected texts between English and French (to French those in English, to English those in French), keeping their formatting and using the usual terms of construction drawings, in one change.",
                French = "Traduis les textes sélectionnés entre le français et l'anglais (en anglais ceux en français, en français ceux en anglais), en gardant leur mise en forme et les termes usuels des dessins de construction, en un seul changement.",
            },
            ["ALIGN"] = new Action
            {
                Needs = Needs.Selection, Select = "Select the objects to align",
                English = "Align the selection: make nearly horizontal or vertical lines straight, line up the objects that are nearly aligned, and space evenly those that are nearly evenly spaced, in one change. Say what you will move first.",
                French = "Aligne la sélection : redresse les lignes presque horizontales ou verticales, aligne les objets presque alignés et espace également ceux qui le sont presque, en un seul changement. Dis d'abord ce que tu vas déplacer.",
            },
            ["DIMENSION"] = new Action
            {
                Needs = Needs.Selection, Select = "Select the objects to dimension",
                English = "Dimension the selection: add the main dimensions of the selected objects (overall lengths, then the positions that matter), with the current dimension style, on the dimension layer of the drawing, placed clear of the objects.",
                French = "Cote la sélection : ajoute les cotes principales des objets sélectionnés (longueurs hors tout, puis les positions qui comptent), avec le style de cote courant, sur le calque de cotes du dessin, placées à l'écart des objets.",
            },
            ["COUNTBLOCKS"] = new Action
            {
                Needs = Needs.SelectionOrDrawing,
                English = "Count the blocks of the selection (of the whole drawing when nothing is selected) by name, with the values of their attributes when they differ, as a table.",
                French = "Compte les blocs de la sélection (de tout le dessin quand rien n'est sélectionné) par nom, avec les valeurs de leurs attributs quand elles diffèrent, dans un tableau.",
            },
            ["CLEANLAYERS"] = new Action
            {
                Needs = Needs.Nothing,
                English = "Clean up the layers of the drawing: find the unused or empty layers, the objects on layer 0 or Defpoints that should not be there, and the names that do not follow the others. Propose a cleanup, then make it in one change.",
                French = "Nettoie les calques du dessin : trouve les calques inutilisés ou vides, les objets sur le calque 0 ou Defpoints qui ne devraient pas y être, et les noms qui ne suivent pas les autres. Propose un nettoyage, puis fais-le en un seul changement.",
            },
            ["CHECKDRAWING"] = new Action
            {
                Needs = Needs.Nothing,
                English = "Check the drawing for common problems: units and scale, objects far from the others, duplicate objects, objects whose colour or linetype is not ByLayer, empty texts, layers or blocks that look wrong. List them, with how to fix each one.",
                French = "Vérifie le dessin : unités et échelle, objets loin des autres, objets en double, objets dont la couleur ou le type de ligne n'est pas DuCalque, textes vides, calques ou blocs qui semblent incorrects. Liste les problèmes, avec comment corriger chacun.",
            },
        };

        const CommandFlags Flags = CommandFlags.Modal | CommandFlags.UsePickSet | CommandFlags.Redraw;

        [CommandMethod("Aga-FixSelection", Flags)] public void FixSelection() => Run("FIXSELECTION");
        [CommandMethod("Aga-Describe", Flags)] public void Describe() => Run("DESCRIBE");
        [CommandMethod("Aga-FixText", Flags)] public void FixText() => Run("FIXTEXT");
        [CommandMethod("Aga-Translate", Flags)] public void Translate() => Run("TRANSLATE");
        [CommandMethod("Aga-Align", Flags)] public void Align() => Run("ALIGN");
        [CommandMethod("Aga-Dimension", Flags)] public void Dimension() => Run("DIMENSION");
        [CommandMethod("Aga-CountBlocks", Flags)] public void CountBlocks() => Run("COUNTBLOCKS");
        [CommandMethod("Aga-CleanLayers", Flags)] public void CleanLayers() => Run("CLEANLAYERS");
        [CommandMethod("Aga-CheckDrawing", Flags)] public void CheckDrawing() => Run("CHECKDRAWING");

        [CommandMethod("Aga-Auto")]
        public void AutoCommand() => Auto.Set(Settings.AutoMode == 1 ? 0 : 1);

        [CommandMethod("Aga-Settings")]
        public void SettingsCommand()
        {
            try { SettingsWindow.Open(); }
            catch (System.Exception e) { Bridge.Say("\n--> Unable to show the settings: " + e.Message); }
        }

        [CommandMethod("Aga-AutoPlan")]
        public void AutoPlanCommand() => Auto.Set(Settings.AutoMode == 2 ? 0 : 2);

        static void Run(string name)
        {
            var a = Actions[name];
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            try
            {
                if (a.Needs != Needs.Nothing)
                {
                    var ids = Picked(doc.Editor, a.Select, a.Needs == Needs.Selection);
                    if (ids == null && a.Needs == Needs.Selection) return;
                    Selection.Set(doc, ids);
                }
                Palette.Show(null);
                Palette.Send(Ribbon.Language() == "fr" ? a.French : a.English);
            }
            catch (System.Exception e) { Bridge.Say("\n--> Unable to ask the Assistant: " + e.Message); }
        }

        // The objects selected before the command, else those the user selects now (nothing
        // asked for an action that can take the whole drawing); null when none.
        internal static ObjectId[] Picked(Editor ed, string select, bool required)
        {
            var r = ed.SelectImplied();
            if (r.Status == PromptStatus.OK && r.Value != null && r.Value.Count > 0) return r.Value.GetObjectIds();
            if (!required) return null;
            var o = new PromptSelectionOptions { MessageForAdding = "\n" + select + ": " };
            r = ed.GetSelection(o);
            if (r.Status != PromptStatus.OK || r.Value == null || r.Value.Count == 0) return null;
            var ids = r.Value.GetObjectIds();
            try { ed.SetImpliedSelection(ids); } catch { }
            return ids;
        }
    }

    // The Auto mode: the changes of the drawing and the AutoCAD commands go through without
    // their card, while the user keeps it on; AutoLISP only when Auto Lisp is on too (its code
    // is otherwise read on its card each time). What is refused stays refused (Tools.Refused,
    // Allow Lisp off), and a change is still one U, 500 objects at most.
    //
    // With plan, nothing goes through before the user approved the plan of the request:
    // propose_plan, a tool that writes nothing, shows the steps Claude gives on one card (never
    // Allow for this chat); once allowed, the changes go through until the answer ends (the
    // TurnEnd of the chat, Palette.cs, calls Disarm). A change made without a plan is asked on
    // its card, as without the Auto mode.
    static class Auto
    {
        public const string PlanTool = "propose_plan";
        static volatile bool _armed;

        public static bool Allows(string tool) =>
            (Settings.AutoMode == 1 || (Settings.AutoMode == 2 && _armed))
            && (tool != "run_lisp" || (Settings.AutoLisp && Settings.AllowLisp));

        public static void Arm() => _armed = true;
        public static void Disarm() => _armed = false;

        public static void Set(int mode)
        {
            Settings.AutoMode = mode;
            _armed = false;
            Palette.Refresh();
            string lisp = Settings.AutoLisp ? "." : " (AutoLISP is still asked).";
            Bridge.Say(mode == 1
                ? "\nAggioAssistant Auto mode on: its changes go through without asking, each one said here and undone by one U" + lisp
                : mode == 2
                ? "\nAggioAssistant Auto mode with plan on: the Assistant shows its plan first; once you approve it, its changes go through without asking, each one said here and undone by one U" + lisp
                : "\nAggioAssistant Auto mode off: each change is asked first.");
        }

        public static ToolSpec Spec() => new ToolSpec
        {
            Name = PlanTool,
            Writes = true,
            Activity = "Showing the plan",
            Description = "Only in the Auto mode with plan (the drawing_info of the session says so, and a change made without it is asked on its card): before the first change of a request, gives the user the plan of all its changes, step by step, to approve on one card. Once approved, the changes of this request go through without asking, until your answer ends; follow the plan, and give a new plan for anything else.",
            Schema = new Dictionary<string, object>
            {
                ["type"] = "object",
                ["properties"] = new Dictionary<string, object>
                {
                    ["summary"] = new Dictionary<string, object> { ["type"] = "string", ["description"] = "What the plan does, in one line, in the language of the user" },
                    ["steps"] = new Dictionary<string, object>
                    {
                        ["type"] = "array",
                        ["items"] = new Dictionary<string, object> { ["type"] = "string" },
                        ["description"] = "Each change, in order: which objects, what changes, which tool or command",
                    },
                },
                ["required"] = new List<object> { "summary", "steps" },
            },
        };

        public static Card Summary(Dictionary<string, object> a) => new Card
        {
            Tool = PlanTool,
            Title = (JsonText.Text(a, "summary") ?? "The plan") + " (then without asking)",
            Code = string.Join("\n", (JsonText.Get(a, "steps") as List<object> ?? new List<object>())
                .Select((x, i) => (i + 1) + ". " + Convert.ToString(x, System.Globalization.CultureInfo.InvariantCulture))),
            AllowAlways = false,
        };

        public static string Refuse() =>
            Settings.AutoMode == 2 ? null : "The Auto mode with plan is off: make each change with its tool, the user approves it on its card.";

        // The plan approved: what Claude reads back.
        public static object Run(string useId)
        {
            Approvals.Take(PlanTool, useId);
            Arm();
            return "The user approved the plan: make its changes now, they go through without asking until your answer ends.";
        }
    }
}
