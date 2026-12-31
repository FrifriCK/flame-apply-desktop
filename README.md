<p align="center"><img src="logo/Flame.png" width="140" alt="Logo de Flame"></p>

<h1 align="center">Flame</h1>

<p align="center">Notes, Word, Excel, planning, projets et design, réunis dans une seule application Windows.<br>Gratuite pour un usage personnel, sans compte.</p>

<p align="center">
<a href="../../raw/main/Flame.zip"><b>⬇️ Télécharger Flame</b></a> &nbsp;·&nbsp;
<a href="Guide-Flame.pdf"><b>📘 Guide du débutant</b></a> &nbsp;·&nbsp;
<a href="#installer"><b>Installer</b></a>
</p>

![L'accueil de Flame : la journée, les habitudes, les notes et le chat aux flammes](logo/accueil.png)

Flame vous accueille avec votre journée en un coup d'œil : vos rendez-vous, vos habitudes, vos notes et vos fichiers récents. Le tout au coin du feu, avec un petit chat aux flammes. 🐱🔥

## Ce que vous pouvez faire

| Outil | À quoi il sert |
| --- | --- |
| 📝 **Notes** | Pages, dossiers, listes à cocher, tableaux, et une recherche dans toutes vos pages |
| 📄 **Documents Word** | Créer, ouvrir et enregistrer des fichiers `.docx` |
| 📊 **Tableur** | Calculs, graphiques, modèles prêts à remplir, et fichiers Excel `.xlsx` |
| 📅 **Planning** | Agenda par jour, semaine ou mois, avec des rappels |
| ✅ **Habitudes** | Une case se colore chaque jour réussi |
| 🎯 **Projets** | Des cartes à relier, et des étapes à cocher |
| 🎨 **Design** | Calques, pinceaux, retouche de photo, textes ; export en PNG, JPG, PDF et SVG |
| 🍿 **À regarder** | 180 idées de séries, films et animés, avec le suivi de vos épisodes |
| 🎵 **Musique** | Un petit lecteur pour commander ce qui joue déjà dans Spotify, Deezer ou YouTube |
| 🕘 **Journal** | En option : la musique, les jeux, les pages et les recherches de votre journée |

## En images

| Planning | Projets |
| :---: | :---: |
| ![Le planning de la semaine](captures/planning.jpg) | ![Un projet découpé en étapes](captures/projets.jpg) |
| **Tableur** | **Design** |
| ![Le modèle Budget du mois](captures/tableur.jpg) | ![Une annonce en cours de création](captures/design.jpg) |
| **Word** | **Habitudes** |
| ![Une lettre dans l'éditeur Word](captures/word.jpg) | ![Le suivi de deux habitudes](captures/habitudes.jpg) |

Les couleurs se changent dans les Réglages, avec un thème sombre et un thème clair.

## Installer

1. Téléchargez [**Flame.zip**](../../raw/main/Flame.zip).
2. Clic droit sur le fichier, **Propriétés**, cochez **Débloquer** si la case est là, puis **OK**.
3. Clic droit, **Extraire tout**.
4. Dans le dossier extrait, double-cliquez sur **Installer.cmd**.
5. Ouvrez Flame avec le raccourci du Bureau.

**Il faut** Windows 11, ou Windows 10 avec [Microsoft Edge WebView2](https://developer.microsoft.com/microsoft-edge/webview2/).

> [!NOTE]
> Le logiciel n'est pas signé : Windows peut afficher « éditeur inconnu ». Téléchargez-le seulement depuis cette page.

**Vous débutez ?** Le [guide en PDF](Guide-Flame.pdf) explique tout pas à pas, avec des images. Il est aussi dans l'application : **Réglages**, puis **Guide du débutant**.

## Vie privée

- Vos notes restent sur votre ordinateur et ne sont jamais envoyées. Flame n'a ni compte, ni serveur, ni publicité.
- Une copie de sauvegarde est faite chaque jour dans vos Documents. Vous pouvez la couper.
- Internet sert seulement aux affiches de séries et de films, et seulement si vous acceptez.
- Le Journal est **éteint au départ**. Vous pouvez le couper ou tout effacer à tout moment. Ne l'activez pas sur l'ordinateur de quelqu'un sans son accord.
- Le lecteur de musique lit le titre et la pochette du morceau en cours grâce à Windows. Rien n'est envoyé, et il se coupe dans les Réglages.

## Affiches de séries et de films

Ce dépôt et `Flame.zip` ne contiennent aucune affiche. Au premier lancement, Flame propose de les télécharger sur votre ordinateur (environ 75 Mo, 2 à 3 minutes).

- **Séries et animés** : depuis [TVmaze](https://www.tvmaze.com), sous licence [CC BY-SA](https://creativecommons.org/licenses/by-sa/4.0/deed.fr). Rien à créer.
- **Films** : depuis [TMDB](https://www.themoviedb.org), avec une clé gratuite à demander sur leur site, puis à coller dans **À regarder**, **Films**, **Ajouter ma clé**.

TVmaze et TMDB reçoivent le numéro des fiches demandées et votre adresse IP, comme pour toute visite de site. TMDB reçoit aussi votre clé. Vous pouvez préférer votre propre image : ouvrez un titre, puis **Choisir une affiche**. Les affiches appartiennent à leurs auteurs.

This application uses TMDB and the TMDB APIs but is not endorsed, certified, or otherwise approved by TMDB.

<details>
<summary><b>Construire Flame soi-même</b></summary>

Dans PowerShell, sous Windows, depuis le dossier du projet :

```powershell
powershell -ExecutionPolicy Bypass -File .\logiciel\construire.ps1
```

Le script prend le paquet officiel WebView2 de Microsoft sur nuget.org, vérifie sa signature, compile le logiciel et crée `Flame.zip`.

</details>

## Licence

Flame est gratuit pour un usage personnel. Vous pouvez en donner une copie complète et non modifiée, mais pas le vendre ni publier une version modifiée sans accord : voir [LICENCE.txt](LICENCE.txt). Le dessin du chat appartient à l'auteur de Flame.

WebView2 appartient à Microsoft et garde sa propre licence. Microsoft, Windows, Word, Excel, Edge, Spotify, Deezer et YouTube sont des marques de leurs propriétaires. Flame n'est ni fait ni approuvé par eux.

---

<p align="center">Créé par <b>Frifri.C.K</b>, avec l'aide corrective de Claude Dev</p>
