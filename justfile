# Commandes du projet — support unique tenu à jour (`.claude/rules/contraintes.md`).
# `.claude/pipeline.config.md` et `.github/workflows/ci.yml` n'appellent que ces recettes :
# quand une commande change, elle change ICI, à un seul endroit.
#
# Monorepo : `api/` en Python (uv) — dont le worker, second point d'entrée du même paquet —
# et `app/` en Flutter.

# Version du SDK Flutter : `.fvmrc` à la racine en est la source unique, dans TOUS les
# environnements. Seul le *fournisseur* diffère, parce que le besoin diffère : en local, FVM isole
# cette version des autres projets de la machine ; en CI, le runner est jetable et dédié, donc
# `subosito/flutter-action` lit le même `.fvmrc` et met `flutter` sur le PATH sans couche FVM.
#
# On vise le lien `.fvm/flutter_sdk` que FVM pose dans le projet, PAS la commande `fvm` : sous
# Windows elle s'installe en `fvm.bat`, que Git Bash ne sait pas résoudre, et son dossier n'est
# pas dans le PATH par défaut. Le lien, lui, marche dans tous les shells sans rien configurer.
# `.fvm/` est ignoré par git : sur un clone neuf, `fvm install` le recrée depuis `.fvmrc`.
# La CI n'a pas de lien — elle surcharge via FLUTTER_CMD / DART_CMD.
#
# Ne jamais écrire `flutter` ou `dart` nus dans une recette : ce serait le SDK global du PATH,
# dont la version n'a aucune raison de correspondre, et l'épinglage deviendrait décoratif.
# `justfile_directory()` rend un chemin Windows à antislashs, que `sh` interprète comme des
# échappements et avale (`E:\Projets` devient `E:Projets`). On normalise en slashs : Windows les
# accepte partout, et le chemin traverse alors n'importe quel shell intact.
# Le `.env` de la racine alimente l'environnement des recettes — `just test` en a besoin, puisque
# `Settings` ne lit que l'environnement (cadrage §13.9 règle 5) et n'ouvre aucun fichier. Sans
# effet en CI : une variable déjà posée dans l'environnement l'emporte sur le `.env`, et le runner
# n'en a de toute façon aucun. Absent du poste, le fichier est ignoré sans erreur.
set dotenv-load := true

# Une variable ne s'évalue que pour les recettes qui la lisent : `editeur` interroge le Unity CLI,
# que seules les recettes du client demandent, et que la CI n'a pas.
set lazy := true

racine := replace(justfile_directory(), '\', '/')
flutter := env('FLUTTER_CMD', racine / '.fvm/flutter_sdk/bin/flutter')
dart := env('DART_CMD', racine / '.fvm/flutter_sdk/bin/dart')

default:
    @just --list

# ─── Agrégats — ce que `cycle-pr` appelle sur le poste ─────────────────────────

# La CI ne lance pas ces agrégats : chacun de ses jobs nomme ses recettes, pour que chaque suite
# n'y tourne qu'une fois. `install-client` n'entre pas dans `install` : il demande Unity.
install: install-api install-app
test: test-api test-app test-client test-android test-pipeline
lint: lint-api lint-app lint-client lint-android
fmt: fmt-api fmt-app fmt-client
fmt-check: fmt-check-api fmt-check-app fmt-check-client

# ─── api/ (Python) — api HTTP et worker, un seul paquet ───────────────────────

# `working-directory` plutôt que `cd X && …` : l'attribut ne dépend d'aucun shell, là où `&&`
# n'existe pas en PowerShell 5.1 — la seule version présente sous Windows 11.

[working-directory('api')]
install-api:
    uv sync

[working-directory('api')]
test-api:
    uv run pytest --cov=src --cov-fail-under=85

# Les gardes de `.claude/settings.json` (`.claude/tests/`), par le pytest de l'environnement
# d'`api/` : la pipeline n'a pas de dépendance à elle. Ni service ni `.env`.
[working-directory('api')]
test-pipeline:
    uv run pytest ../.claude/tests

# Une seule cible côté `api/`, pour la boucle TDD de `cycle-pr` ; pendant Flutter : `test-one-app`.
# OPTIONS passe à pytest après la cible : `--junitxml` du harnais de mutation (`mutation.py`).
[positional-arguments]
[working-directory('api')]
test-one CIBLE *OPTIONS:
    uv run pytest "$@"

[working-directory('api')]
lint-api:
    uv run ruff check .

# `ruff format` ne s'arrête pas aux `.py` : il découvre aussi les **fichiers Markdown** et
# reformate les blocs ```` ```python ```` qu'ils contiennent (également `py`, `py3`, `pyi`,
# `pycon`). Un exemple de code ajouté à un README passe donc par le formateur, et `fmt-check-api`
# échoue dessus comme sur n'importe quel module — piège d'autant plus surprenant que la recette
# ne nomme que `api/`.
[working-directory('api')]
fmt-api:
    uv run ruff format .

[working-directory('api')]
fmt-check-api:
    uv run ruff format --check .

[working-directory('api')]
typecheck:
    uv run mypy --strict src tests

# ─── migrations (Alembic, jamais au démarrage — cadrage §13.9 règle 3) ────────

# Applique les migrations sur la base du `.env`. Dans un conteneur éphémère, même commande :
# `docker compose -f infra/docker-compose.yml --env-file .env run --rm api alembic upgrade head`.
[working-directory('api')]
migrate:
    uv run alembic upgrade head

# Génère une migration par comparaison des modèles au schéma réel. Le fichier produit est à
# RELIRE avant commit : zone sensible « migrations de schéma » (`.claude/pipeline.config.md`).
[working-directory('api')]
migration MSG:
    uv run alembic revision --autogenerate -m "{{MSG}}"

# ─── app/ (Flutter) ────────────────────────────────────────────────────────────

# `&&` place `l10n` APRÈS le corps, jamais avant : `gen-l10n` a besoin de
# `flutter_localizations`, que seul `pub get` met dans l'arbre.
[working-directory('app')]
install-app: && l10n
    "{{flutter}}" pub get

# Textes de l'app. `app_fr.arb` est la seule source versionnée : le script en dérive la locale de
# test `fr-XA` (+30 % de longueur, marqueurs), puis `gen-l10n` écrit la classe. Les deux sorties
# sont ignorées par git, donc régénérées à chaque `just install` — en CI comme sur un clone neuf.
[working-directory('app')]
l10n:
    "{{dart}}" run tool/allonger_arb.dart
    "{{flutter}}" gen-l10n

[working-directory('app')]
test-app:
    "{{flutter}}" test

# Une seule cible côté `app/` (chemin relatif à `app/`), pendant de `test-one`
[working-directory('app')]
test-one-app CIBLE:
    "{{flutter}}" test {{CIBLE}}

[working-directory('app')]
lint-app:
    "{{flutter}}" analyze

[working-directory('app')]
fmt-app:
    "{{dart}}" format .

# `--output none` est indispensable : `dart format` ÉCRIT par défaut, et `--set-exit-if-changed`
# ne règle que le code de sortie. Sans lui, la vérification reformate les fichiers qu'elle contrôle.
[working-directory('app')]
fmt-check-app:
    "{{dart}}" format --output none --set-exit-if-changed .

# Lance l'app sur l'émulateur ou l'appareil branché, configurée depuis le `.env` de la racine
# (chargé par `set dotenv-load`). `env_var` échoue avec un message clair si la variable manque —
# le pendant, côté recette, du refus de démarrer de l'app.
#
# Les deux réglages Sentry prennent `env` et son défaut vide, PAS `env_var` : absente et vide y
# veulent dire la même chose — Sentry désactivé pour le DSN, tout envoyer pour le taux —, là où
# `API_BASE_URL` manquante est un trou qui doit faire échouer la recette. Côté api, `Settings`
# exige au contraire `SENTRY_SAMPLE_RATE` : la dissymétrie est voulue et documentée dans
# `.env.example`, l'application ne pouvant pas refuser de démarrer pour un garde-fou de coût.
#
# Toutes les valeurs sont entre guillemets : elles viennent d'un `.env` que personne ne valide, et
# une valeur portant une espace se découperait sinon en deux arguments — le SDK recevrait un
# réglage tronqué au lieu d'échouer lisiblement.
[working-directory('app')]
run:
    "{{flutter}}" run --dart-define=API_BASE_URL="{{env_var("API_BASE_URL")}}" --dart-define=SENTRY_DSN="{{env("SENTRY_DSN", "")}}" --dart-define=SENTRY_SAMPLE_RATE="{{env("SENTRY_SAMPLE_RATE", "")}}"

[working-directory('app')]
build:
    "{{flutter}}" build appbundle --dart-define=API_BASE_URL="{{env_var("API_BASE_URL")}}" --dart-define=SENTRY_DSN="{{env("SENTRY_DSN", "")}}" --dart-define=SENTRY_SAMPLE_RATE="{{env("SENTRY_SAMPLE_RATE", "")}}"

# ─── client/ (Unity, Kotlin, .NET) — ADR client-08, décision 2 ────────────────

# Le dossier `Editor` de l'éditeur du projet, celui de la version que nomme
# `client/ProjectSettings/ProjectVersion.txt`, trouvé par le Unity CLI : aucun chemin du poste
# n'est écrit ici. Vide sans le Unity CLI, comme en CI. Le CLI rend sous Windows un chemin à
# antislashs, que `cygpath -m` passe en slashs ; aucun antislash doublé dans ce backtick : sous
# Windows, il arrive divisé par deux au shell (mesuré le 13 décembre 2026, just 1.58.0).
editeur := `v=$(sed -n 's/^m_EditorVersion: *//p' client/ProjectSettings/ProjectVersion.txt | tr -d '\r'); unity=$(unity editors -i --format tsv --no-header 2>/dev/null | awk -F'\t' -v v="$v" '$1 == v { print $4 }'); [ -z "$unity" ] || dirname "$(cygpath -m "$unity" 2>/dev/null || printf %s "$unity")"`
android-unity := editeur / 'Data/PlaybackEngines/AndroidPlayer'

# Le JDK du harnais Gradle : sur le poste, celui que livre l'éditeur, le JDK 17 de la page de
# compatibilité d'Unity (ADR client-06, décision 4) ; sans le Unity CLI, `JAVA_HOME` — en CI, le
# JDK 17 par défaut de l'image. Le SDK Android est celui de `ANDROID_HOME`, plateforme 36.
jdk := if editeur == '' { env('JAVA_HOME') } else { android-unity / 'OpenJDK' }

# Le domaine, hors d'Unity (ADR client-03) : `dotnet` trouve `global.json` dans ce dossier.
[working-directory('client/dotnet')]
test-client:
    dotnet test

# FILTRE : un fragment du nom complet du test, ou une expression de `dotnet test --filter`.
# OPTIONS passe à `dotnet test` après lui — `--logger trx` du harnais de mutation (`mutation.py`) :
# `--filter` prend le premier argument, le reste suit.
[positional-arguments]
[working-directory('client/dotnet')]
test-one-client FILTRE *OPTIONS:
    dotnet test --filter "$@"

# `--no-incremental` : une compilation à jour ne réémet pas ses avertissements, et un CS1591
# compilé par `dotnet test` passerait (mesuré le 13 décembre 2026, bloc 3 de #156).
[working-directory('client/dotnet')]
lint-client:
    dotnet build -warnaserror --no-incremental

# Lancé sur la solution : sur un seul projet, `dotnet format` saute ceux qu'il référence.
[working-directory('client/dotnet')]
fmt-client:
    dotnet format

[working-directory('client/dotnet')]
fmt-check-client:
    dotnet format --verify-no-changes

# Les tests JVM des bibliothèques `.androidlib`, par leur harnais (ADR client-06).
[working-directory('client/android')]
test-android:
    JAVA_HOME="{{jdk}}" ./gradlew test

# FILTRE : une classe ou une méthode de test, jokers permis (`*Tuiles*`).
# ponytail: un seul module ; avec `Pont`, un module sans test qui réponde au filtre ferait échouer
# `--tests` (« No tests found ») — viser alors la tâche du module, `:capture:testDebugUnitTest`.
[positional-arguments]
[working-directory('client/android')]
test-one-android FILTRE:
    JAVA_HOME="{{jdk}}" ./gradlew testDebugUnitTest --tests "$1"

# Le test instrumenté de `Capture` (h3-java par `newSystemInstance()`), sur l'appareil branché.
#
# `--device-id <série>`, ici comme pour `run-client` : l'appareil d'`adb devices` à viser. Quand adb
# liste un même téléphone deux fois sous Windows, par son adresse `IP:port` et par son nom mDNS,
# Gradle refuse le `:` d'un nom de dossier de sortie et bundletool perd l'appareil (mesuré par
# #165) : viser le nom mDNS. Gradle reçoit la série par `ANDROID_SERIAL`, la variable d'adb
# (https://developer.android.com/tools/adb, « Send commands to a specific device »), dont
# `ConnectedDeviceProvider` d'AGP ne garde que les séries qu'elle nomme (lu le 14 décembre 2026) :
# https://android.googlesource.com/platform/tools/base/+/refs/heads/main/build-system/builder/src/main/java/com/android/builder/testing/ConnectedDeviceProvider.java
# Sans l'option, rien ne change : une `ANDROID_SERIAL` du shell reste celle que lit Gradle.
[arg('SERIE', long='device-id')]
[working-directory('client/android')]
test-android-appareil SERIE='':
    {{ if SERIE == '' { '' } else { 'ANDROID_SERIAL=' + quote(SERIE) } }} JAVA_HOME="{{jdk}}" ./gradlew :capture:connectedDebugAndroidTest

[working-directory('client/android')]
lint-android:
    JAVA_HOME="{{jdk}}" ./gradlew lint

# Les tests Unity, poste seul : la CI n'a pas Unity (ADR client-04). EditMode puis PlayMode, nos
# seuls tests, ceux dont le nom complet commence par `Arpendo.` : ceux que livre le SDK restent
# dehors. FILTRE, un fragment du nom, remplace cette sélection.
#
# Palier 2 si un éditeur Pipeline est ouvert sur ce projet : il recompile, puis teste sans
# redémarrer. EditMode y tourne en synchrone, et un échec y nomme ses tests. PlayMode ne s'y lance
# qu'en asynchrone, et l'état d'un run qui échoue n'y est qu'une « Unknown error » (Pipeline 1.1.0,
# mesuré le 13 décembre 2026) : son détail est au palier 1. Palier 1 sinon : un éditeur en batch par
# mode, rapport et journal sous `client/Logs/`. Un vert vide ne prouverait rien : sans filtre,
# chaque mode doit trouver des tests ; avec un filtre, au moins l'un des deux.
[positional-arguments]
[script('bash')]
[working-directory('client')]
test-unity FILTRE='':
    set -euo pipefail
    filtre="${1:-}"
    trouves=0
    # Un mode où le filtre ne trouve rien ne rend pas un compte nul, mais l'une de ces erreurs.
    vide='No EditMode tests matched|No selected tests found'
    bilan() { # mode, tests, échecs
        echo "$1 : ${2:-?} tests, ${3:-?} en échec"
        [ -n "$2" ] && [ "${3:-1}" -eq 0 ] || return 1
        [ "$2" -gt 0 ] || [ -n "$filtre" ] || { echo "$1 : aucun test sans filtre, la suite a disparu"; return 1; }
        trouves=$((trouves + $2))
    }
    palier2() {
        unity recompile .
        if sortie=$(unity command test run --mode editor --filter-type TestName --filter "${filtre:-Arpendo.}" --result-only); then
            bilan editor "$(grep -c '"fullName"' <<< "$sortie")" 0
        elif grep -q -E "$vide" <<< "$sortie"; then
            bilan editor 0 0
        else
            echo "$sortie"; return 1
        fi
        lancement=$(unity command test run --mode playmode --filter-type TestName --filter "${filtre:-Arpendo.}" --async-tests true --result-only)
        id=$(sed -n 's/.*"id": *"\([0-9a-f]*\)".*/\1/p' <<< "$lancement" | tail -n 1)
        while etat=$(unity command test status --id "$id" --detail summary --result-only); grep -q '"status": *"running"' <<< "$etat"; do sleep 2; done
        if grep -q -E "$vide" <<< "$etat"; then
            bilan playmode 0 0
        elif grep -q '"status": *"completed"' <<< "$etat"; then
            bilan playmode "$(sed -n 's/.*"total": *\([0-9]*\).*/\1/p' <<< "$etat")" "$(sed -n 's/.*"failed": *\([0-9]*\).*/\1/p' <<< "$etat")"
        else
            echo "$etat"; echo "playmode : en échec ou en panne ; le détail au palier 1 : unity close client, puis just test-unity"; return 1
        fi
    }
    palier1() {
        for mode in EditMode PlayMode; do
            rm -f "Logs/tests-$mode.xml"
            unity test . --mode "$mode" --filter "${filtre:-^Arpendo\.}" --output "Logs/tests-$mode.xml" -- -nographics -logFile "Logs/tests-$mode.log" || true
            racine=$(grep -o '<test-run [^>]*>' "Logs/tests-$mode.xml" 2>/dev/null) || echo "aucun rapport : voir client/Logs/tests-$mode.log"
            grep -o '<test-case [^>]* fullname="[^"]*"[^>]* result="Failed"' "Logs/tests-$mode.xml" 2>/dev/null | sed 's/.* fullname="\([^"]*\)".*/en échec : \1/' || true
            bilan "$mode" "$(sed -n 's/.* total="\([0-9]*\)".*/\1/p' <<< "$racine")" "$(sed -n 's/.* failed="\([0-9]*\)".*/\1/p' <<< "$racine")"
        done
    }
    if unity status --project-path . >/dev/null 2>&1; then palier2; else palier1; fi
    [ "$trouves" -gt 0 ] || { echo "aucun test ne correspond au filtre « $filtre »"; exit 1; }

# Un éditeur en batch sur `client/`, journal sous `client/Logs/JOURNAL`, puis rendu de la main ; en
# cas d'échec, la fin du journal. Unity refuse d'ouvrir deux fois un même dossier : un éditeur
# ouvert sur ce projet arrête la recette avant.
[positional-arguments]
[working-directory('client')]
_batch JOURNAL *ARGUMENTS:
    @! unity status --project-path . >/dev/null 2>&1 || { echo "Un éditeur est ouvert sur client/ : le fermer (unity close client) avant ce batch." >&2; exit 1; }
    journal="Logs/$1"; shift; unity run . --log-file "$journal" --no-tail -- -nographics "$@" || { tail -n 40 "$journal"; exit 1; }

# L'import d'un clone ou d'un worktree, en batch : il résout les paquets — le SDK Mapbox par son URL
# git —, importe et compile le projet, puis rend la main, sans tests. Geste 2 du provisionnement
# d'un worktree par `pr-paralleles` (ADR client-08, « Conséquences »).
install-client: (_batch "install-client.log")

# L'AAB, par `Construire.Aab()`, seule porte de la build (ADR client-02, décision 4.11), vers
# `client/Build/Arpendo.aab` ; poste seul.
build-client: (_batch "build-client.log" "-executeMethod" "Arpendo.Editeur.Construire.Aab")

# L'AAB construit, installé sur l'appareil branché par le bundletool que livre l'éditeur : un AAB
# s'installe par les APK que `build-apks` en tire pour l'appareil, et `install-apks` les pousse par
# l'adb de `ANDROID_HOME` (« build, puis `adb install` » de l'ADR client-08). Les APK sont signés
# par la clé de débogage du poste, `~/.android/debug.keystore`. L'option `--device-id=` de
# `build-apks --connected-device` et d'`install-apks` vise un appareil parmi plusieurs
# (https://developer.android.com/tools/bundletool, « Generate a device-specific set of APKs » et
# « Deploy APKs to a connected device »).
# `--device-id <série>` la passe : voir `test-android-appareil`.
[arg('SERIE', long='device-id')]
[script('bash')]
[working-directory('client')]
run-client SERIE='': build-client
    set -euo pipefail
    bundletool() { "{{jdk}}/bin/java" -jar "{{android-unity}}"/Tools/bundletool-all-*.jar "$@"; }
    appareil=({{ if SERIE == '' { '' } else { quote('--device-id=' + SERIE) } }})
    bundletool build-apks --bundle=Build/Arpendo.aab --output=Build/Arpendo.apks --connected-device --overwrite "${appareil[@]}"
    bundletool install-apks --apks=Build/Arpendo.apks "${appareil[@]}"

# Les deux gardes du dépôt, que le job `client` lance (ADR client-04, décision 1) : les paires
# `.meta` sous `client/Assets/`, et la taille des fichiers ajoutés ou modifiés depuis BASE.
garde-meta:
    python .github/scripts/gardes.py meta

[positional-arguments]
garde-taille BASE='origin/main':
    python .github/scripts/gardes.py taille "$1"

# La porte entre `Reglages.cs` et le YAML commité : rejouer `Reglages.Appliquer()` en batch ne
# change rien à `client/ProjectSettings/` ni à `client/Assets/Settings/`. Le rejeu part de ces
# dossiers identiques à l'index, sans fichier non suivi — un écart d'avant le rendrait muet — ; un
# écart d'après nomme ses chemins : le YAML commité ne suit plus `Reglages`. Témoin rouge : un
# réglage que pose `Reglages`, changé dans le YAML puis indexé.
# Rejoue `Reglages.Appliquer()` et rougit si le YAML de réglages change ; poste seul, sans Unity en CI.
garde-reglages: (_reglages-a-l-index "avant le rejeu") (_batch "garde-reglages.log" "-executeMethod" "Arpendo.Editeur.Reglages.Appliquer") && (_reglages-a-l-index "après le rejeu de Reglages.Appliquer()")

# Refuse, chemins nommés, si le YAML de réglages diffère de l'index ou porte un fichier non suivi.
# `status` voit les deux ; seule sa colonne de l'arbre de travail compte, un changement indexé non.
[positional-arguments]
[script('bash')]
_reglages-a-l-index MOMENT:
    set -euo pipefail
    dossiers=(client/ProjectSettings client/Assets/Settings)
    suivis=$(git ls-files -- "${dossiers[@]}" | wc -l)
    [ "$suivis" -gt 0 ] || { echo "aucun fichier suivi sous ${dossiers[*]} : la garde ne verrait rien" >&2; exit 1; }
    etat=$(git status --porcelain --untracked-files=normal -- "${dossiers[@]}")
    ecarts=$(grep -v '^. ' <<< "$etat" || true)
    [ -z "$ecarts" ] || { echo "$1, écarts à l'index :" >&2; echo "$ecarts" >&2; echo "remise en état avant un nouveau rejeu : git restore -- ${dossiers[*]}" >&2; echo "puis, pour les non suivis, que git restore ne retire pas : git clean -n -- ${dossiers[*]} (les voir), git clean -f -- ${dossiers[*]} (les retirer)" >&2; exit 1; }
    echo "$1 : les $suivis fichiers suivis de ${dossiers[*]} sont ceux de l'index, aucun non suivi"

# ─── infra/ ────────────────────────────────────────────────────────────────────

# `--env-file` est indispensable : avec `-f infra/…`, le répertoire de projet de Compose est
# `infra/`, et c'est `infra/.env` qu'il chercherait. On lui désigne celui de la racine, le seul
# du dépôt. Les chemins relatifs du fichier compose, eux, restent résolus depuis `infra/`.
#
# `--build` : sans lui, `just up` relance l'image telle qu'elle était au dernier build, et une
# dépendance ajoutée entre-temps manque à l'exécution — une panne dont la cause n'est nulle part
# dans le code qu'on vient d'écrire. Le coût est nul quand rien n'a bougé : les couches du
# Dockerfile ne se reconstruisent que si `pyproject.toml` ou `uv.lock` changent.
up:
    docker compose -f infra/docker-compose.yml --env-file .env up -d --build

# Reprend les sources du worker. Elles sont montées comme celles de l'api, mais lui ne recharge pas
# à chaud : il n'y a pas d'équivalent de `--reload` pour une boucle asyncio. `--env-file` est
# indispensable ici pour la même raison que ci-dessus — sans lui, Compose cherche son `.env` dans
# `infra/` et refuse de démarrer sur `UVICORN_TIMEOUT_GRACEFUL_SHUTDOWN` manquant.
restart-worker:
    docker compose -f infra/docker-compose.yml --env-file .env restart worker
