// Ribbon.cs - AggioLabs.Assistant.AutoCAD: the AggioAssistant tab in the language of AutoCAD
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
// The CUIx of the tab (Installer/Ribbon/BuildRibbon.py) is in English. In an AutoCAD of
// another language (the lcid ending its product key: 40C is French), the texts of
// Contents\Resources\AggioAssistant.Ribbon.<code>.csv (Id;English;Text;Description) are put
// on the tab, its panels and its buttons, found by their UID or by their English text, as the
// DynALisp tab does. The ribbon is changed only when AutoCAD is idle, never during a command,
// and looked at once every two seconds at most (AutoCAD makes the ribbon again when a
// workspace or a CUIx is loaded); an item already translated is left as it is. Whatever it
// does not find leaves the tab in English.
//
// The menu group of the versions before 2026-12-03 (AGGIOLABSASSISTANT, AggioLabsAssistant.cuix)
// is unloaded once, when AutoCAD is first idle: AutoCAD may keep it loaded after the file was
// renamed, and the tab would then show twice.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.Windows;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioLabs.Assistant.AutoCAD
{
    static class Ribbon
    {
        sealed class Entry { public string Id, English, Text, Desc; }

        static readonly Dictionary<string, string> Lcids = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            { ["40C"] = "fr" };

        static List<Entry> _entries;
        static int _next;

        const string OldGroup = "AGGIOLABSASSISTANT";

        // The code of the language of the AutoCAD installed when the Assistant has it (fr), else
        // null (English).
        public static string Language()
        {
            try
            {
                string root = HostApplicationServices.Current.UserRegistryProductRootKey ?? "";
                return Lcids.TryGetValue(root.Substring(root.LastIndexOf(':') + 1), out var code) ? code : null;
            }
            catch { return null; }
        }

        public static void Start()
        {
            AcApp.Idle += OnFirstIdle;
            try
            {
                var code = Language();
                if (code == null) return;
                var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(typeof(Ribbon).Assembly.Location) ?? "",
                    "..", "..", "Resources", "AggioAssistant.Ribbon." + code + ".csv"));
                if (!File.Exists(path)) return;
                _entries = File.ReadAllLines(path).Skip(1)
                    .Select(l => l.Split(';'))
                    .Where(f => f.Length >= 4 && f[0].Trim() != "")
                    .Select(f => new Entry { Id = f[0].Trim(), English = f[1].Trim(), Text = f[2], Desc = string.Join(";", f.Skip(3)) })
                    .ToList();
                if (_entries.Count > 0) AcApp.Idle += OnIdle;
            }
            catch { _entries = null; }
        }

        static void OnFirstIdle(object sender, EventArgs e)
        {
            try
            {
                if (Convert.ToInt32(AcApp.GetSystemVariable("CMDACTIVE")) != 0) return;
                AcApp.Idle -= OnFirstIdle;
                dynamic acad = AcApp.AcadApplication;
                foreach (dynamic group in acad.MenuGroups)
                    if (string.Equals((string)group.Name, OldGroup, StringComparison.OrdinalIgnoreCase))
                    {
                        group.Unload();
                        break;
                    }
            }
            catch { AcApp.Idle -= OnFirstIdle; }
        }

        static void OnIdle(object sender, EventArgs e)
        {
            if (unchecked(Environment.TickCount - _next) < 0) return;
            _next = unchecked(Environment.TickCount + 2000);
            try
            {
                if (Convert.ToInt32(AcApp.GetSystemVariable("CMDACTIVE")) != 0) return;
                Apply();
            }
            catch { }
        }

        static string Bare(string id) => id == null ? null : id.Substring(id.LastIndexOf('.') + 1);

        static Entry Find(string id, string english)
        {
            var bare = Bare(id);
            return _entries.FirstOrDefault(x => string.Equals(x.Id, bare, StringComparison.OrdinalIgnoreCase))
                ?? _entries.FirstOrDefault(x => x.English != "" && x.English == (english ?? "").Trim());
        }

        static void Apply()
        {
            var ribbon = ComponentManager.Ribbon;
            if (ribbon == null) return;
            var tab = ribbon.Tabs.FirstOrDefault(t => Bare(t.Id) == "RBN_AGLB_TAB")
                      ?? ribbon.Tabs.FirstOrDefault(t => t.Title == "AggioAssistant" || t.Name == "AggioAssistant");
            if (tab == null) return;
            var te = Find(tab.Id, "AggioAssistant");
            if (te != null && tab.Title != te.Text) tab.Title = te.Text;
            foreach (var panel in tab.Panels)
            {
                var src = panel.Source;
                if (src == null) continue;
                var pe = Find(src.Id, src.Title);
                if (pe != null && src.Title != pe.Text) src.Title = pe.Text;
                Items(src.Items);
            }
        }

        static void Items(IEnumerable<RibbonItem> items)
        {
            foreach (var item in items)
            {
                if (item is RibbonRowPanel row) { Items(row.Items); continue; }
                var e = Find(item.Id, item.Text);
                if (e == null || item.Text == e.Text) continue;
                item.Text = e.Text;
                if (item.ToolTip is RibbonToolTip tip)
                {
                    tip.Title = e.Text;
                    if (e.Desc != "") tip.Content = e.Desc;
                }
                else if (e.Desc != "") item.ToolTip = new RibbonToolTip { Title = e.Text, Content = e.Desc };
            }
        }
    }
}
