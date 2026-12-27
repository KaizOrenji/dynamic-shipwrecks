# Dynamic Shipwrecks 0.2.0 — candidat Meitou 0.53.0

Repérez huit épaves réellement placées dans le jeu vanilla, consultez le cycle de marée et récupérez une seule cargaison par épave au sec, hors combat. Les trois emplacements précédents conservent leurs indices et cargaisons. Cinq nouveaux emplacements choisis dans le stock réel (aucun ajout de terrain ni de modèle), avec au moins un point d'eau et un point sec dans un rayon de 375 unités. Les cargaisons restent des ressources techniques modestes : Copper Alloy Plates, Electrical Components et Motor. Pas de butin renouvelable.

La fenêtre de marée est affichée à la minute de jeu, le menu ne propose pas une récupération trop proche de la fermeture, la carte indique par libellé et texte l'épave, la récupération en cours, la marée ou son épuisement. Anglais et traduction française. Pas de dépendance à Ashen Dunes.

## Validation
- SDK .NET 11.0.100, DLL officielles Meitou 0.53.0, compilation production et tests 0 erreur / 0 avertissement.
- 27 contrôles purs : limites de marée, durée de récupération, choix de menu conservateur, compatibilité des huit bits de sauvegarde et trois identités historiques.
- 8 correspondances en lecture seule aux placements et ressources du jeu vanilla, noms et positions réelles vérifiés via les lecteurs officiels. Les cinq nouvelles épaves ont terrain sec + eau à moins de 375 unités. Rapports Stock-Shore-Validation.txt, Stock-Shore-Catalog.tsv et PureChecks.txt.
- Pas de contrôle graphique, navmesh réel ni chargement de sauvegarde effectué en 0.53.0. Les nouveaux sites sont des candidats vérifiés statiquement, pas des parcours validés. Huit bits de sauvegarde conservés; aucun changement d'identité du mod. Une seule version du mod à la fois.