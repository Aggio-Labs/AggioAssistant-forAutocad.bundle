// Bubbles.cs - AggioLabs.Assistant.AutoCAD: opens the bubble diagram of Aggio Labs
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
// The bubble diagram (Organigramme a bulles) is a web tool of its own, in its own repository
// (Aggio-Labs/AggioBubbles), independent of the plug-in: AGLBBUBBLES and its button only open
// its page in the default browser. Its projects stay in that browser.

using System.Diagnostics;

namespace AggioLabs.Assistant.AutoCAD
{
    static class Bubbles
    {
        public const string Url = "https://aggio-labs.github.io/AggioBubbles/";

        public static void Open() => Process.Start(new ProcessStartInfo(Url) { UseShellExecute = true });
    }
}
