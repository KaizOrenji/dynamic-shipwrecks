# Dynamic Shipwrecks 0.2.2 — candidat Meitou 0.27.0

Repérez huit épaves réellement placées dans le jeu vanilla, consultez le cycle de marée et récupérez une seule cargaison par épave au sec, hors combat. Les trois emplacements précédents conservent leurs indices et cargaisons. Cinq nouveaux emplacements choisis dans le stock réel (aucun ajout de terrain ni de modèle), avec au moins un point d'eau et un point sec dans un rayon de 375 unités. Les cargaisons restent des ressources techniques modestes : Copper Alloy Plates, Electrical Components et Motor. Pas de butin renouvelable.

La fenêtre de marée est affichée à la minute de jeu, le menu ne propose pas une récupération trop proche de la fermeture, la carte indique par libellé et texte l'épave, la récupération en cours, la marée ou son épuisement. Anglais et traduction française. Pas de dépendance à Ashen Dunes.

## Validation
- SDK .NET 11.0.100, DLL officielles Meitou 0.53.0, compilation production et tests 0 erreur / 0 avertissement.
- 27 contrôles purs : limites de marée, durée de récupération, choix de menu conservateur, compatibilité des huit bits de sauvegarde et trois identités historiques.
- 8 correspondances en lecture seule aux placements et ressources du jeu vanilla, noms et positions réelles vérifiés via les lecteurs officiels. Les cinq nouvelles épaves ont terrain sec + eau à moins de 375 unités. Rapports Stock-Shore-Validation.txt, Stock-Shore-Catalog.tsv et PureChecks.txt.
- Pas de contrôle graphique, navmesh réel ni chargement de sauvegarde effectué en 0.53.0. Les nouveaux sites sont des candidats vérifiés statiquement, pas des parcours validés. Huit bits de sauvegarde conservés; aucun changement d'identité du mod. Une seule version du mod à la fois.
Validation complémentaire : 35 contrôles du banc moteur managé officiel 0.53.0 réussis dans chacun des tests EN, FR et DE (fallback anglais), dont chargement natif, huit récupérations uniques, interruption, marée, inventaire plein, sauvegarde et relecture natives synthétiques, huit marqueurs épuisés, aucune faute du mod. Les objets de test sont conservés dans le stockage natif pour éviter une taille d'inventaire artificielle. Aucun client graphique ni navigation réelle; les sites sont contrôlés avec terrain réel et déplacement synthétique. Ne pas confondre avec une validation visuelle en partie.

V0.2.1 : le moteur omettait entièrement la sidecar lorsque l'ancien Write levait une erreur après lecture de données illisibles. Désormais, garde exacte du contenu interne invalide, marqueurs/actions désactivés pour ce monde, impossible de perdre silencieusement le suivi des cargaisons. 37 contrôles managés dans chacune des trois locales EN/FR/DE fallback, 27 tests purs et quatre compilations propres. Enveloppe externe corrompue : limitation du moteur. Aucun test graphique ni sauvegarde réelle.

## Meitou 0.27 compatibility candidate 0.2.2
Version distincte : cible exacte 0.27.0/API 2. Source C# de production inchangée, manifeste adapté, tests synthétiques sur les DLL exactes installées : 37/37 EN et 37/37 FR (8 épaves stock, marées, collecte unique et octets sauvegarde corrompus). Aucun jeu graphique, GPU ni sauvegarde utilisateur. La version 0.53 historique reste distincte.
