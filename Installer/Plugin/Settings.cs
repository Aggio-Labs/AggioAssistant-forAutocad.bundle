// Settings.cs - AggioLabs.Assistant.AutoCAD: the settings of the Assistant in AutoCAD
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
// The settings of the Assistant are its own, in the menu of its palette, for every drawing:
// user settings of AutoCAD (the FixedProfile\General key of the profile, what getenv and
// setenv read and write), read each time they are used.
//
//   AggioLabsAssistantLisp   Allow Lisp: "1" lets run_lisp run AutoLISP, each code approved
//                            on its card; off on a new installation. It takes once the value
//                            of DynalispAssistantLisp, the setting of Dyl-Settings before the
//                            Assistant had its own (Migrate).
//   AggioLabsAssistantAuto   Auto mode: "1" lets the changes of the drawing and the AutoCAD
//                            commands go through without their card (QuickActions.cs, Auto);
//                            "2", Auto with plan, once the user approved the plan of the
//                            request on one card; "0" or none (a new installation), each change
//                            asked.
//   AggioLabsAssistantAutoLisp  Auto Lisp: "1" lets AutoLISP go through too in the Auto mode,
//                            while Allow Lisp is on; off on a new installation.
//
// The last conversation of the Assistant that shipped with DynALisp is taken once too, so that
// Resume last chat goes on with it: Last.json of its working folder
// (%LOCALAPPDATA%\DynALisp\Assistant), and the conversation Claude Code kept for that session
// in its folder of projects, named after the working folder, copied to the folder named after
// the new one (C--Users-<user>-AppData-Local-AggioLabs-Assistant-AutoCAD): Claude Code
// resumes a session only from the folder it was started in. Nothing is taken once the new
// working folder has a Last.json, and nothing of DynALisp is changed.

using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Autodesk.AutoCAD.DatabaseServices;
using Microsoft.Win32;
using AggioLabs.Assistant.Core;

namespace AggioLabs.Assistant.AutoCAD
{
    static class Settings
    {
        public const string Lisp = "AggioLabsAssistantLisp";
        public const string Preview = "AggioLabsAssistantPreview";
        const string OldLisp = "DynalispAssistantLisp";

        public static bool AllowLisp
        {
            get => Get(Lisp) == "1";
            set => Put(Lisp, value ? "1" : "0");
        }

        // The models still being tried (GPT) offered in the palette: off unless set by hand,
        // (setenv "AggioLabsAssistantPreview" "1"), until they are tried in AutoCAD.
        public static bool ShowPreview => Get(Preview) == "1";

        // 0 off, 1 Auto, 2 Auto with plan.
        public static int AutoMode
        {
            get { var v = Get("AggioLabsAssistantAuto"); return v == "1" ? 1 : v == "2" ? 2 : 0; }
            set => Put("AggioLabsAssistantAuto", value == 1 ? "1" : value == 2 ? "2" : "0");
        }

        public static bool AutoLisp
        {
            get => Get("AggioLabsAssistantAutoLisp") == "1";
            set => Put("AggioLabsAssistantAutoLisp", value ? "1" : "0");
        }

        // The settings of DynALisp taken once, when the Assistant has none of its own yet.
        public static void Migrate()
        {
            try
            {
                if (Get(Lisp) == null && Get(OldLisp) == "1") Put(Lisp, "1");
            }
            catch { }
            try { MigrateLastChat(); } catch { }
        }

        static void MigrateLastChat()
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var oldDir = Path.Combine(local, "DynALisp", "Assistant");
            var newDir = CoreHost.Current.Workspace;
            var oldLast = Path.Combine(oldDir, "Last.json");
            var newLast = Path.Combine(newDir, "Last.json");
            if (File.Exists(newLast) || !File.Exists(oldLast)) return;
            var session = JsonText.Text(JsonText.TryParse(File.ReadAllText(oldLast, Encoding.UTF8)), "session");
            if (string.IsNullOrEmpty(session) || session.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            var projects = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "projects");
            var from = Path.Combine(projects, Project(oldDir), session + ".jsonl");
            var to = Path.Combine(projects, Project(newDir), session + ".jsonl");
            if (File.Exists(from) && !File.Exists(to))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(from, to);
            }
            Directory.CreateDirectory(newDir);
            File.Copy(oldLast, newLast);
        }

        // The folder of projects of Claude Code for a working folder: its path, every character
        // but a letter or a digit made a hyphen.
        static string Project(string dir) => Regex.Replace(dir.TrimEnd('\\', '/'), "[^A-Za-z0-9]", "-");

        static string Key => HostApplicationServices.Current.UserRegistryProductRootKey + @"\FixedProfile\General";

        static string Get(string name)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(Key))
                    return key?.GetValue(name) as string;
            }
            catch { return null; }
        }

        static void Put(string name, string value)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(Key))
                key.SetValue(name, value, RegistryValueKind.String);
        }
    }
}
