// Agents.cs - AggioLabs.Assistant.AutoCAD: the agents the user runs outside AutoCAD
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
// An agent the user runs in a project folder (Claude Code with their own subscription, Codex,
// any MCP client) reaches the tools of the drawing through the stdio bridge of the core
// (Contents\Win64\Bridge\AggioLabs.Assistant.Bridge.exe, copied from the package) and the named
// pipe of the core (Pipe.cs), made for the account of the user only, no token on disk.
//
//   - Allow external agents (Preferences.ExternalAgents of the core, off on a new
//     installation), in the menu of the palette, the Settings window and Aga-Connect: the
//     pipe listens only while it is on (Start, Set), and stops when it is turned off or
//     AutoCAD closes.
//   - Each connection is accepted on a card of the palette (Clients.Admit of the core), the
//     palette shown for it if it was not yet; the Auto mode never passes it (AutoCadHost.Ask).
//   - Then the agent gets the instructions of the Assistant and of the extensions in its
//     initialize, and each of its changes gets its card, its name on it.
//
// Aga-Connect: turns them on, writes the .mcp.json of a project folder (Claude Code reads it
// there), copies the line `claude mcp add ...`, lists the agents connected and disconnects one.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AggioLabs.Assistant.Core;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: CommandClass(typeof(AggioLabs.Assistant.AutoCAD.Agents))]

namespace AggioLabs.Assistant.AutoCAD
{
    public class Agents
    {
        // the name of the server in the configuration of the agent, and the plug-in the bridge asks for
        public const string Key = "aggioassistant-autocad";
        public const string Server = "autocad";

        public static bool Allowed => Preferences.ExternalAgents;

        // The bridge of the core, beside the DLLs of the plug-in: Contents\Win64\Bridge.
        public static string BridgePath
        {
            get
            {
                var dir = Path.GetDirectoryName(typeof(Agents).Assembly.Location);
                return Path.GetFullPath(Path.Combine(dir, "..", "Bridge", "AggioLabs.Assistant.Bridge.exe"));
            }
        }

        public static string AddLine => "claude mcp add " + Key + " -- \"" + BridgePath + "\" " + Server;

        // At startup: the pipe listens when the user allowed it before.
        public static void Start()
        {
            try { if (Allowed) Pipe.Start(); } catch { }
        }

        public static void Stop()
        {
            try { Pipe.Stop(); } catch { }
        }

        // Allow external agents, from the menu, the Settings window or Aga-Connect.
        public static void Set(bool on)
        {
            Preferences.ExternalAgents = on;
            if (on) Pipe.Start(); else Pipe.Stop();
            SettingsWindow.RefreshOpen();
            Bridge.Say(on
                ? "\nExternal agents on: an agent of a project folder may ask to connect (Aga-Connect), each connection and each change approved in the palette."
                : "\nExternal agents off: the agents connected are disconnected.");
        }

        // The .mcp.json of a project folder, with the server of the Assistant (the others kept).
        public static string WriteMcpJson(string folder)
        {
            var path = Path.Combine(folder, ".mcp.json");
            Dictionary<string, object> root = null;
            if (File.Exists(path))
            {
                root = JsonText.TryParse(File.ReadAllText(path, Encoding.UTF8)) as Dictionary<string, object>;
                if (root == null) throw new InvalidOperationException(path + " is not JSON: it was left as it is.");
            }
            root = root ?? new Dictionary<string, object>();
            if (!(root.TryGetValue("mcpServers", out var s) && s is Dictionary<string, object> servers))
                root["mcpServers"] = servers = new Dictionary<string, object>();
            servers[Key] = new Dictionary<string, object>
            {
                ["type"] = "stdio",
                ["command"] = BridgePath,
                ["args"] = new List<object> { Server },
            };
            File.WriteAllText(path, JsonText.Write(root) + "\n", new UTF8Encoding(false));
            return path;
        }

        // The state for Aga-Info.
        public static string Line()
        {
            if (!Allowed) return "off";
            var list = Clients.List();
            return "on, " + (list.Count == 0 ? "none connected" : string.Join(", ", list.Select(c => c.Label)));
        }

        [CommandMethod("Aga-Connect")]
        public void ConnectCommand()
        {
            var ed = AcApp.DocumentManager.MdiActiveDocument?.Editor;
            if (ed == null) return;
            try
            {
                if (!Allowed)
                {
                    var on = new PromptKeywordOptions("\nExternal agents are off. Allow them? [Yes/No] <No>: ") { AllowNone = true };
                    on.Keywords.Add("Yes");
                    on.Keywords.Add("No");
                    on.Keywords.Default = "No";
                    var r = ed.GetKeywords(on);
                    if (r.Status != PromptStatus.OK || r.StringResult != "Yes") return;
                    Set(true);
                }
                if (!File.Exists(BridgePath)) Bridge.Say("\n--> The bridge is missing: " + BridgePath);
                var list = Clients.List();
                Bridge.Say("\nAgents connected: " + (list.Count == 0 ? "none" : string.Join(", ", list.Select(c => c.Label))));
                var o = new PromptKeywordOptions("\nConnect an agent [Folder/Copy/Disconnect/Off] <Folder>: ") { AllowNone = true };
                foreach (var k in new[] { "Folder", "Copy", "Disconnect", "Off" }) o.Keywords.Add(k);
                o.Keywords.Default = "Folder";
                var k2 = ed.GetKeywords(o);
                if (k2.Status != PromptStatus.OK && k2.Status != PromptStatus.None) return;
                switch (k2.StringResult ?? "Folder")
                {
                    case "Folder": Folder(); break;
                    case "Copy": Copy(); break;
                    case "Disconnect": Disconnect(ed); break;
                    case "Off": Set(false); break;
                }
            }
            catch (System.Exception e)
            {
                Bridge.Say("\n--> Aga-Connect: " + e.Message);
            }
        }

        static void Folder()
        {
            var d = new Microsoft.Win32.OpenFolderDialog { Title = "The project folder where you run Claude Code" };
            if (d.ShowDialog() != true) return;
            var path = WriteMcpJson(d.FolderName);
            Bridge.Say("\nWritten: " + path + "\nRun claude in that folder: it asks once to use the server " + Key
                + ", then AutoCAD asks you to accept its connection in the palette.");
        }

        static void Copy()
        {
            var line = AddLine;
            try { System.Windows.Clipboard.SetText(line); Bridge.Say("\nCopied to the clipboard:"); }
            catch { Bridge.Say("\nThe line to run in a terminal:"); }
            Bridge.Say("\n  " + line + "\nFor Codex, add the same command and argument to its config.toml (see the help).");
        }

        static void Disconnect(Editor ed)
        {
            var list = Clients.List();
            if (list.Count == 0) { Bridge.Say("\nNo agent is connected."); return; }
            for (int i = 0; i < list.Count; i++) Bridge.Say("\n  " + (i + 1) + ". " + list[i].Label);
            var o = new PromptIntegerOptions("\nNumber of the agent to disconnect (0: all): ")
            {
                AllowNone = true, AllowNegative = false, LowerLimit = 0, UpperLimit = list.Count, UseDefaultValue = true, DefaultValue = list.Count == 1 ? 1 : 0,
            };
            var r = ed.GetInteger(o);
            if (r.Status != PromptStatus.OK && r.Status != PromptStatus.None) return;
            int n = r.Status == PromptStatus.None ? o.DefaultValue : r.Value;
            if (n == 0) Clients.DisconnectAll();
            else Clients.Disconnect(list[n - 1].Id);
            Bridge.Say(n == 0 ? "\nEvery agent disconnected." : "\nDisconnected: " + list[n - 1].Label);
        }
    }
}
