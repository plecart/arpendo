# Dossier de la refonte

Les documents de la refonte d'Arpendo, ouverte le 1er décembre 2026. Ce dossier n'est pas une
source de vérité : `documents/reference/` et `documents/adr/` le sont (`.claude/pipeline.config.md`,
« Sources de vérité »).

**L'entrée est le registre [`00-plan.md`](00-plan.md)**, tenu par la session lead : l'état de
chaque chantier et les décisions du mainteneur.

## Contenu

- La racine : les documents écrits pour la refonte dans ce dépôt — registre, faits sur le moteur,
  questions à Mapbox, trois synthèses d'ADR, et l'inventaire des contradictions avec les
  documents de référence (`09-inventaire-des-contradictions.md`). L'inventaire des comptes et
  des secrets, `03-comptes-et-secrets.md`, que cite le registre, reste hors du dépôt public par
  décision du mainteneur : il décrit l'état de sécurité des comptes.
- `etudes/` : les cinq livrables du studio.
- `notes/` : les neuf fiches du studio.
- `essais/` : les trois comptes rendus de l'essai Unity — la carte et la capture sur émulateur,
  puis les deux sur un vrai téléphone (`COMPTE-RENDU-TELEPHONE.md`) ; et le compte rendu du dessin du
  28 décembre 2026 (`COMPTE-RENDU-DESSIN.md`, images dans `dessin/`), écrit dans ce dépôt.

## D'où viennent les copies

`etudes/`, `notes/` et `essais/` sont des copies non modifiées, prises le 6 décembre 2026, sauf
`essais/COMPTE-RENDU-TELEPHONE.md`, pris le 13 décembre 2026, et sauf `essais/COMPTE-RENDU-DESSIN.md` et
`essais/dessin/`, écrits ici. Une seule retouche : `COMPTE-RENDU-TELEPHONE.md` et
`essais/COMPTE-RENDU.md` ne citent plus les empreintes des jetons Mapbox — les quatre premiers
octets d'un SHA-256 du jeton, qui ne le révèlent pas, retirés par hygiène dans un dépôt public.
Elles ne suivent pas les évolutions ultérieures de leur original.

| Dossier | Origine |
|---|---|
| `etudes/` | `livrables/` du dépôt local du studio, `E:\Projets\Arpendo-studio\`, branche `studio-arpendo`, commit `e172eaf` |
| `notes/` | `notes/` du même dépôt, au même commit |
| `essais/` | le dossier d'essai `E:\Projets\Arpendo-essai-unity\`, hors git |

Leurs chemins internes renvoient aux dossiers d'origine, pas à celui-ci : `reference/arpendo/…`,
`livrables/…` et `notes/…` désignent l'arborescence du studio, `E:\Projets\…` le poste du
mainteneur. Un renvoi à `livrables/01-moteur.md` se lit ici `etudes/01-moteur.md`.

## ADR

Les vingt ADR, acceptés le 7 décembre 2026, ont quitté ce dossier pour
[`documents/adr/`](../adr/LISEZMOI.md), où ils sont source de vérité. Leurs synthèses, restées ici,
sont `04-adr-backend.md` (hébergement, `backend-01` à `backend-07`),
`04-adr-authentification.md` (authentification et sessions, `backend-08` à `backend-12`) et
`08-adr-client.md` (client Unity, `client-01` à `client-08`). Les fiches de sources
`chantier-8-*.md` que citent les ADR du client ne sont pas dans ce dossier.
