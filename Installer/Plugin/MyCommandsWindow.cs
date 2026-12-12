// MyCommandsWindow.cs - AggioLabs.Assistant.AutoCAD: the window where the user writes, saves
// and runs their own commands of the Assistant (MyCommands.cs)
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
// Aga-MyCommands (Edit, on the My Commands panel): the commands on the left, the one chosen on
// the right (its name, its request), New, Save, Delete, then Run on a scope. The command chosen
// here is the current one of the list of the ribbon. In French or English after AutoCAD, in the
// colours of the palette (Look).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioLabs.Assistant.AutoCAD
{
    sealed class MyCommandsWindow : Window
    {
        static MyCommandsWindow _open;

        public static void Open()
        {
            if (_open != null) { _open.Activate(); return; }
            _open = new MyCommandsWindow();
            _open.Closed += (s, e) => _open = null;
            AcApp.ShowModelessWindow(_open);
        }

        readonly ListBox _list = new ListBox { MinWidth = 170 };
        readonly TextBox _name = new TextBox();
        readonly TextBox _text = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 150, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        readonly ComboBox _scope = new ComboBox { MinWidth = 160 };
        List<MyCommand> _cmds;
        bool _showing;

        MyCommandsWindow()
        {
            Title = Texts.T("AggioAssistant - My Commands", "AggioAssistant - Mes commandes");
            Width = 640;
            Height = 400;
            MinWidth = 480;
            MinHeight = 320;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 12.5;
            Look.Apply(this, Palette.Dark());
            SetResourceReference(BackgroundProperty, "Dyl.Back");
            SetResourceReference(ForegroundProperty, "Dyl.Text");

            var root = new DockPanel { Margin = new Thickness(12) };

            // bottom: Run on [scope], Open Docs, Close
            var bottom = new DockPanel { Margin = new Thickness(0, 10, 0, 0), LastChildFill = false };
            foreach (Scope s in Enum.GetValues(typeof(Scope))) _scope.Items.Add(MyCommands.ScopeName(s));
            _scope.SelectedIndex = 0;
            var run = new Button { Content = Texts.T("Run", "Exécuter"), Padding = new Thickness(14, 2, 14, 2), Margin = new Thickness(6, 0, 0, 0) };
            run.Click += (s, e) => Run();
            var help = new Button { Content = Texts.T("Open Docs", "Ouvrir l'aide"), Padding = new Thickness(10, 2, 10, 2), Margin = new Thickness(0, 0, 6, 0) };
            help.Click += (s, e) => { try { Help.Open(); } catch { } };
            var close = new Button { Content = Texts.T("Close", "Fermer"), Padding = new Thickness(14, 2, 14, 2), IsCancel = true };
            close.Click += (s, e) => Close();
            DockPanel.SetDock(_scope, Dock.Left);
            DockPanel.SetDock(run, Dock.Left);
            DockPanel.SetDock(close, Dock.Right);
            DockPanel.SetDock(help, Dock.Right);
            bottom.Children.Add(_scope);
            bottom.Children.Add(run);
            bottom.Children.Add(close);
            bottom.Children.Add(help);
            DockPanel.SetDock(bottom, Dock.Bottom);
            root.Children.Add(bottom);

            // left: the list, New, Delete
            var left = new DockPanel { Margin = new Thickness(0, 0, 10, 0) };
            var lb = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            var add = new Button { Content = Texts.T("New", "Nouvelle"), Padding = new Thickness(10, 2, 10, 2) };
            add.Click += (s, e) => New();
            var del = new Button { Content = Texts.T("Delete", "Supprimer"), Padding = new Thickness(10, 2, 10, 2), Margin = new Thickness(6, 0, 0, 0) };
            del.Click += (s, e) => Delete();
            lb.Children.Add(add);
            lb.Children.Add(del);
            DockPanel.SetDock(lb, Dock.Bottom);
            left.Children.Add(lb);
            left.Children.Add(_list);
            _list.SelectionChanged += (s, e) => Show();
            DockPanel.SetDock(left, Dock.Left);
            root.Children.Add(left);

            // right: name, request, Save
            var right = new DockPanel();
            var top = new StackPanel();
            top.Children.Add(Label(Texts.T("Name", "Nom")));
            top.Children.Add(_name);
            top.Children.Add(Label(Texts.T("Request to the Assistant", "Demande à l'Assistant")));
            DockPanel.SetDock(top, Dock.Top);
            right.Children.Add(top);
            var save = new Button { Content = Texts.T("Save", "Enregistrer"), Padding = new Thickness(14, 2, 14, 2), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 6, 0, 0) };
            save.Click += (s, e) => Save();
            DockPanel.SetDock(save, Dock.Bottom);
            right.Children.Add(save);
            right.Children.Add(_text);
            root.Children.Add(right);

            Content = root;
            Load(null);
        }

        static TextBlock Label(string text)
        {
            var t = new TextBlock { Text = text, Margin = new Thickness(0, 4, 0, 3) };
            t.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.Muted");
            return t;
        }

        void Load(string select)
        {
            _showing = true;
            _cmds = MyCommands.List(out var cur);
            _list.Items.Clear();
            foreach (var c in _cmds) _list.Items.Add(c.Name);
            var name = select ?? cur;
            _list.SelectedIndex = Math.Max(_cmds.FindIndex(c => c.Name == name), _cmds.Count > 0 ? 0 : -1);
            _showing = false;
            Show();
        }

        void Show()
        {
            if (_showing) return;
            var c = _list.SelectedIndex >= 0 ? _cmds[_list.SelectedIndex] : null;
            _name.Text = c?.Name ?? "";
            _text.Text = c?.Text ?? "";
            if (c != null) MyCommands.Choose(c.Name);
        }

        void New()
        {
            _list.SelectedIndex = -1;
            _name.Text = "";
            _text.Text = "";
            _name.Focus();
        }

        // The command written, under its name: a new one, or the one chosen, renamed.
        MyCommand Save()
        {
            var name = _name.Text.Trim();
            if (name == "" || _text.Text.Trim() == "")
            {
                MessageBox.Show(this, Texts.T("Give the command a name and a request.", "Donnez un nom et une demande à la commande."), Title);
                return null;
            }
            var l = MyCommands.List();
            var was = _list.SelectedIndex >= 0 ? _cmds[_list.SelectedIndex].Name : null;
            var c = l.FirstOrDefault(x => x.Name == (was ?? name)) ?? l.FirstOrDefault(x => x.Name == name);
            if (c == null) l.Add(c = new MyCommand());
            if (was != null && was != name && l.Any(x => x != c && x.Name == name)) l.RemoveAll(x => x != c && x.Name == name);
            c.Name = name;
            c.Text = _text.Text.Trim();
            MyCommands.Save(l, name);
            Load(name);
            return c;
        }

        void Delete()
        {
            if (_list.SelectedIndex < 0) return;
            var name = _cmds[_list.SelectedIndex].Name;
            if (MessageBox.Show(this, Texts.T("Delete " + name + "?", "Supprimer " + name + " ?"), Title, MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            var l = MyCommands.List();
            l.RemoveAll(x => x.Name == name);
            MyCommands.Save(l, l.FirstOrDefault()?.Name);
            Load(null);
        }

        // Run what is written (saved first), on the scope chosen: by its command, so that the
        // selection is asked in the drawing.
        void Run()
        {
            var c = Save();
            if (c == null) return;
            var cmd = new[] { "Aga-RunSelection", "Aga-RunSpace", "Aga-RunDrawing", "Aga-RunProject" }[Math.Max(0, _scope.SelectedIndex)];
            MyRibbon.Send(cmd);
        }
    }
}
