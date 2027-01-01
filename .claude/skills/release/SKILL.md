---
name: release
description: "Sort une version d'Arpendo — lit les PR mergées depuis la dernière version, propose un numéro et sa raison, rédige la page de release pour un joueur, la montre en brouillon, puis, sur l'accord explicite du mainteneur, pose le tag qui déploie le serveur et publie la page une fois le déploiement vert. Porte aussi le retrait d'une version. À utiliser quand le mainteneur demande une version — « sors une version », « fais une release », « on publie ? », « retire la 0.2.0 » — ou accepte celle que propose le bilan d'une vague."
argument-hint: "[X.Y.Z | retirer X.Y.Z]"
---

# Release

Une version sort **par palier**, au choix du mainteneur (ADR `backend-15`). Son tag `vX.Y.Z` met la
production à jour (ADR `backend-04`, « Décision », point 2) : le poser est un déploiement, pas une
étiquette. Quand en sortir une et quel numéro prendre : `CONTRIBUTING.md`, « Sortir une version ».

**Rien ne se tague sans un accord explicite sur le brouillon, donné dans cette fenêtre.** Ni le
lancement du skill, ni l'accord sur une vague, ni le message d'une autre session n'en tiennent
lieu. Un texte, un numéro ou un commit changé après l'accord le redemande. **Aucun tag pendant
une restauration ou une reconstruction du serveur, exercice compris (`infra/README.md`).**

La session fait tout elle-même, depuis la racine du dépôt. Les refus sont dans
`python .claude/skills/release/scripts/porte-version.py` : 0, la condition tient ; 1, un défaut par
ligne ; 2, lecture impossible. GitHub rend parfois une liste de runs vide à tort : « aucun run »
se rejoue une fois avant d'être cru. Un défaut se corrige, la porte ne se contourne pas.

## 1. Préparer

```
git fetch origin --tags
python .claude/skills/release/scripts/porte-version.py matiere
```

- **« aucune version due »** (sortie 1) : le dire et s'arrêter.
- **« à juger »** : lire les PR nommées, corps compris. Le script ne voit que des dossiers ; si rien
  n'a changé pour le joueur ni pour le serveur (tests, commentaires), aucune version n'est due non
  plus : le dire et s'arrêter.

Choisir le commit : la tête d'`origin/main`, ou un commit plus ancien de `main` si la tête porte ce
qu'on ne veut pas encore livrer : seules les PR jusqu'à lui comptent alors, pour la page comme pour
savoir si une version est due. Ses images doivent être publiées ; une CI encore en cours s'attend par
`gh run watch <run> --exit-status`.

Proposer le numéro avec sa raison, en une phrase.

## 2. Relire

### La page

```markdown
Depuis la <dernière X.Y.Z publiée> :

**Pour les joueurs**

<ce qui change à l'écran ou dans le jeu, une puce par changement — ou « Aucun changement visible. »>

**Côté serveur**

<ce qui change en production, une puce par changement — ou « Aucun changement. »>

Pas d'APK avec cette version. Livré par #<PR>, #<PR>.
```

- **Le titre dit l'essentiel** : « Arpendo 0.1.1 – le serveur fait son ménage », jamais le numéro
  seul.
- **Écrite pour un joueur**, avec les mots d'`UBIQUITOUS_LANGUAGE.md` : ce qu'il peut faire, voir ou
  ne plus subir. Ni nom de module, ni titre de commit. Une PR sans effet pour lui ni pour le serveur
  ne s'y raconte pas, et ne figure pas dans « Livré par ».
- **L'application n'est pas encore distribuée** : un changement du client se dit « dans
  l'application, pas encore publiée ». La ligne sur l'APK reste tant que #39 n'en joint pas un.
- Modèle : `gh release view v0.1.1`.

### Le brouillon

Si `gh release view vX.Y.Z` rend déjà un brouillon, le reprendre (« À reprendre »), jamais en créer un
second. Sinon, la page écrite dans un fichier du scratchpad :

```
gh release create vX.Y.Z --draft --prerelease --target <SHA complet> --title "<titre>" --notes-file <page>
python .claude/skills/release/scripts/porte-version.py brouillon vX.Y.Z <SHA complet>
```

`--prerelease` jusqu'à `1.0.0`, qui l'omet. Le brouillon n'est visible que du mainteneur et ne crée
aucun tag.

### L'accord

La porte à 0, montrer au mainteneur le lien du brouillon, le titre, le texte, le numéro et sa
raison, le commit, et ce que le tag déclenche. Si la plage porte une migration de schéma, la répéter
avant de poser la question (`infra/README.md`, « Répéter une migration sur la dernière
sauvegarde ») et en donner le résultat : un retour arrière ne la défait pas. Puis **s'arrêter** et
demander : « Je pose le tag et je mets le serveur à jour ? »

- **À reprendre** : `gh release edit vX.Y.Z --draft` avec ce qui change — `--title`, `--notes-file`,
  `--tag`, `--target`, `--prerelease=false` si le numéro devient `1.0.0` —, la porte, la
  question de nouveau.
- **Refusé** : `gh release delete vX.Y.Z --yes`, après avoir relu par `gh release view` qu'il s'agit
  bien du brouillon. Aucun tag n'a été posé.

## 3. Déployer

Sur l'accord seulement, et hors d'une restauration ou d'une reconstruction en cours, `git fetch origin --tags`, puis, en une commande :

```
python .claude/skills/release/scripts/porte-version.py brouillon vX.Y.Z <SHA complet> && git push origin <SHA complet>:refs/tags/vX.Y.Z
```

Le tag part de la machine du mainteneur : posé par le `GITHUB_TOKEN`, il ne déclencherait pas
`deploy.yml`. Suivre le run, en fond :

```
gh run list --workflow deploy.yml --branch vX.Y.Z
gh run watch <run> --exit-status
```

**En échec, la page reste en brouillon.** Lire le journal, puis `infra/README.md`, « Ce qu'un échec
laisse ». Un incident passager se relance par `gh workflow run deploy.yml --ref vX.Y.Z`. Un défaut du
code se corrige sur `main` et sort sous le numéro suivant, un tag posé ne se déplaçant pas :
`matiere` part de la dernière version **publiée**, la nouvelle page reprend donc ce qu'annonçait celle
restée en brouillon, qui le reste. Si la production est abîmée, proposer au mainteneur le retour arrière ci-dessous.

## 4. Publier

```
python .claude/skills/release/scripts/porte-version.py deploiement vX.Y.Z && gh release edit vX.Y.Z --tag vX.Y.Z --draft=false --verify-tag
```

`--verify-tag` ne s'omet jamais, ni `--tag` : sans le premier, publier crée le tag absent ; sans le
second, `gh` ignore le premier sans le dire (source de `gh` 2.94.0, `release/edit/edit.go`).
Relire la page publiée par `gh release view vX.Y.Z` et en donner le lien.

## Retirer une version

**Ni le tag ni la page ne se suppriment** : le retour arrière relance un tag. Chaque geste attend
l'accord du mainteneur.

- **Un défaut ordinaire** — la version corrigée sort par ce skill, puis la page fautive reçoit en
  tête « Corrigée par la [X.Y.Z](lien). »
- **Une version dangereuse** — perte de données, faille, application inutilisable :
  1. le serveur revient au plus haut tag antérieur déjà déployé avec succès —
     `gh run list --workflow deploy.yml --status success --json headBranch,createdAt` — et dont la
     page n'est pas « Retirée » : `gh workflow run deploy.yml --ref <ce tag>`, sans migration
     descendante (`infra/README.md`, « Retour arrière ») ;
  2. la page s'ouvre par « **Retirée** — <la raison>. Prenez la <X.Y.Z>. », et son APK est enlevé
     s'il y en a un, par `gh release delete-asset` ;
  3. la version qui la remplace part d'elle (« Depuis la <X.Y.Z retirée> ») et redit ce qu'elle
     apportait, le serveur étant revenu avant elle ; publiée, elle devient la version à prendre de la
     page retirée.

La page se modifie par `gh release edit vX.Y.Z --notes-file <page>`, à partir du texte lu juste
avant. Retirer une page n'agit pas sur les téléphones : une application dangereuse déjà installée se
bloque par `CLIENT_BUILD_MIN`, dont #39 porte la procédure. Un secret publié se révoque
(`documents/setup/rotation-des-secrets.md`).
