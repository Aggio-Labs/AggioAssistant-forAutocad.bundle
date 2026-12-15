// Palette.cs - AggioLabs.Assistant.AutoCAD: the Assistant palette of AutoCAD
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
// A palette of AutoCAD (PaletteSet, dockable left or right) holding the conversation of the
// core (ChatView of AggioLabs.Assistant.Core), in the light or dark theme of AutoCAD (COLORTHEME), followed when
// it changes. The approval card of a change highlights the objects it changes in the drawing
// while it waits.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Autodesk.AutoCAD.Windows;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using AggioLabs.Assistant.Core;

namespace AggioLabs.Assistant.AutoCAD
{
    static class Palette
    {
        static PaletteSet _ps;
        static ChatView _view;
        static ModeBar _bar;
        static System.Windows.Controls.DockPanel _root;
        static readonly Guid Id = new Guid("d7fce523-5001-486b-8ff1-d92dc0d3bc3b");

        // The palette was made once (Ask can show a card in it).
        public static bool Ready => _ps != null && _view != null;

        public static void Show(string docs)
        {
            if (_ps == null)
            {
                _view = new ChatView();
                _ps = new PaletteSet("AggioAssistant", "Aga-Assistant", Id)
                {
                    Style = PaletteSetStyles.ShowCloseButton | PaletteSetStyles.ShowAutoHideButton | PaletteSetStyles.ShowPropertiesMenu,
                    MinimumSize = new System.Drawing.Size(300, 360),
                    DockEnabled = DockSides.Left | DockSides.Right | DockSides.None,
                    KeepFocus = true,
                };
                // the mode on top (SettingsWindow.cs), then the conversation of the core
                _bar = new ModeBar();
                // the colours on the root, so that the strip around the mode bar has them too (it
                // was black, the colour of the palette, when only the bar had them)
                var root = _root = new System.Windows.Controls.DockPanel();
                System.Windows.Controls.DockPanel.SetDock(_bar, System.Windows.Controls.Dock.Top);
                root.Children.Add(_bar);
                root.Children.Add(_view);
                root.SetResourceReference(System.Windows.Controls.Panel.BackgroundProperty, "Dyl.Back");
                _ps.AddVisual("AggioAssistant", root);
                Refresh();
                _view.Chat.TurnEnd += (err, login) => Auto.Disarm();
                AcApp.SystemVariableChanged += (s, e) =>
                {
                    if (string.Equals(e.Name, "COLORTHEME", StringComparison.OrdinalIgnoreCase)) { _view.SetTheme(Dark()); Look.Apply(_root, Dark()); }
                };
            }
            if (!string.IsNullOrEmpty(docs)) AutoCadHost.Docs = docs;
            _view.SetTheme(Dark());
            Look.Apply(_root, Dark());
            _ps.Visible = true;
            _view.Check(false);
        }

        // A question sent as if the user had typed it (a quick action, QuickActions.cs), once
        // the palette is shown: ChatView.Ask of the core from 0.1.2 on; with an older core, the
        // text is put in its box and sent the same way.
        public static void Send(string text)
        {
            var v = _view;
            if (v == null) return;
            var ask = typeof(ChatView).GetMethod("Ask", new[] { typeof(string) });
            if (ask != null) { ask.Invoke(v, new object[] { text }); return; }
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            if (typeof(ChatView).GetField("_input", F)?.GetValue(v) is System.Windows.Controls.TextBox box) box.Text = text;
            if (!v.Chat.Busy) typeof(ChatView).GetMethod("Send", F, null, Type.EmptyTypes, null)?.Invoke(v, null);
        }

        // The mode shown again where it is seen: the title of the palette (AggioAssistant, and
        // Auto while the Auto mode is on, so that it is always seen), its mode bar, the
        // Settings window.
        public static void Refresh()
        {
            try { _bar?.Refresh(); } catch { }
            SettingsWindow.RefreshOpen();
            try { if (_ps != null) _ps.Name = Settings.AutoMode == 1 ? "AggioAssistant - Auto" : Settings.AutoMode == 2 ? "AggioAssistant - Auto with plan" : "AggioAssistant"; }
            catch { }
        }

        public static void Close()
        {
            try { _view?.Chat.Reset(); } catch { }
        }

        // The approval card of a change (Writes.cs), on a thread of the server: "allow",
        // "always" (Allow for this chat), "deny", or "busy" when the palette is not there.
        // It waits 9 minutes at most (Claude Code waits 10), then refuses.
        public static string Ask(Card c)
        {
            var v = _view;
            if (v == null || _ps == null) return "busy";
            string answer = "deny";
            var done = new ManualResetEventSlim();
            v.Dispatcher.BeginInvoke(new Action(() =>
            {
                try { _ps.Visible = true; } catch { }
                v.ShowCard(c, a => { answer = a; done.Set(); });
            }));
            var ids = c.Objects as List<Autodesk.AutoCAD.DatabaseServices.ObjectId>;
            Highlight(ids, true);
            if (!done.Wait(TimeSpan.FromMinutes(9))) v.Dispatcher.BeginInvoke(new Action(() => v.Expire()));
            Highlight(ids, false);
            return answer;
        }

        static void Highlight(List<Autodesk.AutoCAD.DatabaseServices.ObjectId> ids, bool on)
        {
            if (ids == null || ids.Count == 0) return;
            try
            {
                Host.OnMain(() =>
                {
                    foreach (var id in ids)
                    {
                        if (id.IsNull || id.IsErased) continue;
                        using (var tr = id.Database.TransactionManager.StartOpenCloseTransaction())
                        {
                            if (tr.GetObject(id, Autodesk.AutoCAD.DatabaseServices.OpenMode.ForRead) is Autodesk.AutoCAD.DatabaseServices.Entity e)
                            {
                                if (on) e.Highlight(); else e.Unhighlight();
                            }
                            tr.Commit();
                        }
                    }
                    return true;
                }, 10000);
            }
            catch { }
        }

        internal static bool Dark()
        {
            try { return Convert.ToInt32(AcApp.GetSystemVariable("COLORTHEME")) == 0; }
            catch { return false; }
        }
    }
}
