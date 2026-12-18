// TestUser.cs - AggioLabs.Assistant.AutoCAD.Tests: the user who answers the cards in a test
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
// The host of AutoCAD as the plug-in gave it to the core (CoreHost.Current), every member
// passed to it, but the card: Ask keeps the card and answers what the case asked (allow or
// deny), as the user would click it in the palette. Everything else stays as it is: the
// refusals before any card (Refuse), the card itself (Summary), the drawing approved (Target),
// the change in one undo group. Put in place by the bench only, in an AutoCAD started for
// the tests, and given back at the end (Cases.All): the plug-in itself never has it.

using System;
using System.Collections.Generic;
using System.Windows;
using AggioLabs.Assistant.Core;

namespace AggioLabs.Assistant.AutoCAD.Tests
{
    sealed class TestUser : IHost, IHostView
    {
        readonly IHost _h;
        IHostView V => _h as IHostView;

        // The answer to the next cards: "allow", "deny"...
        public string Answer = "allow";
        // The cards asked, in order.
        public readonly List<Card> Cards = new List<Card>();
        // Something to do while a card waits (a case that switches the drawing).
        public Action OnAsk;

        public TestUser(IHost real) { _h = real; }

        public IHost Real => _h;

        public string Ask(Card c)
        {
            lock (Cards) Cards.Add(c);
            OnAsk?.Invoke();
            return Answer;
        }

        public int CardCount { get { lock (Cards) return Cards.Count; } }
        public Card LastCard { get { lock (Cards) return Cards.Count == 0 ? null : Cards[Cards.Count - 1]; } }

        public string ServerName => _h.ServerName;
        public string TokenVariable => _h.TokenVariable;
        public string Workspace => _h.Workspace;
        public List<ToolSpec> Tools() => _h.Tools();
        public object Call(string name, Dictionary<string, object> args, string useId) => _h.Call(name, args, useId);
        public string Refuse(string tool) => _h.Refuse(tool);
        public Card Summary(string tool, Dictionary<string, object> input) => _h.Summary(tool, input);
        public object Target() => _h.Target();
        public string Prompt() => _h.Prompt();
        public void Say(string msg) => _h.Say(msg);

        public string Welcome => V?.Welcome ?? "";
        public ResourceDictionary[] Theme(bool dark) => V?.Theme(dark);
        public bool Dark() => V != null && V.Dark();
        public List<Toggle> Toggles() => V?.Toggles() ?? new List<Toggle>();
        public void OpenDocs() => V?.OpenDocs();
    }
}
