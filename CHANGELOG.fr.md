# Quoi de neuf

[English](CHANGELOG.md) · **Français**

Ce que chaque version d'AggioAssistant pour AutoCAD vous apporte. Une version pas encore publiée est sous *Prochaine*.

## Prochaine

### Nouveau : travailler dans AutoCAD depuis un dossier de projet

Lancez Claude Code (avec votre propre abonnement) ou Codex dans votre dossier de projet, et il travaille dans les dessins ouverts dans AutoCAD, avec les fichiers et les instructions de ce dossier. Tapez `Aga-Connect` pour l'autoriser et préparer le dossier ; AutoCAD vous demande d'accepter chaque connexion dans la palette, et chaque changement garde sa carte. Désactivé tant que vous ne l'activez pas.

### Changement : les commandes s'appellent Aga-*

Toutes les commandes d'AggioAssistant commencent maintenant par `Aga-` : `Aga-Assistant` ouvre la palette, `Aga-Settings`, `Aga-Info`, `Aga-Help`, `Aga-FixSelection`... Elles ne partagent plus leur préfixe avec les commandes d'AggioCad (`Agl-*`). Les anciens noms (`AGLBASSISTANT`...) disparaissent ; les boutons du ruban restent les mêmes.

### Nouveau : des actions rapides dans le ruban

Sélectionnez des objets et cliquez sur un bouton : *Corriger la sélection*, *Décrire*, *Corriger les textes*, *Traduire*, *Aligner*, *Coter*, *Compter les blocs*, *Nettoyer les calques* ou *Vérifier le dessin* pose la question à l'Assistant pour vous, sans la taper. Ils sont dans les groupes *Sélection* et *Dessin* de l'onglet *AggioAssistant*.

### Nouveau : Mes commandes

Écrivez vos propres demandes une fois et exécutez-les en un clic. *Modifier* dans le groupe *Mes commandes* les enregistre sous un nom ; choisissez-en une dans la liste à côté, puis *Exécuter* sur la sélection, ou par sa flèche sur l'espace courant, tout le dessin ou le projet (le jeu de feuilles et les dessins ouverts).

### Nouveau : le mode auto

Fatigué de cliquer sur *Allow* ? Choisissez *Auto* dans la liste *Mode* en haut de la palette : les changements de l'Assistant passent sans demander, chacun écrit sur la ligne de commande et toujours annulé d'un `U`. *Auto avec plan* vous montre d'abord tout le plan, sur une carte, puis l'exécute. L'AutoLISP est toujours demandé, sauf si vous activez aussi *Auto Lisp*. Choisissez le mode en haut de la palette, ou dans la nouvelle fenêtre *Réglages* (un bouton du ruban), qui réunit tous les réglages de l'Assistant.

### Un onglet à lui

AggioAssistant a son propre onglet **AggioAssistant** dans le ruban, comme DynALisp : *AggioAssistant* ouvre la palette, *Infos* dit quelle version vous avez et si Claude Code est prêt, *Aide* ouvre l'aide. Dans un AutoCAD en français, l'onglet est en français.

### Nouveau : l'organigramme à bulles

*Organigramme à bulles*, dans le groupe *Conception* de l'onglet (ou `Aga-Bubbles`), ouvre l'organigramme à bulles d'Aggio Labs dans votre navigateur : dessinez le programme d'un bâtiment, ses pièces et leurs liens, et voyez le plan schématique de chaque étage sur son terrain.

L'aide est aussi sur le web : [Guide de l'utilisateur d'AggioAssistant pour AutoCAD](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/fr/index.html).

### Modèles locaux

En plus de Claude, la palette propose des modèles qui tournent sur votre propre ordinateur, avec Ollama (gratuit, sans compte) : **Qwen3 8B**, **Qwen3 14B** et **Llama 3.1 8B**. Rien de ce que vous tapez ni de ce que contient le dessin ne quitte votre ordinateur. Choisissez-en un dans la liste en haut de la palette : elle vous aide à installer Ollama et à télécharger le modèle. Chaque changement s'affiche toujours d'abord sur une carte. Voir [Modèles locaux](https://aggio-labs.github.io/AggioAssistant-forAutocad.docs/fr/index.html#modeles-locaux) dans l'aide.

## 1.0.0

### AggioAssistant, à part entière

L'Assistant né dans DynALisp est maintenant un plug-in à part entière, installé par son propre setup, avec ou sans DynALisp. Posez vos questions à Claude sur AutoCAD, AutoLISP et votre dessin dans une palette : il lit le dessin, et le modifie une fois que vous approuvez chaque changement, annulé par un seul `U`.

- Son panneau est dans l'onglet **Add-ins** : *AggioAssistant* ouvre la palette, *Help* son aide, en anglais ou en français.
- `AGLBINFO` dit si une nouvelle version est sortie.
- Votre dernière conversation dans l'Assistant de DynALisp est reprise : cliquez sur *Resume last chat*.
- Avec DynALisp, l'Assistant connaît toujours ses matériaux, assemblages et presets.
