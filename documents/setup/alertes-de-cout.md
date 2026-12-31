# Alertes de coût — Sentry et Hetzner

Posées dans les consoles le 31 décembre 2026 (#37). Référence produit : cadrage §13.11, chiffrage §5.
Celles de Mapbox, la coupure et la rotation de son secret : `documents/setup/mapbox.md`, §2 et §4.

La VM, base comprise, et la Storage Box n'ont pas d'alerte propre : elles se facturent à la capacité
provisionnée (cadrage §13.11). Celle de Hetzner porte sur le projet entier.

## Hetzner — 30 € TTC sur le projet Arpendo

Console Hetzner, « Usage », colonne « E-Mail Warning » : **un seul montant par projet**, aux prix de la
page, TTC. C'est un courriel : il ne limite ni l'usage, ni la facture (aide de la colonne).

**Aucun plafond n'existe.** Éteindre un serveur n'arrête pas sa facturation, seule sa suppression le
fait ([offre cloud](https://www.hetzner.com/cloud/cost-optimized/), lue le 31 décembre 2026). La seule
barrière est la page « Limits », commune à tous les projets du compte : 28 vCPU partagés et 19 dédiés le
31 décembre 2026. Une baisse a été demandée ce jour-là — 8 vCPU partagés, aucun dédié, ni répartiteur de
charge, ni IP flottante, ni volume, 5 snapshots, 8 IP primaires, 2 Storage Boxes —, et reste sans réponse.
Obtenue, dépasser 8 vCPU au total demandera d'abord une hausse.

### Le courriel arrive

1. Projet Arpendo, « Security », « API tokens » : **supprimer tous les jetons**. Le workflow `deploy`
   s'arrête jusqu'au suivant (`documents/setup/rotation-des-secrets.md`, « `HCLOUD_TOKEN` »).
2. « Servers », « Volumes », « Load Balancers », « IPs », « Storage Boxes », snapshots : relever ce qui n'est
   pas attendu — une VM, une Storage Box et une IPv4, le 31 décembre 2026. « Activities » liste
   les créations, datées ; une action inconnue sur la VM de production fait tourner tous les secrets de
   son `.env` et la clé SSH de la Storage Box (`documents/setup/rotation-des-secrets.md`). Pare-feu `arpendo` : ne garder que le 443 — un `deploy` coupé par l'étape 1 y
   laisse sa règle —, et valider par « Save changes », en bas de page.
3. **Supprimer** ce qui est inconnu. Jamais la VM de production ni la Storage Box sans avoir vérifié leur
   nom : elles portent la base et ses archives.
4. Chercher la fuite, puis reposer un jeton par sa procédure de rotation.

## Sentry — 5 000 erreurs par mois

- **Quota** : un courriel à 80 % et un à 100 %, réglages de l'organisation (« Subscription », « Manage
  Spend Notifications ») et du compte (« Notifications », « Quota »), vérifiés.
- **Pics** : « Spike Protection » est active sur `api`, `worker` et `app` ; au-delà du seuil que Sentry
  calcule, il jette les événements.
- **Échantillonnage** : dans le code, pas dans la console. `SENTRY_SAMPLE_RATE` vaut 0.25 en production
  (`api/README.md`, « Sentry »).
- **Filtres entrants** : ceux que Sentry active par défaut. Les autres visent le web, et les filtres sur
  mesure demandent l'offre Business.

À 80 %, chercher le ticket qui boucle et le corriger. Baisser le taux vient ensuite, jamais à la place.

### Le nettoyage côté serveur

Il vise les plantages natifs, que `SetBeforeSend` ne voit pas (ADR `client-07`, « Conséquences »).
Éprouvé le 31 décembre 2026 par un événement fictif envoyé sans SDK au projet `app` : positions, jetons,
e-mail, adresse IP et ville retirés du message, de l'exception, des champs et du fil d'Ariane ; une durée
seule, gardée. Un vrai plantage natif reste à voir, à l'arrivée du SDK dans le client.

**Organisation**, pour les trois projets — « Security & Privacy », méthode « Mask » : e-mails,
`-?\d{1,3}\.\d{5,}` et `\b(sk|pk|tk)\.[A-Za-z0-9._\-]{20,}`, sur `**`. Cette source ne couvre ni le
message d'une exception, ni celui d'un journal
([Event PII Fields](https://docs.sentry.io/security-legal-pii/scrubbing/server-side-scrubbing/event-pii-fields/),
lue le 31 décembre 2026).

**Projet `app`**, en plus — « Prevent Storing of IP Addresses » actif, et six règles « Mask » :

| Type | Motif | Source |
|---|---|---|
| Regex | `(?i)bearer\s+[a-z0-9._~+/-]+=*\|(?:(?:pk\|sk\|tk)\.)?eyJ[a-z0-9_-]*\.[a-z0-9_-]*(?:\.[a-z0-9_-]*)?` | `** \|\| $error.value \|\| $message` |
| Regex | `-?[0-9]{1,3}\.[0-9]{4,}(?:[^0-9]{1,20}-?[0-9]{1,3}\.[0-9]{4,})+` | la même |
| Regex | `(?i)(?:latitude\|longitude\|(?:\b\|_\|[0-9])(?:lat\|lon))[^a-z0-9][^0-9]{0,19}[0-9]{1,3}\.[0-9]+` | la même |
| Regex | `(?:^\|[^A-Za-z0-9_-])[A-Za-z0-9_-]{43}(?:$\|[^A-Za-z0-9_-])` | la même |
| Email addresses | | `$error.value \|\| $message` |
| Anything | | `$user.geo.** \|\| lat \|\| lon \|\| latitude \|\| longitude` |

Dans la console, `|` s'écrit sans barre oblique. Les motifs suivent `core/redaction.py` et
`core/sentry.py`, qui font foi, dans la syntaxe de Rust : ni regard avant, ni regard arrière, et `[0-9]`
au lieu de `\d`, que Sentry refuse ici (« Compiled regex is too large »). Changer un motif du serveur se
répercute ici. Un écart connu : de deux jetons de 43 caractères séparés d'un seul caractère, le second
n'est pas masqué.
