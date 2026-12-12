// Help.cs - AggioLabs.Assistant.AutoCAD: the offline help of the Assistant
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
// The help installed with the plug-in (bundle\Contents\Help\<lang>\index.html, English and
// French), in the language of AutoCAD (LOCALE: FRA opens the French one, any other the
// English one). Aga-Help and the Help button of the panel open it, and so does the Open Docs
// button of the palette, unless the program that showed the palette gave its own page.

using System;
using System.Diagnostics;
using System.IO;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioLabs.Assistant.AutoCAD
{
    static class Help
    {
        // Contents\Help of the bundle: the DLL is in Contents\Win64\Net8 or Net10.
        static string Folder =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(typeof(Help).Assembly.Location) ?? "", "..", "..", "Help"));

        static string Lang()
        {
            try
            {
                var locale = AcApp.GetSystemVariable("LOCALE") as string ?? "";
                return locale.StartsWith("FR", StringComparison.OrdinalIgnoreCase) ? "fr" : "en";
            }
            catch { return "en"; }
        }

        // The page in the language of AutoCAD, the English one when it is missing, null when the
        // help was not installed.
        public static string Page()
        {
            var page = Path.Combine(Folder, Lang(), "index.html");
            if (File.Exists(page)) return page;
            page = Path.Combine(Folder, "en", "index.html");
            return File.Exists(page) ? page : null;
        }

        public static void Open()
        {
            var page = Page() ?? Updates.Home;
            Process.Start(new ProcessStartInfo(page) { UseShellExecute = true });
        }
    }
}
