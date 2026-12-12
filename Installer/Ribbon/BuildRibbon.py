# BuildRibbon.py - build the ribbon of AggioAssistant for AutoCAD:
# Contents\Resources\AggioAssistant.cuix and its translations
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
#   python Installer/Ribbon/BuildRibbon.py [--addins]
#
# A partial CUIx of its own menu group (AGGIOASSISTANT: two CUIx of the same menu group
# never load together, so it never crosses the DynALisp one), loaded by its component of
# PackageContents.xml. Its file is named after its menu group (AggioAssistant.cuix):
# named otherwise, AutoCAD never loaded it from the bundle (tried in AutoCAD Architecture 2027).
#
# As the DynALisp tab: an **AggioAssistant tab** of its own (RBN_AGLB_TAB, WorkspaceBehavior
# MergeOrAddTab, so AutoCAD adds it to the workspaces of its main CUIx), one panel per value of
# the Panel column of Ribbon.csv, its buttons in their order: the command, its label, its
# tooltip, its icon (Installer\Ribbon\icons\<Icon>_16.png and _32.png, stored in the CUIx) and its
# size (Large or Small). With --addins, the same buttons go in one panel, AggioAssistant, on the
# Add-ins tab of AutoCAD (alias ID_ADDINSTAB), as the Autodesk App Store may ask.
#
# The CUIx is in English. The texts of another language are in Ribbon.<code>.csv (Key;Name;
# Description: Tab, Panel:<panel>, or a command), written by the UID and English text of each item in
# Contents\Resources\AggioAssistant.Ribbon.<code>.csv, which the plug-in puts on the tab in
# the language of the AutoCAD installed (Ribbon.cs). A new button gets its row in each
# Ribbon.<code>.csv in the same change; the script warns about a text missing.
#
# The parts that hold nothing (Header.cui, the empty roots) are copied from
# Installer\Ribbon\parts. Never edit the CUIx in the CUI editor: change Ribbon.csv and run this
# script again (CI runs it on a work branch and commits what changed). Needs Python 3 only.

import csv
import datetime
import glob
import os
import sys
import zipfile
from xml.sax.saxutils import escape

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
RES = os.path.join(REPO, 'Contents', 'Resources')
CUIX = os.path.join(RES, 'AggioAssistant.cuix')

MENUGROUP = 'AGGIOASSISTANT'
TAB = 'AggioAssistant'
REV = '<ModifiedRev MajorVersion="24" MinorVersion="1" UserVersion="1" />'
ADDINS = '--addins' in sys.argv[1:]

WARNING = '''<!--
Warning! This file is written by Installer/Ribbon/BuildRibbon.py of AggioAssistant-forAutocad.bundle.
Do not edit it in the Customize User Interface dialog: change Ribbon.csv and run BuildRibbon.py again.
-->'''
WARNINGS = []


def attr(s):
    return escape(s, {'"': '&quot;'})


def part(root):
    return ('<?xml version="1.0"?>\r\n' + WARNING.replace('\n', '\r\n') + '\r\n' + root.replace('\n', '\r\n') + '\r\n').encode('utf-8')


def rows(path):
    with open(path, encoding='utf-8-sig', newline='') as f:
        return [r for r in csv.DictReader(f, delimiter=';') if any((v or '').strip() for v in r.values())]


def uid_of(command):
    # the part of a UID named after a command: Aga-FixText -> AGAFIXTEXT (the UIDs keep AGLB_)
    return command.upper().replace('-', '')


def key(name):
    return ''.join(c for c in name.upper() if c.isalnum())


BUTTONS = rows(os.path.join(HERE, 'Ribbon.csv'))


def panels():
    """[(panel, [rows])] in the order of Ribbon.csv, or one panel with --addins."""
    if ADDINS:
        return [(TAB, BUTTONS)]
    out = []
    for b in BUTTONS:
        if not out or out[-1][0] != b['Panel']:
            out.append((b['Panel'], []))
        out[-1][1].append(b)
    return out


def build():
    macros, images, sources, refs = [], {}, [], []
    for b in BUTTONS:
        cmd, icon = uid_of(b['Command']), b['Icon']
        small, large = 'AGLB_%s_16.png' % icon.upper(), 'AGLB_%s_32.png' % icon.upper()
        for name, size in ((small, 16), (large, 32)):
            with open(os.path.join(HERE, 'icons', '%s_%d.png' % (icon, size)), 'rb') as f:
                images[name] = f.read()
        macros.append('\n'.join([
            '    <MenuMacro UID="MM_AGLB_%s">' % cmd,
            '      <Macro type="Any">',
            '        <Revision MajorVersion="16" MinorVersion="2" UserVersion="1" />',
            '        ' + REV,
            '        <Name xlate="true" UID="XLS_AGLB_MM_%s">%s</Name>' % (cmd, escape(b['Name'])),
            '        <Command>%s</Command>' % escape('^C^C' + b['Command']),
            '        <HelpString xlate="true" UID="XLS_AGLB_HS_%s">%s</HelpString>' % (cmd, escape(b['Description'])),
            '        <SmallImage Name="%s" />' % small,
            '        <LargeImage Name="%s" />' % large,
            '      </Macro>',
            '    </MenuMacro>']))
    for name, items in panels():
        uid = 'RBN_AGLB_PANEL_' + key(name)
        buttons = []
        for b in items:
            cmd = uid_of(b['Command'])
            style = 'SmallWithText' if (b.get('Size') or '').strip().lower() == 'small' else 'LargeWithText'
            buttons.append('\n'.join([
                '        <RibbonCommandButton UID="RBN_AGLB_CMD_%s" Id="AcRibbonCommandButton" Text="%s" '
                'ButtonStyle="%s" MenuMacroID="MM_AGLB_%s" KeyTip="">' % (cmd, attr(b['Name']), style, cmd),
                '          <TooltipTitle xlate="true" UID="XLS_AGLB_TT_%s">%s</TooltipTitle>' % (cmd, escape(b['Name'])),
                '          ' + REV,
                '        </RibbonCommandButton>']))
        sources.append('\n'.join(
            ['    <RibbonPanelSource UID="%s" Text="%s" HiddenInEditor="false">' % (uid, attr(name)),
             '      ' + REV,
             '      <Name xlate="true" UID="XLS_%s">%s</Name>' % (uid[4:], escape(name)),
             '      <RibbonRow UID="RBN_AGLB_ROW_%s">' % key(name),
             '        ' + REV] + buttons + ['      </RibbonRow>', '    </RibbonPanelSource>']))
        refs.append('      <RibbonPanelSourceReference UID="RBN_AGLB_REF_%s" PanelId="%s" ResizeStyle="Default">\n'
                    '        %s\n      </RibbonPanelSourceReference>' % (key(name), uid, REV))
    if ADDINS:
        tab = ['    <RibbonTabSource Text="Add-ins" UID="RBN_AGLB_TAB_ADDINS" KeyTip="" WorkspaceBehavior="MergeOrAddTab">',
               '      ' + REV,
               '      <Name xlate="true" UID="XLS_AGLB_TAB_ADDINS">Add-ins</Name>',
               '      <Alias>ID_ADDINSTAB</Alias>']
    else:
        # WorkspaceBehavior: the tab of a partial CUIx is added to the workspaces of the main
        # CUIx (without it, it is never shown nor offered in Show Tabs):
        tab = ['    <RibbonTabSource Text="%s" UID="RBN_AGLB_TAB" KeyTip="AG" WorkspaceBehavior="MergeOrAddTab">' % attr(TAB),
               '      ' + REV,
               '      <Name xlate="true" UID="XLS_AGLB_TAB">%s</Name>' % escape(TAB)]
    menugroup = '\n'.join(
        ['<MenuGroup xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" '
         'Name="%s" DisplayName="%s">' % (MENUGROUP, MENUGROUP),
         '  <MacroGroup Name="AggioAssistant">'] + macros + ['  </MacroGroup>', '</MenuGroup>'])
    ribbon = '\n'.join(
        ['<RibbonRoot>',
         '  <RibbonPanelSourceCollection xmlns:xsd="http://www.w3.org/2001/XMLSchema" '
         'xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">']
        + sources
        + ['  </RibbonPanelSourceCollection>', '  <RibbonTabSourceCollection>']
        + tab + refs
        + ['    </RibbonTabSource>', '  </RibbonTabSourceCollection>', '</RibbonRoot>'])
    popmenus = '<PopMenuRoot xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" />'
    return {'MenuGroup.cui': part(menugroup), 'RibbonRoot.cui': part(ribbon), 'PopMenuRoot.cui': part(popmenus)}, images


def translations():
    """Contents\\Resources\\AggioAssistant.Ribbon.<code>.csv from each Ribbon.<code>.csv:
    Id;English;Text;Description, by the UID of the tab, of each panel and of each button (the
    plug-in finds an item by its UID, or by its English text when AutoCAD gave it another id)."""
    for path in sorted(glob.glob(os.path.join(HERE, 'Ribbon.*.csv'))):
        code = os.path.basename(path).split('.')[1]
        tr = {r['Key'].strip().upper(): r for r in rows(path)}
        out = ['Id;English;Text;Description']

        def add(uid, k, english):
            r = tr.get(k.upper())
            if not r or not (r.get('Name') or '').strip():
                WARNINGS.append('No %s text for %s in Ribbon.%s.csv.' % (code, k, code))
                return
            out.append('%s;%s;%s;%s' % (uid, english, r['Name'].strip(), (r.get('Description') or '').strip()))
        if not ADDINS:
            add('RBN_AGLB_TAB', 'Tab', TAB)
        for name, _ in panels():
            if not ADDINS:
                add('RBN_AGLB_PANEL_' + key(name), 'Panel:' + name, name)
        for b in BUTTONS:
            add('RBN_AGLB_CMD_' + uid_of(b['Command']), b['Command'], b['Name'])
        target = os.path.join(RES, 'AggioAssistant.Ribbon.%s.csv' % code)
        text = '\ufeff' + '\n'.join(out) + '\n'
        old = None
        if os.path.exists(target):
            with open(target, encoding='utf-8', newline='') as f:
                old = f.read()
        if old != text:
            with open(target, 'w', encoding='utf-8', newline='') as f:
                f.write(text)
            print('Wrote %s.' % target)


def write(generated, images):
    parts = dict(generated)
    for n in os.listdir(os.path.join(HERE, 'parts')):
        if n.endswith('.cui') and n not in parts:
            with open(os.path.join(HERE, 'parts', n), 'rb') as f:
                parts[n] = f.read()
    parts = sorted(parts.items(), key=lambda p: p[0].lower())
    imgs = sorted(images.items())
    bom = '﻿'
    ctypes = (bom + '<?xml version="1.0" encoding="utf-8"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/'
              'content-types"><Default Extension="cui" ContentType="text/xml" /><Default Extension="rels" ContentType='
              '"application/vnd.openxmlformats-package.relationships+xml" /><Default Extension="png" ContentType='
              '"image/png" /><Default Extension="xml" ContentType="text/xml" /></Types>')
    rels = [bom + '<?xml version="1.0" encoding="utf-8"?><Relationships xmlns="http://schemas.openxmlformats.org/'
            'package/2006/relationships">']
    for i, (n, _) in enumerate(parts):
        rels.append('<Relationship Type="CUI" Target="/%s" Id="R%016x" />' % (n, 0xa61b000000000000 + i))
    for i, (n, _) in enumerate(imgs):
        rels.append('<Relationship Type="Image" Target="/%s" Id="R%016x" />' % (n, 0xa61c000000000000 + i))
    rels.append('</Relationships>')
    now = datetime.datetime.now().astimezone().isoformat(timespec='microseconds')
    info = [bom + '<?xml version="1.0" encoding="utf-8"?>', '<MenuPackageParts>']
    for n, _ in parts + imgs:
        info.append('  <PartData PartData_Name="/%s" PartData_Modified="%s" />' % (n, now))
    info += ['  <PartData PartData_Name="/VirtualMNRRoot" PartData_Modified="%s" />' % now,
             '  <PartData PartData_Name="/Menu_Package_Info.xml" PartData_Modified="%s" />' % now,
             '</MenuPackageParts>']
    # Written only when a part or an image changed: the dates it holds would make another
    # CUIx at each run, and CI commits the CUIx when it changes.
    if os.path.exists(CUIX):
        try:
            with zipfile.ZipFile(CUIX) as z:
                same = (sorted(n for n in z.namelist() if n.endswith(('.cui', '.png'))) ==
                        sorted(n for n, _ in parts + imgs) and
                        all(z.read(n) == data for n, data in parts + imgs) and
                        z.read('_rels/.rels') == ''.join(rels).encode('utf-8'))
        except (zipfile.BadZipFile, KeyError):
            same = False
        if same:
            print('%s is up to date.' % CUIX)
            return
    os.makedirs(os.path.dirname(CUIX), exist_ok=True)
    tmp = CUIX + '.tmp'
    with zipfile.ZipFile(tmp, 'w', zipfile.ZIP_DEFLATED) as z:
        z.writestr('[Content_Types].xml', ctypes.encode('utf-8'))
        z.writestr('_rels/.rels', ''.join(rels).encode('utf-8'))
        for n, data in parts:
            z.writestr(n, data)
        for n, data in imgs:
            z.writestr(n, data)
        z.writestr('Menu_Package_Info.xml', '\r\n'.join(info).encode('utf-8'))
    os.replace(tmp, CUIX)
    print('Wrote %s: %d buttons, %d images%s.' % (CUIX, len(BUTTONS), len(imgs), ', on the Add-ins tab' if ADDINS else ''))


if __name__ == '__main__':
    write(*build())
    translations()
    for w in WARNINGS:
        print('Warning: ' + w)
