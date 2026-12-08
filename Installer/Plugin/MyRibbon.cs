// MyRibbon.cs - AggioLabs.Assistant.AutoCAD: the list of the user's commands and the Run
// button on the My Commands panel of the ribbon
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
// The CUIx holds the My Commands panel and its Edit button (AGLBMYCOMMANDS); a list that the
// user changes cannot be in it, so the plug-in adds to that panel, when AutoCAD is idle with no
// command running, a list of the commands (the current one chosen there) and Run, a split
// button: On Selection (its main part), On Current Space, On Drawing, On Project, each sending
// its command (AGLBRUNSELECTION...). Checked again every 2 s, since AutoCAD builds the ribbon
// again when the workspace changes; the list is made again when the commands change.

using System;
using System.Linq;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Autodesk.Windows;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioLabs.Assistant.AutoCAD
{
    static class MyRibbon
    {
        const string ListId = "AGLB_MYCOMMANDS_LIST", RunId = "AGLB_MYCOMMANDS_RUN";
        static int _next;
        static RibbonCombo _combo;
        static bool _filling, _dirty;

        public static void Start()
        {
            AcApp.Idle += OnIdle;
            MyCommands.Changed += () => _dirty = true;
        }

        // A command of the plug-in run as if typed, once the one running is cancelled.
        public static void Send(string command)
        {
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            doc?.SendStringToExecute("\x03\x03_" + command + " ", true, false, true);
        }

        sealed class Handler : ICommand
        {
            public event EventHandler CanExecuteChanged { add { } remove { } }
            public bool CanExecute(object p) => true;
            public void Execute(object p)
            {
                var b = p as RibbonButton;
                if (b?.CommandParameter is string cmd) Send(cmd);
            }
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

        static void Apply()
        {
            var ribbon = ComponentManager.Ribbon;
            var tab = ribbon?.Tabs.FirstOrDefault(t => Bare(t.Id) == "RBN_AGLB_TAB");
            var panel = tab?.Panels.FirstOrDefault(p => p.Source != null
                && (Bare(p.Source.Id) == "RBN_AGLB_PANEL_MYCOMMANDS" || p.Source.Title == "My Commands" || p.Source.Title == "Mes commandes"));
            if (panel == null) return;
            var items = panel.Source.Items;
            var combo = items.OfType<RibbonCombo>().FirstOrDefault(i => i.Id == ListId);
            if (combo == null)
            {
                combo = new RibbonCombo { Id = ListId, Width = 190, ShowText = false, ToolTip = Texts.T("The command of yours that Run sends to the Assistant", "Votre commande qu'Exécuter envoie à l'Assistant") };
                combo.CurrentChanged += (s, a) =>
                {
                    if (!_filling && combo.Current is RibbonButton b && b.Text != null) MyCommands.Choose(b.Text);
                };
                items.Add(combo);
                items.Add(Run());
                _dirty = true;
            }
            _combo = combo;
            if (_dirty) Fill();
        }

        static void Fill()
        {
            _dirty = false;
            _filling = true;
            try
            {
                _combo.Items.Clear();
                var l = MyCommands.List(out var cur);
                RibbonButton current = null;
                foreach (var c in l)
                {
                    var b = new RibbonButton { Text = c.Name, ShowText = true, ToolTip = c.Text };
                    _combo.Items.Add(b);
                    if (c.Name == cur) current = b;
                }
                if (l.Count == 0) _combo.Items.Add(current = new RibbonButton { Text = Texts.T("(none: Edit to write one)", "(aucune : Modifier pour en écrire une)"), ShowText = true, IsEnabled = false });
                _combo.Current = current ?? _combo.Items.FirstOrDefault();
            }
            finally { _filling = false; }
        }

        static RibbonSplitButton Run()
        {
            var h = new Handler();
            RibbonButton B(string text, string cmd) => new RibbonButton
            {
                Text = text, ShowText = true, CommandHandler = h, CommandParameter = cmd,
                Size = RibbonItemSize.Standard, Orientation = System.Windows.Controls.Orientation.Horizontal,
            };
            var split = new RibbonSplitButton
            {
                Id = RunId,
                Text = Texts.T("Run", "Exécuter"),
                ShowText = true,
                Size = RibbonItemSize.Large,
                Orientation = System.Windows.Controls.Orientation.Vertical,
                IsSplit = true,
                IsSynchronizedWithCurrentItem = false,
                ListStyle = RibbonSplitButtonListStyle.List,
                LargeImage = Image("Run_32.png"),
                Image = Image("Run_16.png"),
                ToolTip = Texts.T("Runs the command chosen in the list: on the selection, the current space, the drawing or the project.", "Exécute la commande choisie dans la liste : sur la sélection, l'espace courant, le dessin ou le projet."),
            };
            split.Items.Add(B(MyCommands.ScopeName(Scope.Selection), "AGLBRUNSELECTION"));
            split.Items.Add(B(MyCommands.ScopeName(Scope.Space), "AGLBRUNSPACE"));
            split.Items.Add(B(MyCommands.ScopeName(Scope.Drawing), "AGLBRUNDRAWING"));
            split.Items.Add(B(MyCommands.ScopeName(Scope.Project), "AGLBRUNPROJECT"));
            split.Current = split.Items[0];
            return split;
        }

        // An icon kept in the DLL (the Run icon of Installer/Ribbon/icons).
        static BitmapImage Image(string name)
        {
            try
            {
                var s = typeof(MyRibbon).Assembly.GetManifestResourceStream("AggioLabs.Assistant.AutoCAD." + name);
                if (s == null) return null;
                var img = new BitmapImage();
                img.BeginInit();
                img.StreamSource = s;
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.EndInit();
                img.Freeze();
                return img;
            }
            catch { return null; }
        }

        static string Bare(string id) => id == null ? null : id.Substring(id.LastIndexOf('.') + 1);
    }
}
