# Quoi de neuf

[English](CHANGELOG.md) · **Français**

Ce que chaque version d'AggioAssistant pour AutoCAD vous apporte. Une version pas encore publiée est sous *Prochaine*.

## Prochaine

### Un onglet à lui

AggioAssistant a son propre onglet **AggioAssistant** dans le ruban, comme DynALisp : *AggioAssistant* ouvre la palette, *Infos* dit quelle version vous avez et si Claude Code est prêt, *Aide* ouvre l'aide. Dans un AutoCAD en français, l'onglet est en français.

### Nouveau : l'organigramme à bulles

*Organigramme à bulles*, dans le groupe *Conception* de l'onglet (ou `AGLBBUBBLES`), ouvre l'organigramme à bulles d'Aggio Labs dans votre navigateur : dessinez le programme d'un bâtiment, ses pièces et leurs liens, et voyez le plan schématique de chaque étage sur son terrain.

L'aide est aussi sur le web : [Guide de l'utilisateur d'AggioAssistant pour AutoCAD](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/fr/index.html).

## 1.0.0

### AggioAssistant, à part entière

L'Assistant né dans DynALisp est maintenant un plug-in à part entière, installé par son propre setup, avec ou sans DynALisp. Posez vos questions à Claude sur AutoCAD, AutoLISP et votre dessin dans une palette : il lit le dessin, et le modifie une fois que vous approuvez chaque changement, annulé par un seul `U`.

- Son panneau est dans l'onglet **Add-ins** : *AggioAssistant* ouvre la palette, *Help* son aide, en anglais ou en français.
- `AGLBINFO` dit si une nouvelle version est sortie.
- Votre dernière conversation dans l'Assistant de DynALisp est reprise : cliquez sur *Resume last chat*.
- Avec DynALisp, l'Assistant connaît toujours ses matériaux, assemblages et presets.
