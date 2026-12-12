// Updates.cs - AggioLabs.Assistant.AutoCAD: is a new version out?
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
// Aga-Info asks GitHub for the latest release of the plug-in (the releases of its repository,
// published by .github/workflows/release.yml from a tag v<version>) and says when it is newer
// than the one loaded, with the page of its setup. Asked only when the user types Aga-Info,
// never in the background; nothing is sent but the request itself (no name, no drawing, no
// setting). The setup is run by the user: the plug-in never installs anything by itself. A git
// clone of the repository is not asked about: it is updated with git pull.

using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using AggioLabs.Assistant.Core;

namespace AggioLabs.Assistant.AutoCAD
{
    static class Updates
    {
        public const string Home = "https://github.com/Aggio-Labs/AggioAssistant-forAutocad";
        const string Latest = "https://api.github.com/repos/Aggio-Labs/AggioAssistant-forAutocad/releases/latest";

        // T when the bundle is a git clone (a .git folder beside PackageContents.xml): it is
        // updated with git pull, never by a release. The DLL is in Contents\Win64\Net8 or Net10.
        public static bool Clone()
        {
            try
            {
                var bundle = Path.GetFullPath(Path.Combine(
                    Path.GetDirectoryName(typeof(Updates).Assembly.Location) ?? "", "..", "..", ".."));
                return Directory.Exists(Path.Combine(bundle, ".git"));
            }
            catch { return false; }
        }

        // The line of Aga-Info: the new version and its page, "up to date", or "unknown" when
        // GitHub could not be reached (offline, no release yet); for a git clone, how to update it.
        public static string Line(Version current)
        {
            if (Clone()) return "git clone, updated with git pull (AutoCAD closed)";
            try
            {
                using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) })
                {
                    http.DefaultRequestHeaders.UserAgent.ParseAdd("AggioLabs-Assistant-AutoCAD");
                    http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
                    var json = Task.Run(() => http.GetStringAsync(Latest)).GetAwaiter().GetResult();
                    var o = JsonText.TryParse(json);
                    var tag = JsonText.Text(o, "tag_name");
                    var url = JsonText.Text(o, "html_url") ?? Home + "/releases";
                    if (tag == null || !Version.TryParse(tag.TrimStart('v', 'V'), out var latest)) return "unknown";
                    return current != null && latest > current ? latest + " is out: " + url : "up to date";
                }
            }
            catch { return "unknown"; }
        }
    }
}
