// Bench.cs - AggioLabs.Assistant.AutoCAD.Tests: the test bench of AggioAssistant in AutoCAD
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
// The command AgaTest-Run, typed by the script of Run-AutoCADTests.ps1 in an AutoCAD started
// for the tests: it returns at once and runs the cases (Cases.cs) on a thread of its own, as
// the MCP server calls the tools, so that the main thread of AutoCAD stays free to do the
// work. Then it writes the report and, when asked, closes every drawing without saving and
// quits AutoCAD.
//
// What it reads from the environment (set by Run-AutoCADTests.ps1):
//   AGGIO_TEST_OUT     the folder of the report (report.json, report.md, screens\)
//   AGGIO_TEST_QUIT    1: quit AutoCAD at the end, every drawing closed without saving
//   AGGIO_TEST_BUNDLE  the root of the bundle under test (for Ribbon.csv)

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using AggioLabs.Assistant.Core;

[assembly: CommandClass(typeof(AggioLabs.Assistant.AutoCAD.Tests.Bench))]

namespace AggioLabs.Assistant.AutoCAD.Tests
{
    public class Bench
    {
        static int _running;

        [CommandMethod("AgaTest-Run", CommandFlags.Session)]
        public void Run()
        {
            if (Interlocked.Exchange(ref _running, 1) == 1) { Say("\nAgaTest: already running."); return; }
            var main = Dispatcher.CurrentDispatcher;
            var outDir = Environment.GetEnvironmentVariable("AGGIO_TEST_OUT");
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AggioLabs", "AssistantTests", DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture));
            bool quit = Environment.GetEnvironmentVariable("AGGIO_TEST_QUIT") == "1";
            Say("\nAgaTest: running, report in " + outDir + "\n");
            var t = new Thread(() =>
            {
                var r = new Report(outDir);
                var ctx = new Ctx(main, r);
                try { Cases.All(ctx); }
                catch (System.Exception e) { r.Add("bench", "The bench itself", "fail", "Stopped: " + e); }
                try { r.Write(); } catch (System.Exception e) { Say("\nAgaTest: could not write the report: " + e.Message); }
                ctx.Main(() => { Say("\nAgaTest: " + r.Summary() + "\n"); return true; });
                Interlocked.Exchange(ref _running, 0);
                if (quit) ctx.Quit();
            }) { IsBackground = true, Name = "AgaTest" };
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }

        internal static void Say(string msg)
        {
            try { AcApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(msg); } catch { }
        }
    }

    // One result: pass, fail, skip, or review (a picture or a fact for a person to look at).
    sealed class Result
    {
        public string Id, Title, Status, Detail;
        public long Ms;
    }

    sealed class Report
    {
        public readonly string Dir;
        public readonly List<Result> Results = new List<Result>();
        public readonly Dictionary<string, object> Facts = new Dictionary<string, object>();
        readonly DateTime _start = DateTime.Now;

        public Report(string dir)
        {
            Dir = dir;
            Directory.CreateDirectory(dir);
            Directory.CreateDirectory(Path.Combine(dir, "screens"));
        }

        public void Add(string id, string title, string status, string detail, long ms = 0)
        {
            lock (Results) Results.Add(new Result { Id = id, Title = title, Status = status, Detail = detail ?? "", Ms = ms });
        }

        public string Summary()
        {
            int Count(string s) => Results.Count(x => x.Status == s);
            return Count("pass") + " passed, " + Count("fail") + " failed, " + Count("skip") + " skipped, " + Count("review") + " to review";
        }

        public void Write()
        {
            var json = new Dictionary<string, object>
            {
                ["started"] = _start.ToString("s", CultureInfo.InvariantCulture),
                ["seconds"] = (int)(DateTime.Now - _start).TotalSeconds,
                ["summary"] = Summary(),
                ["facts"] = Facts,
                ["results"] = Results.Select(x => (object)new Dictionary<string, object>
                {
                    ["id"] = x.Id, ["title"] = x.Title, ["status"] = x.Status, ["detail"] = x.Detail, ["ms"] = x.Ms,
                }).ToList(),
            };
            File.WriteAllText(Path.Combine(Dir, "report.json"), JsonText.Write(json), new UTF8Encoding(false));

            var md = new StringBuilder();
            md.AppendLine("# AggioAssistant in AutoCAD: test report");
            md.AppendLine();
            md.AppendLine("**" + Summary() + "**, " + _start.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            md.AppendLine();
            foreach (var kv in Facts) md.AppendLine("- " + kv.Key + ": " + kv.Value);
            md.AppendLine();
            md.AppendLine("| | Case | Detail |");
            md.AppendLine("|---|---|---|");
            foreach (var x in Results)
            {
                var mark = x.Status == "pass" ? "PASS" : x.Status == "fail" ? "**FAIL**" : x.Status == "skip" ? "skip" : "REVIEW";
                md.AppendLine("| " + mark + " | `" + x.Id + "` " + x.Title + " | " + x.Detail.Replace("|", "\\|").Replace("\r", "").Replace("\n", "<br>") + " |");
            }
            File.WriteAllText(Path.Combine(Dir, "report.md"), md.ToString(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(Dir, "done.txt"), Summary(), new UTF8Encoding(false));
        }
    }

    // What a case gets: the report, and the ways to reach the main thread of AutoCAD.
    sealed class Ctx
    {
        readonly Dispatcher _main;
        public readonly Report Report;

        public Ctx(Dispatcher main, Report report) { _main = main; Report = report; }

        // One case: its result from what f answers ("" or null: pass; "skip: why", "review: what";
        // anything else, or an exception: fail).
        public void Case(string id, string title, Func<string> f)
        {
            var sw = Stopwatch.StartNew();
            string status, detail;
            try
            {
                var r = f();
                if (string.IsNullOrEmpty(r)) { status = "pass"; detail = ""; }
                else if (r.StartsWith("skip:", StringComparison.Ordinal)) { status = "skip"; detail = r.Substring(5).Trim(); }
                else if (r.StartsWith("review:", StringComparison.Ordinal)) { status = "review"; detail = r.Substring(7).Trim(); }
                else if (r.StartsWith("pass:", StringComparison.Ordinal)) { status = "pass"; detail = r.Substring(5).Trim(); }
                else { status = "fail"; detail = r; }
            }
            catch (System.Exception e) { status = "fail"; detail = e.GetType().Name + ": " + e.Message; }
            Report.Add(id, title, status, detail, sw.ElapsedMilliseconds);
        }

        // f on the main thread of AutoCAD (application context).
        public T Main<T>(Func<T> f, int timeoutMs = 60000)
        {
            if (_main.CheckAccess()) return f();
            T r = default(T);
            System.Exception err = null;
            var op = _main.BeginInvoke(new Action(() =>
            {
                try { r = f(); } catch (System.Exception e) { err = e; }
            }));
            if (op.Wait(TimeSpan.FromMilliseconds(timeoutMs)) != DispatcherOperationStatus.Completed)
            {
                op.Abort();
                throw new TimeoutException("AutoCAD did not answer in " + timeoutMs / 1000 + " s.");
            }
            if (err != null) throw err;
            return r;
        }

        // f in the command context of the active drawing (commands of AutoCAD: U, selection).
        public void InCommand(Func<Document, Editor, Task> f, int timeoutMs = 60000)
        {
            var done = new TaskCompletionSource<bool>();
            Main(() =>
            {
                var doc = AcApp.DocumentManager.MdiActiveDocument ?? throw new InvalidOperationException("No drawing is open.");
                AcApp.DocumentManager.ExecuteInCommandContextAsync(async _ =>
                {
                    try { await f(doc, doc.Editor); done.TrySetResult(true); }
                    catch (System.Exception e) { done.TrySetException(e); }
                }, null);
                return true;
            });
            if (!done.Task.Wait(timeoutMs)) throw new TimeoutException("The command context did not finish in " + timeoutMs / 1000 + " s.");
        }

        public object Sys(string name) => Main(() => AcApp.GetSystemVariable(name));

        // Waits until cond is true on the main thread, or the time is out.
        public bool WaitFor(Func<bool> cond, int timeoutMs)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                try { if (Main(cond)) return true; } catch { }
                Thread.Sleep(250);
            }
            return false;
        }

        // Types text on the command line of the active drawing, as the user would.
        public void Type(string text) => Main(() =>
        {
            AcApp.DocumentManager.MdiActiveDocument.SendStringToExecute(text, true, false, false);
            return true;
        });

        // A picture of the main window of AutoCAD, as it is on the screen: screens\<name>.png.
        public string Screenshot(string name)
        {
            Thread.Sleep(800);
            return Main(() =>
            {
                var h = AcApp.MainWindow.Handle;
                if (!GetWindowRect(h, out var rc)) throw new InvalidOperationException("No window rectangle.");
                int w = rc.Right - rc.Left, hgt = rc.Bottom - rc.Top;
                var path = Path.Combine(Report.Dir, "screens", name + ".png");
                using (var bmp = new System.Drawing.Bitmap(w, hgt))
                {
                    using (var g = System.Drawing.Graphics.FromImage(bmp))
                        g.CopyFromScreen(rc.Left, rc.Top, 0, 0, new System.Drawing.Size(w, hgt));
                    bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                }
                return path;
            });
        }

        // Closes every drawing without saving, then AutoCAD: only in an AutoCAD started for the
        // tests (AGGIO_TEST_QUIT=1).
        public void Quit()
        {
            try
            {
                Main(() =>
                {
                    AcApp.DocumentManager.ExecuteInApplicationContext(_ =>
                    {
                        foreach (Document d in AcApp.DocumentManager.Cast<Document>().ToList())
                            try { d.CloseAndDiscard(); } catch { }
                        try { AcApp.Quit(); } catch { }
                    }, null);
                    return true;
                });
            }
            catch { }
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct RECT { public int Left, Top, Right, Bottom; }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    }
}
