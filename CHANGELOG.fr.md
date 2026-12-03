# Quoi de neuf

[English](CHANGELOG.md) · **Français**

Ce que chaque version d'Aggio Assistant pour AutoCAD vous apporte. Une version pas encore publiée est sous *Prochaine*.

## Prochaine

### Un onglet à lui

Aggio Assistant a son propre onglet **Aggio Assistant** dans le ruban, comme DynALisp : *Aggio Assistant* ouvre la palette, *Infos* dit quelle version vous avez et si Claude Code est prêt, *Aide* ouvre l'aide. Dans un AutoCAD en français, l'onglet est en français.

L'aide est aussi sur le web : [Guide de l'utilisateur d'Aggio Assistant pour AutoCAD](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/fr/index.html).

### Modèles locaux

En plus de Claude, la palette propose des modèles qui tournent sur votre propre ordinateur, avec Ollama (gratuit, sans compte) : **Qwen3 8B**, **Qwen3 14B** et **Llama 3.1 8B**. Rien de ce que vous tapez ni de ce que contient le dessin ne quitte votre ordinateur. Choisissez-en un dans la liste en haut de la palette : elle vous aide à installer Ollama et à télécharger le modèle. Chaque changement s'affiche toujours d'abord sur une carte. Voir [Modèles locaux](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/fr/index.html#modeles-locaux) dans l'aide.

## 1.0.0

### Aggio Assistant, à part entière

L'Assistant né dans DynALisp est maintenant un plug-in à part entière, installé par son propre setup, avec ou sans DynALisp. Posez vos questions à Claude sur AutoCAD, AutoLISP et votre dessin dans une palette : il lit le dessin, et le modifie une fois que vous approuvez chaque changement, annulé par un seul `U`.

- Son panneau est dans l'onglet **Add-ins** : *Aggio Assistant* ouvre la palette, *Help* son aide, en anglais ou en français.
- `AGLBINFO` dit si une nouvelle version est sortie.
- Votre dernière conversation dans l'Assistant de DynALisp est reprise : cliquez sur *Resume last chat*.
- Avec DynALisp, l'Assistant connaît toujours ses matériaux, assemblages et presets.
