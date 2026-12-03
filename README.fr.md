# Aggio Assistant pour AutoCAD

[English](README.md) · **Français**

Une palette d'AutoCAD qui converse avec **Claude** à propos du dessin ouvert : Claude lit le dessin, propose des changements, et chaque changement n'est appliqué qu'une fois approuvé par l'utilisateur.

> **État : en construction.** L'Assistant est en train de sortir de [DynALisp](https://github.com/samagior/DynALisp), où il est né. Ce dépôt se remplit au fil des étapes du plan de migration.

## Ce qu'il fait

- **Une palette de conversation** ancrée dans AutoCAD, avec *Reprendre la dernière conversation*.
- **Des lectures libres** du dessin : informations du dessin, liste et détail des objets (avec les données étendues de toute application), sélection.
- **Des écritures approuvées** : chaque changement passe par une carte d'approbation dans la palette et s'annule d'un seul `U`. Aucune écriture pendant une commande en cours.
- **AutoLISP en option** : l'outil `run_lisp` attend le réglage *Allow Lisp*, éteint à l'installation, dans le menu de la palette.
- **Une requête unique** en Lisp (`AggioLabs:Run`), utilisée par d'autres programmes comme Text Fix de DynALisp.
- **Des extensions** : un programme Lisp ou .NET s'annonce avec `(AggioLabs:Extension ...)` et ajoute ses outils et ses instructions à la conversation. [DynALisp](https://github.com/samagior/DynALisp) est la première extension (matériaux, assemblages, préréglages, Quick Draw).

## Ce qu'il faut

- AutoCAD 2025 ou plus récent (et ses verticaux, comme AutoCAD Architecture), sous Windows.
- [Claude Code](https://claude.com/claude-code), installé et connecté avec son propre compte Claude. Le plug-in peut l'installer pour l'utilisateur ; il n'utilise jamais de clé d'API.

## Confidentialité et sécurité

- Claude Code tourne isolé : sans ses outils, sans les réglages ni les serveurs MCP de l'utilisateur. Il n'atteint le dessin que par le serveur MCP du plug-in, sur `127.0.0.1`, avec un jeton propre à chaque session.
- Rien n'est modifié dans le dessin sans l'approbation de l'utilisateur.
- Ce que l'utilisateur écrit et ce que Claude lit du dessin est envoyé à Claude par Claude Code, sous le compte et selon les conditions de l'utilisateur.

## Commandes

| Commande | Rôle |
|---|---|
| `AGLBASSISTANT` | Ouvre la palette |
| `AGLBINFO` | Montre l'état du plug-in et de Claude Code |

Le préfixe `AGLB` est provisoire, en attendant son enregistrement auprès d'Autodesk.

## Versions d'AutoCAD

| AutoCAD | .NET | Composant |
|---|---|---|
| 2025, 2026 | .NET 8 | `Win64/Net8` |
| 2027 | .NET 10 | `Win64/Net10` |

## Installer

Le plug-in s'installe par son setup (`AggioLabs.Assistant.AutoCAD.bundle` dans `%APPDATA%\Autodesk\ApplicationPlugins`, pour l'utilisateur courant), puis par l'Autodesk App Store. Les DLL ne sont pas commises dans ce dépôt : elles sont construites par la CI.

## Construire

Une fois le code importé :

Le plug-in se construit sur le paquet [`AggioLabs.Assistant.Core`](https://www.nuget.org/packages/AggioLabs.Assistant.Core), pour .NET 8 et .NET 10, avec le SDK .NET 10 (aussi sous Linux ou macOS), et son panneau du ruban avec Python 3 :

```
dotnet build -c Release
python Installer/Ribbon/BuildRibbon.py
```

Les deux écrivent dans le bundle (la racine du dépôt : `PackageContents.xml` et `Contents`) : copiez-le dans `%APPDATA%\Autodesk\ApplicationPlugins\AggioLabs.Assistant.AutoCAD.bundle` pour l'essayer. Chaque exécution de la CI garde le bundle comme artefact. Les conventions du dépôt sont dans [CLAUDE.md](CLAUDE.md), le fonctionnement du code dans [DevDocs/Developer.md](DevDocs/Developer.md) (en anglais), ce qu'apporte chaque version dans [Quoi de neuf](CHANGELOG.fr.md). `pwsh Installer/Build.ps1` construit aussi le setup (Inno Setup 6).

## La famille Aggio Assistant

| Dépôt | Rôle |
|---|---|
| [AggioAssistant-Core](https://github.com/Aggio-Labs/AggioAssistant-Core) | Le cœur commun, sans dépendance à un logiciel d'Autodesk |
| [AggioAssistant-forAutocad](https://github.com/Aggio-Labs/AggioAssistant-forAutocad) | Le plug-in AutoCAD |
| [AggioAssistant-forRevit.bundle](https://github.com/Aggio-Labs/AggioAssistant-forRevit.bundle) | Le plug-in Revit (plus tard) |
| [AggioAssistant-Connector](https://github.com/Aggio-Labs/AggioAssistant-Connector) | Le plugin de l'annuaire de Claude |

## Licence

Copyright © 2026 Aggio Labs. Distribué sous la licence publique générale GNU, version 3 ([GPL v3](LICENSE)) : chacun peut utiliser, modifier et redistribuer ce code, à condition que toute version distribuée reste sous GPL v3 avec son code source.

