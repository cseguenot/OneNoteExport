---
title: "Analyse OneNote Export"  
author: "Cyril Seguenot"  
keywords:
  - Exportation
  - OneNote
  - Markdown
  - AF
...

## Interface
2 onglets pour :
- l'exportation d'un bloc-notes ou de tous les bloc-notes
- l'exportation d'une page à partir de son ID (récupéré grâce à OneTastic)

Afficher un sablier pendant l'exportation et afficher le temps de traitement à la fin


## Noms de dossiers et fichiers
Les noms de dossiers sont générés à partir des noms de blocs-notes, groupes et sections de OneNote. Ces derniers ne peuvent pas contenir de caractères interdits, donc rien à faire de spécial...  
Les noms de fichiers sont générés à partir des noms de pages en remplaçant les caractères interdits par des underscores.

NB/ Les bloc-notes et sections ont aussi des surnoms libres. Je reprends bien les noms et pas les surnoms.

**Espaces**  
La seule contrainte est de ne pas avoir d'espaces dans les chemins d'images dans le Markdown.

En pratique, ne pas mettre d'espaces dans les noms de dossiers et fichiers facilite l'utilisation de certains utilitaires en ligne de commande et la publication sur le web. Je fais donc le choix de remplacer tous les espaces par des underscores; ça ne coûte rien et ça peut être bénéfique pour la suite...

**Sous-pages**  
Chaque sous-page est exportée en fichier dont le nom est la concaténation (avec tiret séparateur) des noms de la page parente et de la sous-page. Cela permet de ne pas perdre le lien entre les pages et sous-pages.

## Images
Faut-il stocker les images au niveau du dossier racine, du bloc-notes ou de la section ?  
Plus elles sont à un niveau élevé, plus on peut les partager, mais plus la gestion des chemins est compliquée.  
Après avoir fait un essai de stockage au niveau du dossier racine, je me rends compte que c'est une erreur.  
Comme il est rare de partager une image entre plusieurs sections, la centralisation des images a finalement très peu d'intérêt et complique beaucoup le nommage et le déplacement des images.    
Il est plus important de :
- avoir des noms d'images simples et explicites
- pouvoir retrouver facilement les images d'une page
- pouvoir déplacer facilement les notes et leurs images 

De plus, il est probable que j'aie besoin de réexporter certaines pages OneNote individuellement après l'exportation initiale de masse, car il est quelquefois plus simple de corriger un problème à la source que dans le fichier Markdown généré. Il est donc également important de pouvoir intégrer facilement une page et ses images dans l'ensemble.

> Un sous-dossier `_images` dans chaque section est une solution qui répond à tous ces besoins.  

L'underscore permet de l'afficher en premier dans l'explorateur s'il y a d'autres sous-dossiers.

Les images sont nommées selon le modèle `<nom_fichier_md>_<N>.<ext>`, avec :  
- `<nom_fichier_md>` nom du fichier Markdown (qui ne contient pas d'espaces, comme vu plus haut)
- N est un entier incrémenté à chaque nouvelle image trouvée dans la page
- `<ext>` est l'extension de l'image lue dans la page

ex : `Types_et_syntaxe_SQL-1.png`

De cette façon, les noms sont uniques, relativement explicites, et je peux savoir dans quel fichier est utilisée chaque image.  
Quand j'ajouterai de nouvelles images dans Typora ou Zettlr, je continuerai d'adopter cette convention, en remplaçant les N° par des libellés plus explicites.

Les chemins d'image dans le Markdown ressemblent à :  
`../_images/Types_et_syntaxe_SQL-1.png`

**⚠ en Marddown, le séparateur de chemin est le / et non le \\.**

## Fichiers incorporés
Comme j'en ai peu utilisé, ça ne vaut pas le coup de m'embêter à les enregistrer automatiquement. En plus, il est préférable de transformer les fichiers Word en md et de mettre les images directement dans la page, ce qui ne peut se faire que manuellement.

Pour les trouver, écrire les chemins des pages qui en contiennent dans la fenêtre de sortie du Debug.

## Identifiants et liens internes
Zettlr s'appuie sur des ID à 14 chiffres pour faire les liens entre pages. Les liens restent indépendants de l'arborescence des fichiers et fonctionnent toujours si on déplace les fichiers.   
Dans OneNote, j'ai créé très peu de liens entre les pages. ça ne vaut donc vraiment pas le coup d'essayer de générer des liens entre les fichiers MD, d'autant plus que ce serait très compliqué à faire.  
Je ne pense pas non plus qu'il soit utile de générer des Id dans les fichiers exportés. Si j'ai besoin de créer des liens plus tard, il suffit que j'ajoute manuellement des ID sur les pages à lier.

## Métadonnées et titre
### Utilité des métadonnées
Dans un fichier MD, on peut stocker des métadonnées dans un cartouche au format yaml ou Pandoc (% métadonnée).  
Les métadonnées servent surtout à 2 choses :
- Elles génèrent des infos dans les fichiers PDF, HTML... générés par exportation en mode indépendant (standalone) avec Pandoc (cf. [cette page](https://pandoc.org/MANUAL.html#metadata-blocks))
- Elles permettent d'associer des mots-clés (tags) au fichier.

Lors d'un export html standalone, le titre apparaît : 
- dans l'en-tête du document : c'est le titre qui est affiché dans l'onglet du navigateur
- au début du corps du document en tant que titre H1 avec la classe "title" (pour pouvoir être masqué en CSS si besoin)

Les seules métadonnées potentiellement intéressantes issues de OneNote sont : le titre, la date de création et la date de dernière modif.  

A savoir :  
- Zettlr permet de définir des mots-clés n'importe où dans la page avec la syntaxe `#hashtag`, mais cela ne permet pas de créer des mots clés avec espaces. Alors que les mots-clés spécifiés dans l'en-tête yaml peuvent contenir des espaces.  
- Zettlr permet de rechercher par mot-clé, ce qui est plus précis qu'une recherche full-text.

### Faut-il mettre un titre H1 dans les pages ?  
Dans Zettlr, la table des matières est numérotée à partir du titre H1. S'il n'y a qu'un seul titre H1 dans la page, tous les titres de la TdM commencent donc par `1. `, ce qui ne sert à rien. Mais si on ne met que des titres H2, il sont tout de même numérotés `0.X` dans la TdM. Donc dans tous les cas, c'est médiocre...  
De plus, Zettlr modifie le nom du fichier lorsqu'on modifie le titre dans l'en-tête yaml.

Typora n'affiche pas de numéro dans son plan automatique, et affiche les titres H2 au premier niveau s'il n'y a pas de titre 1.  
Il ne modifie pas le nom du fichier lorsqu'on modifie le titre dans l'en-tête yaml.


Dnas Zettel Notes, le nom de chaque note qui apparait dans la liste est issu en priorité de l'en-tête yaml, ou du titre 1, ou en dernier recours du nom du fichier.  

Mettre le titre à la fois dans l'en-tête yaml et en H1 générerait de la redondance et les problèmes de mise à jour qui vont avec.  
Dans OneNote, certaines pages utilisent plusieurs titres H1. Dans ce cas, en rajouter un comme titre de page n'est pas génial.

> Mon choix pour l'exportation : je ne génère pas de titre H1, mais un cartouche yaml contenant le titre et l'auteur. Le nom du fichier est identique au titre du cartouche yaml.

Cela permet de garder un titre de page sous une forme potentiellement plus exploitable qu'un titre H1, car il peut servir en cas d'exportation en HTML ou PDF.
De plus, la présence d'un cartouche n'est pas du tout gênante, puisqu'il peut être masqué dans Zettlr et qu'il ne s'affiche pas dans l'aperçu HTML de VS Code. Au contraire, ce cartouche permettra d'ajouter facilement des mot-clés par la suite si je décide d'exploiter cette fonctionnalité, et de spécifier l'auteur si je reprends des textes d'autres personnes. 
NB/ Les dates n'ont pas d'intérêt dans le cartouche (la date de modif est visible dans les propriétés du fichier).

## Table des matières
Comme Typora et Zettlr affichent automatiquement un plan du document dans le panneau latéral, ne pas exporter la TdM éventuellement présente dans la page.

## Extraits de code
Je considère que tous les tableaux à une seule cellule dans OneNote contiennent des extraits de code. Par défaut je mets le langage charp, car c'est le plus fréquent. il faudra corriger à la main dans Zettlr si ce n'est pas le bon langage. 

## Indicateurs
Utiliser des caractères Unicode pour les indicateurs sans équivalent MD

- A faire : - \[ \]
- Important : >
- Critique :  > **⚠ **
- Commentaire : 💬
- Question : ❓

## Éléments sans gestion particulière
 - caractères Unicode dans les tableaux (génèrent des spans)
 - Pages de niveau > 2 (sous-sous-pages) : elles sont traitées comme des sous-pages de niveau 2

## Améliorations si je voulais distribuer l'appli

- Enregistrer les fichiers incorporés dans le dossier du bloc-notes et mettre des liens dans les pages
- Enregistrer les images placées dans des tableaux
- Gérer les autres types de contenus (fichiers multimédia, écriture manuscrite...)
- Afficher le nombre de sections et pages dans la liste des blocs-notes
- Gérer la validation du chemin d'exportation
- Dans l'onglet d'exportation d'une page, afficher une vue arborescente pour sélectionner la page à exporter
- Faire une première phase d'analyse avant l'exportation pour remonter les problèmes potentiels (ex : les parenthèses dans les noms de page posent problème dans les chemins d'images)