// Cases.cs - AggioLabs.Assistant.AutoCAD.Tests: what the bench checks in AutoCAD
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
// The cases, in order, each one a line of the report:
//   load.*      the plug-in is loaded from the bundle, gives its host to the core, defines its
//               commands
//   ribbon.*    its tab is on the ribbon, each button runs a command that exists (and a
//               picture of the tab, to look at)
//   tools.*     every tool, called as Claude calls it (ToolCalls.Run of the core): reads,
//               writes allowed and denied on their card, one U undoes a change, the limits
//               (500 objects, 200 a page), the commands refused, Allow Lisp, a write refused
//               while a command runs or when the drawing changed under the card
//   ext.*       the tool of the test extension that LispTests.lsp registered
//   palette.*   the palette opens (and a picture of it, to look at)
// The cases only work in the drawing AutoCAD opened for the tests, on layers AGATEST-*.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using AggioLabs.Assistant.Core;

namespace AggioLabs.Assistant.AutoCAD.Tests
{
    static class Cases
    {
        const string PluginName = "AggioLabs.Assistant.AutoCAD";
        const string Layer = "AGATEST-A";

        static Ctx C;
        static TestUser U;

        public static void All(Ctx c)
        {
            C = c;
            Load();
            Ribbon();
            var real = CoreHost.Current;
            if (real == null) { C.Report.Add("tools", "Tools", "skip", "No host: the plug-in did not load."); return; }
            U = new TestUser(real);
            CoreHost.Current = U;
            try
            {
                Tools();
                Extension();
            }
            finally
            {
                CoreHost.Current = real;
                try { Approvals.Forget(); } catch { }
            }
            Palette();
        }

        // ---- load ------------------------------------------------------------------------

        static Assembly Plugin() =>
            AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == PluginName);

        static List<string> Commands() =>
            AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => (a.GetName().Name ?? "").StartsWith("AggioLabs.Assistant", StringComparison.Ordinal) && a != typeof(Cases).Assembly)
                .SelectMany(a => { try { return a.GetTypes(); } catch (ReflectionTypeLoadException e) { return e.Types.Where(t => t != null).ToArray(); } })
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
                .SelectMany(m => m.GetCustomAttributes<CommandMethodAttribute>())
                .Select(a => a.GlobalName).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        static void Load()
        {
            var r = C.Report;
            var asm = Plugin();
            C.Case("load.plugin", "The plug-in is loaded", () =>
            {
                if (asm == null) return "AggioLabs.Assistant.AutoCAD.dll is not loaded: is the bundle in ApplicationPlugins, and was its security prompt accepted?";
                r.Facts["plugin"] = asm.GetName().Version?.ToString(3) + " (" + asm.Location + ")";
                r.Facts["core"] = typeof(CoreHost).Assembly.GetName().Version?.ToString(3) + " (" + typeof(CoreHost).Assembly.Location + ")";
                var root = BundleRoot();
                if (root != null)
                {
                    r.Facts["bundle"] = root;
                    var git = Git(root);
                    if (git != null) r.Facts["git"] = git;
                }
                return "";
            });
            C.Case("load.autocad", "The AutoCAD under test", () =>
            {
                r.Facts["autocad"] = C.Sys("PRODUCT") + " " + C.Sys("ACADVER") + ", " + C.Sys("LOCALE");
                return "pass:" + r.Facts["autocad"];
            });
            C.Case("load.host", "The plug-in gave its host to the core", () =>
            {
                var h = CoreHost.Current;
                if (h == null) return "CoreHost.Current is null: Plugin.Initialize did not run or failed.";
                if (!(h is IHostView)) return "The host does not fill IHostView: the palette cannot show.";
                if (h.ServerName != "aggiolabs-autocad") return "ServerName is " + h.ServerName + ", not aggiolabs-autocad.";
                return "";
            });
            C.Case("load.commands", "The commands of the plug-in are defined", () =>
            {
                var cmds = Commands();
                r.Facts["commands"] = string.Join(", ", cmds.OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
                if (cmds.Count == 0) return "No command found in the assemblies of the plug-in.";
                var csv = Path.Combine(Environment.GetEnvironmentVariable("AGGIO_TEST_BUNDLE") ?? BundleRoot() ?? "", "Installer", "Ribbon", "Ribbon.csv");
                if (!File.Exists(csv)) return "pass:" + cmds.Count + " commands (Ribbon.csv not found, not compared)";
                var missing = File.ReadAllLines(csv).Skip(1).Select(l => l.Split(';')).Where(p => p.Length > 1 && p[1].Trim() != "")
                    .Select(p => p[1].Trim()).Where(n => !cmds.Contains(n, StringComparer.OrdinalIgnoreCase)).ToList();
                return missing.Count == 0 ? "pass:" + cmds.Count + " commands, every button of Ribbon.csv has its command"
                    : "Ribbon.csv names commands the plug-in does not define: " + string.Join(", ", missing);
            });
        }

        static string BundleRoot()
        {
            var loc = Plugin()?.Location;
            if (string.IsNullOrEmpty(loc)) return null;
            var d = new DirectoryInfo(Path.GetDirectoryName(loc));
            while (d != null && !File.Exists(Path.Combine(d.FullName, "PackageContents.xml"))) d = d.Parent;
            return d?.FullName;
        }

        static string Git(string root)
        {
            try
            {
                var head = Path.Combine(root, ".git", "HEAD");
                if (!File.Exists(head)) return "not a git clone (installed by the setup)";
                var h = File.ReadAllText(head).Trim();
                if (!h.StartsWith("ref: ", StringComparison.Ordinal)) return "detached at " + h.Substring(0, Math.Min(10, h.Length));
                var refName = h.Substring(5);
                var file = Path.Combine(root, ".git", refName.Replace('/', Path.DirectorySeparatorChar));
                string sha = File.Exists(file) ? File.ReadAllText(file).Trim() : null;
                var packed = Path.Combine(root, ".git", "packed-refs");
                if (sha == null && File.Exists(packed))
                    sha = File.ReadAllLines(packed).Select(l => l.Split(' ')).FirstOrDefault(p => p.Length == 2 && p[1] == refName)?[0];
                return refName.Replace("refs/heads/", "") + " at " + (sha ?? "?").Substring(0, Math.Min(10, (sha ?? "?").Length));
            }
            catch (System.Exception e) { return "unreadable: " + e.Message; }
        }

        // ---- ribbon ----------------------------------------------------------------------

        static void Ribbon()
        {
            Autodesk.Windows.RibbonTab tab = null;
            C.Case("ribbon.tab", "The AggioAssistant tab is on the ribbon", () =>
            {
                bool found = C.WaitFor(() =>
                {
                    var rb = Autodesk.Windows.ComponentManager.Ribbon;
                    tab = rb?.Tabs.FirstOrDefault(t => (t.Id ?? "").EndsWith("RBN_AGLB_TAB", StringComparison.OrdinalIgnoreCase)
                                                    || (t.Title ?? "").Contains("AggioAssistant"));
                    return tab != null;
                }, 60000);
                if (!found)
                {
                    // The partial menus load after AutoCAD starts: say which tabs were there.
                    var tabs = C.Main(() => string.Join(", ", Autodesk.Windows.ComponentManager.Ribbon?.Tabs.Where(t => t.IsVisible && !t.IsContextualTab).Select(t => t.Title) ?? new string[0]));
                    var groups = C.Main(() =>
                    {
                        try
                        {
                            var names = new List<string>();
                            foreach (dynamic g in ((dynamic)AcApp.AcadApplication).MenuGroups)
                            {
                                string n = g.Name;
                                names.Add(n.StartsWith("AGGIO") ? n + " (" + (string)g.MenuFileName + ")" : n);
                            }
                            return string.Join(", ", names);
                        }
                        catch (System.Exception e) { return "? " + e.Message; }
                    });
                    C.Screenshot("ribbon-missing");
                    // Does the tab come once the workspace is set again (the ribbon built before
                    // the partial menus were loaded)?
                    try { C.Main(() => { AcApp.SetSystemVariable("WSCURRENT", AcApp.GetSystemVariable("WSCURRENT")); return true; }); } catch { }
                    if (C.WaitFor(() => Autodesk.Windows.ComponentManager.Ribbon?.Tabs.Any(t => (t.Id ?? "").EndsWith("RBN_AGLB_TAB", StringComparison.OrdinalIgnoreCase) && t.IsVisible) == true, 15000))
                        groups += "; the tab came once WSCURRENT was set again";
                    return Autodesk.Windows.ComponentManager.Ribbon == null ? "The ribbon is not shown in this AutoCAD." : "No tab RBN_AGLB_TAB nor AggioAssistant on the ribbon after 60 s (tabs shown: " + tabs + "; menu groups: " + groups + "), see screens\\ribbon-missing.png.";
                }
                return C.Main(() => "pass:" + tab.Title + ", panels: " + string.Join(", ", tab.Panels.Select(p => p.Source?.Title)));
            });
            if (tab == null) return;
            C.Case("ribbon.buttons", "Every button of the tab runs a command that exists", () =>
            {
                var cmds = new HashSet<string>(Commands(), StringComparer.OrdinalIgnoreCase);
                var bad = new List<string>();
                int n = 0;
                C.Main(() =>
                {
                    foreach (var p in tab.Panels)
                        foreach (var item in Flat(p.Source?.Items))
                        {
                            if (!(item is Autodesk.Windows.RibbonButton b) || !(b.CommandParameter is string macro) || macro.Trim() == "") continue;
                            n++;
                            var name = Regex.Replace(macro, @"^(\^C)*\s*[_.']*", "").Split(' ', ';')[0].Trim();
                            if (name != "" && !cmds.Contains(name) && !name.StartsWith("(", StringComparison.Ordinal)) bad.Add((b.Text ?? b.Id) + ": " + macro.Trim());
                        }
                    return true;
                });
                if (n == 0) return "skip: no button with a macro found (the buttons may run their command another way)";
                return bad.Count == 0 ? "pass:" + n + " buttons" : "Buttons whose command the plug-in does not define: " + string.Join("; ", bad);
            });
            C.Case("ribbon.picture", "A picture of the tab", () =>
            {
                C.Main(() => { tab.IsActive = true; return true; });
                return "review: " + C.Screenshot("ribbon") + " (the texts in the language of AutoCAD, the icons)";
            });
        }

        static IEnumerable<Autodesk.Windows.RibbonItem> Flat(IEnumerable<Autodesk.Windows.RibbonItem> items)
        {
            if (items == null) yield break;
            foreach (var i in items)
            {
                yield return i;
                IEnumerable<Autodesk.Windows.RibbonItem> sub =
                    i is Autodesk.Windows.RibbonRowPanel rp ? rp.Items :
                    i is Autodesk.Windows.RibbonListButton lb ? lb.Items : null;
                foreach (var s in Flat(sub)) yield return s;
            }
        }

        // ---- tools -----------------------------------------------------------------------

        static ToolCalls.Answer Call(string tool, string json, string answer = "allow")
        {
            U.Answer = answer;
            var args = JsonText.TryParse(json) as Dictionary<string, object> ?? new Dictionary<string, object>();
            return ToolCalls.Run(tool, args, null);
        }

        static Dictionary<string, object> Obj(ToolCalls.Answer a) =>
            a.IsError ? throw new InvalidOperationException("The tool answered an error: " + a.Text())
                      : JsonText.TryParse(a.Text()) as Dictionary<string, object> ?? throw new InvalidOperationException("Not an object of JSON: " + Cut(a.Text()));

        static string Cut(string s) => s == null ? "" : s.Length > 300 ? s.Substring(0, 300) + "..." : s;

        static int Total(string layer, string types = null)
        {
            var a = Call("list_objects", "{\"layers\":\"" + layer + "\"" + (types != null ? ",\"types\":\"" + types + "\"" : "") + ",\"limit\":1}");
            return Convert.ToInt32(JsonText.Get(Obj(a), "total"), CultureInfo.InvariantCulture);
        }

        static List<string> Handles(ToolCalls.Answer a)
        {
            var hs = new List<string>();
            void Walk(object o)
            {
                if (o is string s && Regex.IsMatch(s, "^[0-9A-Fa-f]+$")) hs.Add(s);
                else if (o is List<object> l) foreach (var x in l) Walk(x);
                else if (o is Dictionary<string, object> d) foreach (var kv in d) if (kv.Key.IndexOf("handle", StringComparison.OrdinalIgnoreCase) >= 0 || kv.Value is List<object>) Walk(kv.Value);
            }
            Walk(JsonText.TryParse(a.Text()));
            return hs;
        }

        static bool Has(string name) => U.Tools().Any(t => t.Name == name);

        static void Tools()
        {
            C.Case("tools.list", "The tools of AutoCAD are given to the model", () =>
            {
                var want = new[] { "drawing_info", "get_selection", "list_objects", "get_object", "list_layers", "list_blocks", "capture_view",
                                   "create_entities", "modify_entities", "erase_entities", "set_layers", "run_command", "run_lisp" };
                var missing = want.Where(w => !Has(w)).ToList();
                var writes = U.Tools().Where(t => t.Writes).Select(t => t.Name).ToList();
                var notWrite = new[] { "create_entities", "modify_entities", "erase_entities", "set_layers", "run_command", "run_lisp" }.Where(w => !writes.Contains(w)).ToList();
                if (missing.Count > 0) return "Missing: " + string.Join(", ", missing);
                if (notWrite.Count > 0) return "Not marked as writes (they would run without a card): " + string.Join(", ", notWrite);
                return "pass:" + U.Tools().Count + " tools";
            });

            C.Case("tools.drawing_info", "drawing_info reads the drawing, without a card", () =>
            {
                int before = U.CardCount;
                var o = Obj(Call("drawing_info", "{}"));
                if (U.CardCount != before) return "A read asked a card.";
                return o.Count == 0 ? "An empty answer." : "pass:" + string.Join(", ", o.Keys.Take(8));
            });

            C.Case("tools.set_layers.allow", "set_layers creates a layer once its card is allowed", () =>
            {
                int before = U.CardCount;
                var a = Call("set_layers", "{\"layers\":[{\"name\":\"" + Layer + "\",\"color\":\"3\"},{\"name\":\"AGATEST-B\",\"color\":\"5\"}]}");
                if (a.IsError) return "Error: " + a.Text();
                if (U.CardCount != before + 1) return "Expected one card, got " + (U.CardCount - before) + ".";
                var card = U.LastCard;
                if (string.IsNullOrEmpty(card.Title) || string.IsNullOrEmpty(card.Where)) return "The card has no title or no drawing: " + card.Title + " / " + card.Where;
                var layers = Call("list_layers", "{}").Text();
                return layers.Contains(Layer) ? "pass:card \"" + card.Title + "\", " + card.Where : "The layer is not in list_layers.";
            });

            C.Case("tools.set_layers.deny", "A change denied on its card changes nothing", () =>
            {
                var a = Call("set_layers", "{\"layers\":[{\"name\":\"AGATEST-DENIED\"}]}", "deny");
                if (!a.IsError) return "The tool did not answer an error.";
                return Call("list_layers", "{}").Text().Contains("AGATEST-DENIED") ? "The layer was created although the card was denied." : "pass:" + Cut(a.Text());
            });

            List<string> made = null;
            C.Case("tools.create_entities", "create_entities makes a line, a circle, a polyline and a text", () =>
            {
                var a = Call("create_entities", "{\"items\":["
                    + "{\"type\":\"line\",\"layer\":\"" + Layer + "\",\"start\":[0,0],\"end\":[100,0]},"
                    + "{\"type\":\"circle\",\"layer\":\"" + Layer + "\",\"center\":[50,50],\"radius\":5},"
                    + "{\"type\":\"polyline\",\"layer\":\"" + Layer + "\",\"points\":[[0,0],[10,0],[10,10]],\"closed\":true},"
                    + "{\"type\":\"text\",\"layer\":\"" + Layer + "\",\"position\":[0,-10],\"text\":\"AggioAssistant test\",\"height\":2.5}]}");
                if (a.IsError) return "Error: " + a.Text();
                made = Handles(a);
                int n = Total(Layer);
                return n == 4 ? "pass:handles " + string.Join(", ", made) : "Expected 4 objects on " + Layer + ", found " + n + ". Answer: " + Cut(a.Text());
            });

            C.Case("tools.undo", "One U undoes the whole change", () =>
            {
                if (Total(Layer) != 4) return "skip: create_entities failed";
                C.InCommand(async (d, ed) => await ed.CommandAsync("_.U"));
                int n = Total(Layer);
                return n == 0 ? "" : "After one U, " + n + " objects are left on " + Layer + " (expected 0).";
            });

            string line = null, circle = null;
            C.Case("tools.get_object", "get_object gives the geometry", () =>
            {
                var a = Call("create_entities", "{\"items\":[{\"type\":\"line\",\"layer\":\"" + Layer + "\",\"start\":[0,0],\"end\":[100,0]},{\"type\":\"circle\",\"layer\":\"" + Layer + "\",\"center\":[50,50],\"radius\":5}]}");
                if (a.IsError) return "Error: " + a.Text();
                var objs = JsonText.Get(Obj(Call("list_objects", "{\"layers\":\"" + Layer + "\"}")), "objects") as List<object>;
                line = objs?.Select(o => o as Dictionary<string, object>).FirstOrDefault(o => JsonText.Text(o, "type") == "LINE")?["handle"] as string;
                circle = objs?.Select(o => o as Dictionary<string, object>).FirstOrDefault(o => JsonText.Text(o, "type") == "CIRCLE")?["handle"] as string;
                if (line == null || circle == null) return "The line or the circle is not in list_objects.";
                var t = Call("get_object", "{\"handles\":[\"" + circle + "\"]}").Text();
                return t.Contains("5") && t.Contains("50") ? "" : "The circle's radius or center is not in get_object: " + Cut(t);
            });

            C.Case("tools.modify_entities", "modify_entities moves and recolors", () =>
            {
                if (line == null) return "skip: no line";
                var a = Call("modify_entities", "{\"items\":[{\"handle\":\"" + line + "\",\"move\":[10,20],\"color\":\"1\"}]}");
                if (a.IsError) return "Error: " + a.Text();
                var t = Call("get_object", "{\"handles\":[\"" + line + "\"]}").Text();
                return t.Contains("110") && t.Contains("20") ? "" : "The line did not move by (10, 20): " + Cut(t);
            });

            C.Case("tools.erase_entities", "erase_entities erases", () =>
            {
                if (circle == null) return "skip: no circle";
                int before = Total(Layer);
                var a = Call("erase_entities", "{\"handles\":[\"" + circle + "\"]}");
                if (a.IsError) return "Error: " + a.Text();
                int after = Total(Layer);
                return after == before - 1 ? "" : "Before " + before + ", after " + after + ".";
            });

            C.Case("tools.limit500", "More than 500 objects in one change is refused, nothing made", () =>
            {
                int before = Total(Layer);
                var items = string.Join(",", Enumerable.Range(0, 501).Select(i => "{\"type\":\"point\",\"layer\":\"" + Layer + "\",\"position\":[" + i + ",-50]}"));
                var a = Call("create_entities", "{\"items\":[" + items + "]}");
                int after = Total(Layer);
                if (!a.IsError) return "501 objects were accepted (" + (after - before) + " made).";
                return after == before ? "pass:" + Cut(a.Text()) : (after - before) + " objects were made anyway.";
            });

            C.Case("tools.page200", "list_objects gives 200 objects a page at most", () =>
            {
                var items = string.Join(",", Enumerable.Range(0, 250).Select(i => "{\"type\":\"point\",\"layer\":\"AGATEST-B\",\"position\":[" + i + ",-80]}"));
                var made250 = Call("create_entities", "{\"items\":[" + items + "]}");
                if (made250.IsError) return "Error: " + made250.Text();
                var o = Obj(Call("list_objects", "{\"layers\":\"AGATEST-B\",\"limit\":1000}"));
                int n = (JsonText.Get(o, "objects") as List<object>)?.Count ?? -1;
                bool more = JsonText.Get(o, "more") is bool b && b;
                return n <= 200 && n > 0 && more ? "pass:" + n + " objects, more: true" : "Got " + n + " objects, more: " + more + ".";
            });

            C.Case("tools.run_command", "run_command runs a command once allowed, never 'for this chat'", () =>
            {
                int before = Total("*", "CIRCLE");
                var a = Call("run_command", "{\"command\":[\"_.CIRCLE\",\"200,200\",\"7\"]}");
                if (a.IsError) return "Error: " + a.Text();
                if (U.LastCard?.AllowAlways != false) return "The card of run_command offers Allow for this chat.";
                int after = Total("*", "CIRCLE");
                return after == before + 1 ? "" : "Circles before " + before + ", after " + after + ".";
            });

            foreach (var refused in new[] { "_.QSAVE", "_.SHELL", "_.NETLOAD", "_.U" })
                C.Case("tools.refused" + refused.Replace("_.", "."), "run_command refuses " + refused, () =>
                {
                    var a = Call("run_command", "{\"command\":[\"" + refused + "\"]}");
                    return a.IsError ? "pass:" + Cut(a.Text()) : refused + " was run.";
                });

            C.Case("tools.run_lisp", "run_lisp follows Allow Lisp", () =>
            {
                bool off = U.Real.Refuse("run_lisp") != null;
                C.Report.Facts["allowLisp"] = off ? "off" : "on";
                int before = U.CardCount;
                var a = Call("run_lisp", "{\"code\":\"(+ 1 2)\"}");
                if (off)
                    return a.IsError && U.CardCount == before ? "pass:off, refused before any card" : "Allow Lisp is off, yet: " + (a.IsError ? "a card was asked" : "the code ran");
                if (a.IsError) return "Allow Lisp is on, yet: " + a.Text();
                return a.Text().Contains("3") ? "pass:on, (+ 1 2) gave " + Cut(a.Text()) : "Unexpected value: " + Cut(a.Text());
            });

            C.Case("tools.busy", "A change is refused while a command runs", () =>
            {
                int before = Total(Layer);
                C.Type("_.LINE ");
                if (!C.WaitFor(() => Convert.ToInt32(AcApp.GetSystemVariable("CMDACTIVE")) != 0, 10000)) return "skip: could not start a command";
                ToolCalls.Answer a;
                try { a = Call("create_entities", "{\"items\":[{\"type\":\"point\",\"layer\":\"" + Layer + "\",\"position\":[0,-100]}]}"); }
                finally
                {
                    C.Type("\x03\x03");
                    C.WaitFor(() => Convert.ToInt32(AcApp.GetSystemVariable("CMDACTIVE")) == 0, 10000);
                }
                int after = Total(Layer);
                if (!a.IsError) return "The change ran while LINE was waiting.";
                return after == before ? "pass:" + Cut(a.Text()) : "Objects were made anyway.";
            });

            C.Case("tools.get_selection", "get_selection gives the objects the user selected", () =>
            {
                if (line == null) return "skip: no line";
                // Selected as the user does, between commands: a selection made inside a command
                // context is cleared when that context ends.
                C.Main(() =>
                {
                    var d = AcApp.DocumentManager.MdiActiveDocument;
                    if (!d.Database.TryGetObjectId(new Handle(Convert.ToInt64(line, 16)), out var id)) throw new InvalidOperationException("No object " + line);
                    using (d.LockDocument()) d.Editor.SetImpliedSelection(new[] { id });
                    return true;
                });
                System.Threading.Thread.Sleep(500);
                var t = Call("get_selection", "{}").Text();
                C.Main(() =>
                {
                    var d = AcApp.DocumentManager.MdiActiveDocument;
                    using (d.LockDocument()) d.Editor.SetImpliedSelection(new ObjectId[0]);
                    return true;
                });
                return t.Contains(line) ? "" : "The line " + line + " is not in the answer: " + Cut(t);
            });

            C.Case("tools.capture_view", "capture_view gives a picture of the view", () =>
            {
                C.InCommand(async (d, ed) => await ed.CommandAsync("_.ZOOM", "_E"));
                var a = Call("capture_view", "{}");
                if (a.IsError) return "Error: " + a.Text();
                var img = a.Images().FirstOrDefault();
                if (img.Value == null) return "No image in the answer: " + Cut(a.Text());
                var path = Path.Combine(C.Report.Dir, "screens", "capture_view.png");
                File.WriteAllBytes(path, Convert.FromBase64String(img.Value));
                return "review: " + path + " (the test objects, as the model sees them)";
            });

            C.Case("tools.other_drawing", "A change approved in one drawing is refused in another", () =>
            {
                int before = Total(Layer);
                Autodesk.AutoCAD.ApplicationServices.Document first = C.Main(() => AcApp.DocumentManager.MdiActiveDocument), second = null;
                var errs = new System.Collections.Concurrent.ConcurrentBag<string>();
                // A drawing is switched in the application context only (eDocumentSwitchDisabled
                // otherwise), which runs once the main thread is free: wait for it here.
                U.OnAsk = () =>
                {
                    C.Main(() =>
                    {
                        AcApp.DocumentManager.ExecuteInApplicationContext(_ =>
                        {
                            Autodesk.AutoCAD.ApplicationServices.Document d = null;
                            foreach (var dwt in new[] { "acad.dwt", "acadiso.dwt", "" })
                                try { d = AcApp.DocumentManager.Add(dwt); break; } catch { }
                            if (d == null) return;
                            if (AcApp.DocumentManager.MdiActiveDocument != d)
                                try { AcApp.DocumentManager.MdiActiveDocument = d; } catch (System.Exception e) { errs.Add("activate second: " + e.Message); }
                            second = d;
                        }, null);
                        return true;
                    });
                    C.WaitFor(() => second != null && AcApp.DocumentManager.MdiActiveDocument == second, 20000);
                };
                ToolCalls.Answer a;
                try { a = Call("create_entities", "{\"items\":[{\"type\":\"point\",\"layer\":\"" + Layer + "\",\"position\":[0,-120]}]}"); }
                finally
                {
                    U.OnAsk = null;
                    // Closing the second drawing gives the first one back: done when AutoCAD is
                    // idle (Application.Idle), since the second drawing is still busy right
                    // after the refused change ("Drawing is busy", eDocumentSwitchDisabled).
                    C.Main(() =>
                    {
                        EventHandler idle = null;
                        idle = (s, e) =>
                        {
                            AcApp.Idle -= idle;
                            try { second?.CloseAndDiscard(); } catch (System.Exception x) { errs.Add("close second: " + x.Message); }
                            if (first != null && AcApp.DocumentManager.MdiActiveDocument != first)
                                try { AcApp.DocumentManager.MdiActiveDocument = first; } catch (System.Exception x) { errs.Add("activate first: " + x.Message); }
                        };
                        AcApp.Idle += idle;
                        return true;
                    });
                    C.WaitFor(() => AcApp.DocumentManager.MdiActiveDocument == first, 20000);
                }
                if (second == null) return "skip: could not open a second drawing" + (errs.Count > 0 ? " (" + string.Join("; ", errs) + ")" : "");
                if (!a.IsError) return "The change ran in a drawing the user did not approve.";
                if (!C.Main(() => AcApp.DocumentManager.MdiActiveDocument == first))
                    return "The first drawing did not come back: the count cannot be checked (" + string.Join("; ", errs) + "). The change was refused: " + Cut(a.Text());
                return Total(Layer) == before ? "pass:" + Cut(a.Text()) : "Objects were made anyway.";
            });
        }

        // ---- the extension of LispTests.lsp ------------------------------------------------

        static void Extension()
        {
            C.Case("ext.tool", "A tool of an extension (Lisp) is given to the model and answers", () =>
            {
                if (!Has("aggiotest_echo")) return "skip: the test extension is not registered (LispTests.lsp did not run, or (Aga:Extension ...) failed: see lisp-results.txt)";
                int before = U.CardCount;
                var a = Call("aggiotest_echo", "{\"text\":\"bonjour\"}");
                if (a.IsError) return "Error: " + a.Text();
                if (U.CardCount != before) return "A read of an extension asked a card.";
                return a.Text().Contains("bonjour") ? "pass:" + Cut(a.Text()) : "The answer does not echo: " + Cut(a.Text());
            });
        }

        // ---- palette ---------------------------------------------------------------------

        static void Palette()
        {
            C.Case("palette.open", "The palette opens", () =>
            {
                var cmd = Commands().FirstOrDefault(n => n.EndsWith("ASSISTANT", StringComparison.OrdinalIgnoreCase));
                if (cmd == null) return "No command that shows the palette.";
                C.Type("_" + cmd + " ");
                var type = Plugin()?.GetType("AggioLabs.Assistant.AutoCAD.Palette");
                var field = type?.GetField("_ps", BindingFlags.NonPublic | BindingFlags.Static);
                bool shown = C.WaitFor(() => field?.GetValue(null) is Autodesk.AutoCAD.Windows.PaletteSet ps && ps.Visible, 20000);
                var shot = C.Screenshot("palette");
                if (field == null) return "review: " + shot + " (the plug-in has no field Palette._ps to check: look at the picture)";
                return shown ? "review: " + shot + " (shown; look at its texts and its welcome)" : "The palette is not visible 20 s after " + cmd + ". Picture: " + shot;
            });
        }
    }
}
