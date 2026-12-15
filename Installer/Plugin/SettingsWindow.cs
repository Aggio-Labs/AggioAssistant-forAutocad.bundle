// SettingsWindow.cs - AggioLabs.Assistant.AutoCAD: the settings of AggioAssistant in one
// window, and the choice of the mode in the palette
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
// Aga-Settings (the Settings button of the ribbon, and the Settings button of the palette)
// shows every setting of the Assistant in one window: the mode (Ask each change, Auto, Auto
// with plan), Auto Lisp, Allow Lisp, Allow external agents, then the help. Each choice is saved at once (Settings.cs),
// as the menu of the palette does, and what changes it elsewhere is shown when the window is
// shown again. In the language of the AutoCAD installed (French or English), in the colours of
// the palette (the theme the host gives, else plain colours).
//
// ModeBar is the line on top of the palette: the mode, chosen there too, and the Settings
// button; Palette.Refresh shows a mode changed by a command or the menu.

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioLabs.Assistant.AutoCAD
{
    static class Texts
    {
        public static string T(string english, string french) => Ribbon.Language() == "fr" ? french : english;

        public static string[] Modes => new[]
        {
            T("Ask each change", "Demander chaque changement"),
            T("Auto", "Auto"),
            T("Auto with plan", "Auto avec plan"),
        };
    }

    // The colours of the palette for a window of the plug-in: the theme of the host, else the
    // plain colours of the core (Dyl.Back, Surface, Text, Muted, Border).
    static class Look
    {
        public static void Apply(FrameworkElement e, bool dark)
        {
            var md = e.Resources.MergedDictionaries;
            md.Clear();
            ResourceDictionary[] dicts = null;
            try { dicts = (Aggio.Host as AutoCadHost)?.Theme(dark); } catch { }
            if (dicts != null && dicts.Length > 0) { foreach (var d in dicts) md.Add(d); return; }
            var c = dark
                ? new Dictionary<string, string> { ["Back"] = "#252A32", ["Surface"] = "#313844", ["Text"] = "#E6EAF0", ["Muted"] = "#A3ADBC", ["Border"] = "#3C4452" }
                : new Dictionary<string, string> { ["Back"] = "#E9ECEF", ["Surface"] = "#FFFFFF", ["Text"] = "#1F2933", ["Muted"] = "#5F6B7A", ["Border"] = "#D5DAE0" };
            var r = new ResourceDictionary();
            foreach (var kv in c) r["Dyl." + kv.Key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(kv.Value));
            md.Add(r);
        }

        public static TextBlock Note(string text)
        {
            var t = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(20, 0, 0, 10), FontSize = 11.5 };
            t.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.Muted");
            return t;
        }
    }

    static class Aggio
    {
        public static AggioLabs.Assistant.Core.IHost Host => AggioLabs.Assistant.Core.CoreHost.Current;
    }

    // The line on top of the palette: Mode [Ask each change | Auto | Auto with plan], Settings.
    sealed class ModeBar : DockPanel
    {
        readonly ComboBox _mode = new ComboBox { MinWidth = 150 };
        bool _showing;

        public ModeBar()
        {
            Margin = new Thickness(8, 6, 8, 0);
            LastChildFill = false;
            SetResourceReference(BackgroundProperty, "Dyl.Back");
            var label = new TextBlock { Text = Texts.T("Mode", "Mode"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
            label.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.Text");
            foreach (var m in Texts.Modes) _mode.Items.Add(m);
            _mode.ToolTip = Texts.T(
                "Auto: the changes and the AutoCAD commands go through without asking, each one said on the command line and undone by one U. Auto with plan: the plan is approved first, on one card.",
                "Auto : les changements et les commandes AutoCAD passent sans demander, chacun dit sur la ligne de commande et annulé d'un U. Auto avec plan : le plan est d'abord approuvé, sur une carte.");
            _mode.SelectionChanged += (s, e) => { if (!_showing && _mode.SelectedIndex >= 0) Auto.Set(_mode.SelectedIndex); };
            var settings = new Button { Content = Texts.T("Settings", "Réglages"), Margin = new Thickness(6, 0, 0, 0), Padding = new Thickness(8, 1, 8, 1) };
            settings.Click += (s, e) => SettingsWindow.Open();
            SetDock(label, Dock.Left);
            SetDock(_mode, Dock.Left);
            SetDock(settings, Dock.Right);
            Children.Add(label);
            Children.Add(_mode);
            Children.Add(settings);
            Refresh();
        }

        public void Refresh()
        {
            _showing = true;
            _mode.SelectedIndex = Settings.AutoMode;
            _showing = false;
        }
    }

    sealed class SettingsWindow : Window
    {
        static SettingsWindow _open;

        public static void Open()
        {
            if (_open != null)
            {
                _open.Refresh();
                _open.Activate();
                return;
            }
            _open = new SettingsWindow();
            _open.Closed += (s, e) => _open = null;
            AcApp.ShowModelessWindow(_open);
        }

        readonly RadioButton[] _modes = new RadioButton[3];
        readonly CheckBox _autoLisp = new CheckBox();
        readonly CheckBox _allowLisp = new CheckBox();
        readonly CheckBox _agents = new CheckBox();
        bool _showing;

        SettingsWindow()
        {
            Title = Texts.T("AggioAssistant - Settings", "AggioAssistant - Réglages");
            Width = 440;
            SizeToContent = SizeToContent.Height;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 12.5;
            Look.Apply(this, Palette.Dark());
            SetResourceReference(BackgroundProperty, "Dyl.Back");
            SetResourceReference(ForegroundProperty, "Dyl.Text");

            var p = new StackPanel { Margin = new Thickness(16) };
            p.Children.Add(Heading(Texts.T("Changes to the drawing", "Changements au dessin")));
            var notes = new[]
            {
                Texts.T("Each change is shown on a card: Allow or Deny.", "Chaque changement est montré sur une carte : Allow ou Deny."),
                Texts.T("The changes and the AutoCAD commands go through without asking, each one said on the command line and undone by one U. The title of the palette says Auto.", "Les changements et les commandes AutoCAD passent sans demander, chacun dit sur la ligne de commande et annulé d'un U. Le titre de la palette dit Auto."),
                Texts.T("The Assistant shows its plan first, on one card; once allowed, the changes of that answer go through without asking.", "L'Assistant montre d'abord son plan, sur une carte ; une fois accepté, les changements de cette réponse passent sans demander."),
            };
            for (int i = 0; i < 3; i++)
            {
                int mode = i;
                _modes[i] = new RadioButton { Content = Texts.Modes[i], GroupName = "mode", Margin = new Thickness(0, 4, 0, 2) };
                _modes[i].SetResourceReference(ForegroundProperty, "Dyl.Text");
                _modes[i].Checked += (s, e) => { if (!_showing) Auto.Set(mode); };
                p.Children.Add(_modes[i]);
                p.Children.Add(Look.Note(notes[i]));
            }

            p.Children.Add(Heading(Texts.T("AutoLISP", "AutoLISP")));
            Check(p, _allowLisp, Texts.T("Allow Lisp", "Autoriser Lisp"),
                Texts.T("Lets the Assistant run AutoLISP, each code shown whole and approved on its card. Off when installed.", "Permet à l'Assistant d'exécuter de l'AutoLISP, chaque code montré en entier et approuvé sur sa carte. Désactivé à l'installation."),
                on =>
                {
                    Settings.AllowLisp = on;
                    Bridge.Say(on ? "\nAllow Lisp on: the Assistant may run AutoLISP, each code approved in its palette." : "\nAllow Lisp off.");
                });
            Check(p, _autoLisp, Texts.T("Auto Lisp", "Auto Lisp"),
                Texts.T("In the Auto mode, AutoLISP goes through without asking too (with Allow Lisp on).", "En mode auto, l'AutoLISP passe aussi sans demander (avec Autoriser Lisp)."),
                on =>
                {
                    Settings.AutoLisp = on;
                    Bridge.Say(on ? "\nAuto Lisp on: in the Auto mode, AutoLISP runs without asking (with Allow Lisp on)." : "\nAuto Lisp off: AutoLISP is asked each time.");
                });

            p.Children.Add(Heading(Texts.T("External agents", "Agents externes")));
            Check(p, _agents, Texts.T("Allow external agents", "Autoriser les agents externes"),
                Texts.T("Lets an agent of a project folder (Claude Code, Codex) ask to work in AutoCAD: each connection and each change approved in the palette (Aga-Connect). Off when installed.",
                        "Permet à un agent d'un dossier de projet (Claude Code, Codex) de demander à travailler dans AutoCAD : chaque connexion et chaque changement approuvés dans la palette (Aga-Connect). Désactivé à l'installation."),
                on => Agents.Set(on));

            var buttons = new DockPanel { Margin = new Thickness(0, 12, 0, 0), LastChildFill = false };
            var help = new Button { Content = Texts.T("Open Docs", "Ouvrir l'aide"), Padding = new Thickness(10, 2, 10, 2) };
            help.Click += (s, e) => { try { Help.Open(); } catch { } };
            var close = new Button { Content = Texts.T("Close", "Fermer"), Padding = new Thickness(14, 2, 14, 2), IsCancel = true, IsDefault = true };
            close.Click += (s, e) => Close();
            DockPanel.SetDock(help, Dock.Left);
            DockPanel.SetDock(close, Dock.Right);
            buttons.Children.Add(help);
            buttons.Children.Add(close);
            p.Children.Add(buttons);
            Content = p;
            Refresh();
        }

        public void Refresh()
        {
            _showing = true;
            _modes[Math.Max(0, Math.Min(2, Settings.AutoMode))].IsChecked = true;
            _allowLisp.IsChecked = Settings.AllowLisp;
            _autoLisp.IsChecked = Settings.AutoLisp;
            _autoLisp.IsEnabled = Settings.AllowLisp;
            _agents.IsChecked = Agents.Allowed;
            _showing = false;
        }

        // The settings changed elsewhere (a command, the palette), shown in the window open:
        public static void RefreshOpen()
        {
            try { _open?.Refresh(); } catch { }
        }

        static TextBlock Heading(string text)
        {
            var t = new TextBlock { Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 4) };
            t.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.Text");
            return t;
        }

        void Check(StackPanel p, CheckBox c, string label, string note, Action<bool> set)
        {
            c.Content = label;
            c.Margin = new Thickness(0, 4, 0, 2);
            c.SetResourceReference(ForegroundProperty, "Dyl.Text");
            c.Click += (s, e) =>
            {
                if (_showing) return;
                set(c.IsChecked == true);
                Refresh();
            };
            p.Children.Add(c);
            p.Children.Add(Look.Note(note));
        }
    }
}
