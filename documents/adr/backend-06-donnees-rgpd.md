# ADR backend-06 — Localisation des données, RGPD et pages web dues à Google Play

**Statut : Accepté, point 3 de la « Décision » remplacé par l'ADR backend-14** le 31 décembre 2026 ;
accepté le 7 décembre 2026 · proposé le 4 décembre 2026 · chantier 4 bis. Le fournisseur a été choisi par le
mainteneur (Hetzner) ; la localisation et les pages relèvent de la voie T.

**Corrigé le** 22 décembre 2026 : la VM est à Helsinki, en Finlande — le repli de l'ADR backend-01
(« Décision », point 4), CX23 étant indisponible à Nuremberg à la création de la VM (cadrage
§18.17) — et les archives WAL-G restent en Allemagne (#47, décision 1), sur une Storage Box à
Falkenstein, le seul site allemand des Storage Box (ADR backend-05). « Ce que chaque option
implique », ligne H, « Décision », point 1, et « Conséquences » sont corrigés. Les données restent
dans l'UE, chez le seul Hetzner — la ligne H nommait déjà Hetzner Finland Oy sous-traitant pour un
site de l'UE. Aucune décision ne change ; la politique de confidentialité suit dans #155.

**Corrigé le** 26 décembre 2026 : la région de stockage de Sentry, « non vérifiée » au « Contexte »,
est relevée dans la console, avec le mainteneur : Union européenne (Francfort).

## Contexte

Le backend garde des données de localisation : les positions brutes 72 h, les captures (une cellule de
130 m et une heure) sans purge au MVP, le compte jusqu'à sa suppression (§12.3). Le
cadrage §13.7 choisit un fournisseur européen pour trois raisons : un dossier RGPD simplifié, la
latence, et l'absence d'exposition au CLOUD Act. Google Play exige une URL publique de politique de
confidentialité et une page de suppression de compte (étude 04 §4 ; §13.12). Les domaines
`arpendo.fr` et `arpendo.com` sont réservés chez Scaleway.

## Ce que chaque option implique

| Option | Hébergeur, siège | Lieu des données | Contrat | Hors UE |
|---|---|---|---|---|
| **H (retenue)** | Hetzner Online GmbH, Allemagne | VM à Helsinki, archives WAL-G sur une Storage Box en Allemagne | DPA v1.1 du 10 février 2025, conclu par une case à cocher dans le compte. Sous-traitant pour un site de l'UE : Hetzner Finland Oy | aucun transfert : les entités américaines et singapourienne ne servent que leurs propres sites |
| A, A′ | Scaleway SAS, France | Paris | DPA du 1er juin 2024 | aucun |
| B | Vercel Inc. et Neon (Databricks), États-Unis | Paris ou Francfort, mais la base centrale de Vercel est répliquée mondialement | DPA de Vercel pour Pro et Enterprise, sans mention de Hobby | CLOUD Act, transferts aux États-Unis |
| C | Hetzner et Neon | Allemagne | les deux | la base relève du CLOUD Act |
| D | Render, États-Unis | Francfort | DPA (CCT) | CLOUD Act |

Les autres sous-traitants ne dépendent pas de l'hébergement : Google (connexion), Mapbox (tuiles) et
Sentry (erreurs), dont l'organisation stocke dans l'Union européenne, à Francfort ; certaines
métadonnées de compte, d'organisation et de projet restent aux États-Unis quelle que soit la région
(https://docs.sentry.io/organization/data-storage-location/, lu le 26 décembre 2026).

## Décision

1. **[V, tranché par le mainteneur le 4 décembre 2026] Hetzner, seul sous-traitant d'hébergement**,
   données dans l'UE : la VM en Finlande, les archives en Allemagne. C'est conforme aux raisons du
   §13.7, mais pas à son choix de Scaleway (voir `documents/refonte/04-adr-backend.md`).
2. **[T] Le DPA de Hetzner se coche dans le compte** avant le premier joueur, et le registre de
   traitement le référence.
3. **[T] Les journaux restent sur la VM** : pilote `json-file` de Docker, rotation par taille, aucune
   coordonnée ni aucun jeton (#92). Ils ne quittent pas la VM, et la purge à 30 jours de l'étude 04
   (décision 5) les couvre.
4. **[T] Les deux pages dues à Google Play sont servies par `caddy`** (`file_server`), sur le
   domaine `arpendo.fr` : `https://arpendo.fr/confidentialite` et
   `https://arpendo.fr/suppression-du-compte`. L'`api` reste sur `api.arpendo.fr`.
   - Le DNS reste chez Scaleway, avec un enregistrement A vers l'IP de la VM.
   - Les pages sont versionnées dans le dépôt, sans hébergeur de plus.
   - **La page de suppression permet de demander la suppression**, comme l'exige Google Play. Le
     joueur s'y connecte avec Google, ce qui prouve qu'il possède le compte. La demande part à
     l'`api` par deux chemins que le site `arpendo.fr` relaie, sans CORS. Le détail est dans
     l'ADR backend-10.
   - Le texte suit le §12.3 et le §13.12, clause sur la visibilité des zones comprise : le compte
     y est effacé aussitôt à sa suppression, sans délai de 30 jours (étude 04, décision 5).

   > **Amendé le 5 décembre 2026**, après l'ADR backend-10. La page « décrivait le chemin » de la
   > suppression dans l'app. Or Google Play exige que l'utilisateur puisse y **demander** la
   > suppression sans réinstaller l'app : « The user must be able to request deletion of their
   > account through the pathway » (page d'aide lue le 5 décembre 2026). Une demande par e-mail
   > ne prouverait pas qu'on possède le compte, puisque le serveur ne garde aucune adresse.

## Conséquences

- **La politique de confidentialité et le registre** nomment Hetzner (hébergement et base en
  Finlande, sauvegardes en Allemagne), Google, Mapbox et Sentry. Ils donnent les durées du §12.3,
  compte effacé aussitôt et empreinte du pseudo gardée après la suppression compris (ADR
  backend-10).
- **Les archives WAL et les sauvegardes contiennent des données personnelles.** Elles sont chiffrées
  côté client (ADR 03). Leur rétention — 7 jours, plus ce qu'y ajoutent les instantanés de la
  Storage Box selon leur cadence — dépasse celle des traces brutes (72 h) et l'effacement immédiat
  d'un compte : le §12.3 la donne, et la politique de confidentialité avec lui.
- **Les pages ont la disponibilité de la VM.** Google les consulte à la revue : une panne de quelques
  minutes est sans conséquence.

## Sources (consultées le 4 décembre 2026)

- Hetzner : https://www.hetzner.com/AV/DPA_en.pdf ; https://www.hetzner.com/AV/subcontractors.pdf ;
  https://docs.hetzner.com/general/company-and-policy/data-protection-at-hetzner/ ;
  https://docs.hetzner.com/cloud/general/locations.
- Vercel : https://vercel.com/legal/dpa ; https://vercel.com/docs/security/compliance.
- Neon : https://neon.com/dpa ; https://neon.com/subprocessors. Render : https://render.com/dpa.
- `documents/reference/01-cadrage.md` §12.3, §13.7, §13.12.
