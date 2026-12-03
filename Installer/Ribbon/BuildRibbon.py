# BuildRibbon.py - build the ribbon of Aggio Assistant for AutoCAD:
# Contents\Resources\AggioLabsAssistant.cuix
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
#   python Installer/Ribbon/BuildRibbon.py
#
# A partial CUIx of its own menu group (AGGIOLABSASSISTANT: two CUIx of the same menu group
# never load together, so it never crosses the DynALisp one), loaded by its component of
# PackageContents.xml. Its file is named after its menu group (AggioLabsAssistant.cuix):
# named otherwise, AutoCAD never loaded it from the bundle (tried in AutoCAD Architecture 2027). It holds one panel, Aggio Assistant, put on the Add-ins tab of
# AutoCAD (the App Store asks a plug-in for a panel there, never a tab of its own): its tab
# carries the alias ID_ADDINSTAB and WorkspaceBehavior MergeOrAddTab, so AutoCAD merges it
# into its own Add-ins tab, or adds that tab where the workspace has none.
#
# Its buttons are BUTTONS below: the command, its label, its tooltip and its icon (Installer\Ribbon\icons,
# 16 and 32 px, stored in the CUIx). The parts that hold nothing (Header.cui, the empty
# roots) are copied from Installer\Ribbon\parts. Never edit the CUIx in the CUI editor: change this script
# and run it again (it is run by the build of the bundle too). Needs Python 3 only.

import datetime
import os
import zipfile
from xml.sax.saxutils import escape

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
CUIX = os.path.join(REPO, 'Contents', 'Resources', 'AggioLabsAssistant.cuix')

MENUGROUP = 'AGGIOLABSASSISTANT'
PANEL = 'Aggio Assistant'
REV = '<ModifiedRev MajorVersion="24" MinorVersion="1" UserVersion="1" />'

# (key, command of the macro, label, tooltip, icon of icons\)
BUTTONS = [
    ('ASSISTANT', '^C^CAGLBASSISTANT', 'Aggio Assistant',
     'Opens the palette of Aggio Assistant: ask Claude about AutoCAD, AutoLISP or the drawing.', 'Assistant'),
    ('HELP', '^C^CAGLBHELP', 'Help',
     'Opens the help of Aggio Assistant for AutoCAD.', 'Help'),
]

WARNING = '''<!--
Warning! This file is written by Installer/Ribbon/BuildRibbon.py of AggioAssistant-forAutocad.
Do not edit it in the Customize User Interface dialog: change BuildRibbon.py and run it again.
-->'''


def attr(s):
    return escape(s, {'"': '&quot;'})


def part(root):
    return ('<?xml version="1.0"?>\r\n' + WARNING.replace('\n', '\r\n') + '\r\n' + root.replace('\n', '\r\n') + '\r\n').encode('utf-8')


def build():
    macros, buttons, images = [], [], {}
    for n, (key, command, label, tip, icon) in enumerate(BUTTONS):
        small, large = 'AGLB_%s_16.png' % icon.upper(), 'AGLB_%s_32.png' % icon.upper()
        for name, size in ((small, 16), (large, 32)):
            with open(os.path.join(HERE, 'icons', '%s_%d.png' % (icon, size)), 'rb') as f:
                images[name] = f.read()
        macros.append('\n'.join([
            '    <MenuMacro UID="MM_AGLB_%s">' % key,
            '      <Macro type="Any">',
            '        <Revision MajorVersion="16" MinorVersion="2" UserVersion="1" />',
            '        ' + REV,
            '        <Name xlate="true" UID="XLS_AGLB_MM_%s">%s</Name>' % (key, escape(label)),
            '        <Command>%s</Command>' % escape(command),
            '        <HelpString xlate="true" UID="XLS_AGLB_HS_%s">%s</HelpString>' % (key, escape(tip)),
            '        <SmallImage Name="%s" />' % small,
            '        <LargeImage Name="%s" />' % large,
            '      </Macro>',
            '    </MenuMacro>']))
        buttons.append('\n'.join([
            '        <RibbonCommandButton UID="RBN_AGLB_CMD_%s" Id="AcRibbonCommandButton" Text="%s" '
            'ButtonStyle="LargeWithText" MenuMacroID="MM_AGLB_%s" KeyTip="">' % (key, attr(label), key),
            '          <TooltipTitle xlate="true" UID="XLS_AGLB_TT_%s">%s</TooltipTitle>' % (key, escape(label)),
            '          ' + REV,
            '        </RibbonCommandButton>']))
    menugroup = '\n'.join(
        ['<MenuGroup xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" '
         'Name="%s" DisplayName="%s">' % (MENUGROUP, MENUGROUP),
         '  <MacroGroup Name="AggioLabsAssistant">'] + macros + ['  </MacroGroup>', '</MenuGroup>'])
    ribbon = '\n'.join(
        ['<RibbonRoot>',
         '  <RibbonPanelSourceCollection xmlns:xsd="http://www.w3.org/2001/XMLSchema" '
         'xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">',
         '    <RibbonPanelSource UID="RBN_AGLB_PANEL" Text="%s" HiddenInEditor="false">' % attr(PANEL),
         '      ' + REV,
         '      <Name xlate="true" UID="XLS_AGLB_PANEL">%s</Name>' % escape(PANEL),
         '      <RibbonRow UID="RBN_AGLB_ROW">',
         '        ' + REV]
        + buttons
        + ['      </RibbonRow>',
           '    </RibbonPanelSource>',
           '  </RibbonPanelSourceCollection>',
           '  <RibbonTabSourceCollection>',
           '    <RibbonTabSource Text="Add-ins" UID="RBN_AGLB_TAB_ADDINS" KeyTip="" WorkspaceBehavior="MergeOrAddTab">',
           '      ' + REV,
           '      <Name xlate="true" UID="XLS_AGLB_TAB_ADDINS">Add-ins</Name>',
           '      <Alias>ID_ADDINSTAB</Alias>',
           '      <RibbonPanelSourceReference UID="RBN_AGLB_REF_PANEL" PanelId="RBN_AGLB_PANEL" ResizeStyle="Default">',
           '        ' + REV,
           '      </RibbonPanelSourceReference>',
           '    </RibbonTabSource>',
           '  </RibbonTabSourceCollection>',
           '</RibbonRoot>'])
    popmenus = '<PopMenuRoot xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" />'
    return {'MenuGroup.cui': part(menugroup), 'RibbonRoot.cui': part(ribbon), 'PopMenuRoot.cui': part(popmenus)}, images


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
    print('Wrote %s: %d buttons, %d images.' % (CUIX, len(BUTTONS), len(imgs)))


if __name__ == '__main__':
    write(*build())
