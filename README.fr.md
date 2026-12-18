# AggioAssistant pour AutoCAD - source

[English](README.md) · **Français**

La source d'**AggioAssistant pour AutoCAD**, une palette d'AutoCAD qui converse avec **Claude** à propos du dessin ouvert : Claude lit le dessin, propose des changements, et chaque changement n'est appliqué qu'une fois approuvé par l'utilisateur. Cette page est pour les **programmeurs et les testeurs** : comment le plug-in est fait, comment le faire tourner depuis un clone git, le construire et y contribuer.

Pour installer AggioAssistant et s'en servir, allez sur **[AggioAssistant-forAutocad](https://github.com/Aggio-Labs/AggioAssistant-forAutocad)** (le setup et les versions) et le **[Guide de l'utilisateur](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/fr/index.html)**.

## Les dépôts

Comme [DynALisp](https://github.com/samagior/DynALisp.bundle), le plug-in est découpé en trois :

| Dépôt | Ce qu'il contient |
|---|---|
| **AggioAssistant-forAutocad.bundle** (celui-ci) | La source, et le plug-in lui-même : le dépôt **est** le bundle, cloné tel quel dans le dossier des plug-ins d'AutoCAD |
| [AggioAssistant-forAutocad](https://github.com/Aggio-Labs/AggioAssistant-forAutocad) | Pour les utilisateurs : installer, mettre à jour, désinstaller, et les versions (le setup) |
| [AggioAssistant-forAutocad.docs](https://github.com/Aggio-Labs/AggioAssistant-forAutocad.docs) | Le site de la documentation, généré depuis ce dépôt : [Guide de l'utilisateur](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/fr/index.html) et [docs développeur](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/dev/) (en anglais) |

## Le faire tourner depuis un clone git

1. Fermez AutoCAD. Si AggioAssistant a été installé par son setup, désinstallez-le d'abord (**Paramètres > Applications** de Windows) : le setup ne s'installe jamais sur un clone, et un clone ne va jamais sur un setup.
2. Clonez le dépôt dans le dossier des plug-ins d'AutoCAD, sous le nom du dépôt :

   ```powershell
   git clone https://github.com/Aggio-Labs/AggioAssistant-forAutocad.bundle.git "$env:APPDATA\Autodesk\ApplicationPlugins\AggioAssistant-forAutocad.bundle"
   ```

3. Démarrez AutoCAD et acceptez l'avertissement de sécurité s'il demande de charger AggioAssistant. L'onglet **AggioAssistant** est dans le ruban.

**Mises à jour :** fermez AutoCAD (il garde les DLL ouvertes), `git pull`, puis redémarrez AutoCAD. Pour essayer une branche de travail : `git checkout <branche>`, puis `git pull`. Les DLL et le CUIx sont commis, donc un clone tourne sans rien construire ; `AGLBINFO` dit que le plug-in est un clone et ne cherche pas de nouvelle version.

## Ce qu'il fait

- **Une palette de conversation** ancrée dans AutoCAD, avec *Reprendre la dernière conversation*.
- **Des lectures libres** du dessin : informations du dessin, liste et détail des objets (avec les données étendues de toute application), sélection.
- **Des écritures approuvées** : chaque changement passe par une carte d'approbation dans la palette et s'annule d'un seul `U`. Aucune écriture pendant une commande en cours.
- **Actions rapides** : des boutons du ruban qui posent à l'Assistant une question récurrente sur la sélection ou le dessin (corriger, décrire, corriger ou traduire des textes, aligner, coter, compter les blocs, nettoyer les calques, vérifier le dessin).
- **Mes commandes** : l'utilisateur écrit et enregistre ses propres demandes, en choisit une dans une liste du ruban et l'exécute sur la sélection, l'espace courant, le dessin ou le projet (jeu de feuilles et dessins ouverts, lus par `project_info`).
- **Mode auto**, sur demande : les changements et les commandes AutoCAD passent sans carte, chacun dit sur la ligne de commande et annulé d'un `U` ; *Auto avec plan* demande d'abord le plan de la requête, sur une carte. L'AutoLISP reste demandé sauf si *Auto Lisp* est aussi activé.
- **AutoLISP en option** : l'outil `run_lisp` attend le réglage *Allow Lisp*, éteint à l'installation, dans le menu de la palette.
- **Une requête unique** en Lisp (`Agl:Run`), utilisée par d'autres programmes comme Text Fix de DynALisp.
- **Des extensions** : un programme Lisp ou .NET s'annonce avec `(Agl:Extension ...)` et ajoute ses outils et ses instructions à la conversation. [DynALisp](https://github.com/samagior/DynALisp) est la première extension (matériaux, assemblages, préréglages, Quick Draw).

Claude Code tourne isolé, connecté avec le propre compte Claude de l'utilisateur, jamais avec une clé d'API ; il n'atteint le dessin que par le serveur MCP du plug-in sur `127.0.0.1`, avec un jeton propre à chaque session. Rien n'est modifié dans le dessin sans l'approbation de l'utilisateur.

## Commandes

| Commande | Rôle |
|---|---|
| `AGLBASSISTANT` | Ouvre la palette |
| `AGLBAUTO` | Active ou désactive le mode auto |
| `AGLBAUTOPLAN` | Active ou désactive le mode auto avec plan |
| `AGLBFIXSELECTION` | Demande de corriger les erreurs de dessin de la sélection |
| `AGLBDESCRIBE` | Demande ce que sont les objets sélectionnés |
| `AGLBFIXTEXT` | Demande de corriger l'orthographe des textes sélectionnés |
| `AGLBTRANSLATE` | Demande de traduire les textes sélectionnés entre le français et l'anglais |
| `AGLBALIGN` | Demande de redresser et d'aligner la sélection |
| `AGLBDIMENSION` | Demande de coter la sélection |
| `AGLBCOUNTBLOCKS` | Demande de compter les blocs de la sélection ou du dessin |
| `AGLBCLEANLAYERS` | Demande de nettoyer les calques |
| `AGLBCHECKDRAWING` | Demande de vérifier les problèmes courants du dessin |
| `AGLBSETTINGS` | Montre tous les réglages de l'Assistant dans une fenêtre |
| `AGLBMYCOMMANDS` | Écrit, enregistre et exécute vos propres demandes |
| `AGLBINFO` | Montre l'état du plug-in et de Claude Code |
| `AGLBBUBBLES` | Ouvre l'organigramme à bulles d'Aggio Labs dans le navigateur |
| `AGLBHELP` | Ouvre l'aide |

Le préfixe `AGLB` est provisoire, en attendant son enregistrement auprès d'Autodesk.

## Organisation

| Où | Quoi |
|---|---|
| `PackageContents.xml`, `Contents` | Le bundle, tel qu'AutoCAD le charge : les DLL (`Contents/Win64/Net8` pour AutoCAD 2025 et 2026, `Net10` pour 2027), le côté Lisp, le CUIx de l'onglet et ses traductions, l'aide |
| `Installer/Plugin` | Le plug-in (C#), sur le paquet [`AggioLabs.Assistant.Core`](https://www.nuget.org/packages/AggioLabs.Assistant.Core) d'[AggioAssistant-Core](https://github.com/Aggio-Labs/AggioAssistant-Core) |
| `Installer/Ribbon` | L'onglet du ruban : `Ribbon.csv`, ses icônes et traductions, `BuildRibbon.py` |
| `Installer/Docs` | `BuildSite.py`, le site de la documentation |
| `Installer/Build.ps1`, `Setup.iss` | Le setup (Inno Setup 6) |
| `Installer/Tests` | Le banc de tests : essaie le plug-in dans AutoCAD sans personne au clavier (`Run-AutoCADTests.ps1`, [son README](Installer/Tests/README.md)) |
| `DevDocs` | Les docs développeur |

## Construire

Avec le SDK .NET 10 (aussi sous Linux ou macOS) et Python 3 :

```
dotnet build Installer/Plugin -c Release
python Installer/Ribbon/BuildRibbon.py
```

Les deux écrivent dans le bundle ; commettez ce qu'ils ont changé avec le changement du code. Sur une branche de travail, la CI les reconstruit sous Windows et commet ce qui a changé : faites un pull avant de pousser à nouveau. `pwsh Installer/Build.ps1` construit aussi le setup. Pousser une étiquette `v<version>` publie le setup dans les versions d'[AggioAssistant-forAutocad](https://github.com/Aggio-Labs/AggioAssistant-forAutocad/releases) ; un push sur `main` qui change la documentation publie le site.

Les conventions du dépôt sont dans [CLAUDE.md](CLAUDE.md), le fonctionnement du code dans [DevDocs/Developer.md](DevDocs/Developer.md) (en anglais), ce qu'apporte chaque version dans [Quoi de neuf](CHANGELOG.fr.md).

## La famille AggioAssistant

| Dépôt | Rôle |
|---|---|
| [AggioAssistant-Core](https://github.com/Aggio-Labs/AggioAssistant-Core) | Le cœur commun, sans dépendance à un logiciel d'Autodesk |
| [AggioAssistant-forAutocad.bundle](https://github.com/Aggio-Labs/AggioAssistant-forAutocad.bundle) | Le plug-in AutoCAD (ce dépôt) |
| [AggioAssistant-forRevit.bundle](https://github.com/Aggio-Labs/AggioAssistant-forRevit.bundle) | Le plug-in Revit (plus tard) |
| [AggioAssistant-Connector](https://github.com/Aggio-Labs/AggioAssistant-Connector) | Le plugin de l'annuaire de Claude |

## Licence

Copyright © 2026 Aggio Labs. Publié sous la licence publique générale GNU, version 3 ([GPL v3](LICENSE)) : chacun peut utiliser, modifier et redistribuer ce code, à condition que toute version distribuée reste sous GPL v3 avec son code source.
