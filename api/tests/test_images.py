"""Toute image tirée est-elle épinglée par empreinte — et suivie par qui la rafraîchit ?

Cadrage §13.10, « Images épinglées par empreinte ». L'invariant est réparti sur des fichiers que
deux écosystèmes Dependabot différents rafraîchissent — `docker` sur chaque Dockerfile du produit,
`docker-compose` sur `infra/` — et le bot conserve la forme `tag@sha256:…` ; ce garde vise la main
qui ajoute une image par tag seul, ou qui retire une empreinte pour « débloquer » un build. Aucun
test de code ne peut le voir : les tests parlent aux services, jamais à l'image qui les porte.
Les Dockerfiles se lisent dans l'index de git (`dockerfiles`) : un Dockerfile ajouté est gardé
sans qu'on l'inscrive nulle part, et le témoin rougit pour qu'on le voie.

Trois choses que le bot ne voit pas, gardées ici parce que rien d'autre ne les garde :

- une image tirée **hors d'une ligne `FROM`** (`COPY --from=<image>`) : son parseur ne lit que
  ces lignes, l'empreinte ne serait jamais rafraîchie — d'où « tout `COPY --from` nomme une
  étape » ;
- le bot propose aussi les **tags voisins** (`python:3.14-slim`, `postgres:18`), pas seulement
  l'empreinte suivante : un tel build passerait en vert et livrerait un interpréteur que
  `api/.python-version` n'a pas choisi, ou une base d'une autre majeure que celle de la CI ;
- les images des `services:` de `ci.yml`, qu'aucun écosystème ne suit : la CI doit tester sur les
  images que le compose fait tourner (§13.6), et seul un test peut tenir les deux à égalité — et
  la majeure de PostgreSQL à celle de l'image de production.

Ce qui **n'est pas** tiré n'a pas d'empreinte à porter : un service qui construit son image
(`build:`) la nomme, il ne la tire pas ; et un service de production qui désigne une image que ce
dépôt construit — par une variable de `IMAGES_DU_DEPOT`, sous garde `:?` — nomme une image que la
CI publie, par le `deploiement.env` qu'écrit `infra/deployer.sh` : son empreinte est sur le `FROM`
de son Dockerfile, pas dans le compose. Ce sont ces deux règles, pas un nom de service, qui
excluent : une interpolation posée sur un service tiers ne l'exempte de rien, seule une variable
de la liste le fait.

**Chaque famille porte son témoin** : un paramétrage vide ne rougit jamais, et une population qui
rétrécit parce qu'un motif ne lit plus le fichier est un garde qui disparaît en silence. Les deux
familles paramétrées et l'inclusion des `COPY --from` ont un témoin séparé ; les deux autres tests
sont écrits en une égalité d'ensembles, où l'ensemble vide est un rouge.
"""

import re
from pathlib import Path
from typing import Any

import pytest
from conftest import (
    CI,
    COMPOSE,
    COMPOSE_PROD,
    COMPOSES,
    DOCKERFILE,
    DOCKERFILE_POSTGRES,
    PYTHON_VERSION,
    RACINE,
    dockerfiles,
    document_yaml,
    etapes_du_dockerfile,
    instructions_du_dockerfile,
    nom_du_fichier,
    sans_empreinte,
    tags_de,
)

EMPREINTE = re.compile(r"^\S+:[\w][\w.-]*@sha256:[0-9a-f]{64}$")
"""La forme `image:tag@sha256:<64 hexadécimaux>` : le tag reste, lisible, l'empreinte fige.

Le tag seul est refusé, l'empreinte seule aussi — sans tag, personne ne sait plus ce qu'elle fige,
et Dependabot ne sait plus la suivre.
"""

COPIE_DEPUIS = re.compile(r"^COPY\s.*?--from=(?P<source>\S+)", re.I | re.M)
"""La source d'un `COPY --from=…` — une étape de ce Dockerfile, ou une image tirée en douce."""


def _relatif(dockerfile: Path) -> str:
    """`api/Dockerfile` : le nom d'un Dockerfile dans les rapports, et dans le témoin."""
    return dockerfile.relative_to(RACINE).as_posix()


def _sources_des_copies(dockerfile: Path = DOCKERFILE) -> list[str]:
    """La source de chaque `COPY --from=…` d'un Dockerfile, dans l'ordre."""
    return COPIE_DEPUIS.findall(instructions_du_dockerfile(dockerfile))


IMAGES_DU_DEPOT = {"ARPENDO_IMAGE", "POSTGRES_IMAGE"}
"""Les variables du `deploiement.env` du serveur qui désignent une image construite par ce dépôt.

Celle du paquet (`api/Dockerfile`) et celle de la base (`infra/postgres/Dockerfile`) : le job
`image` de la CI les construit, le job `publication` les pousse sur `ghcr.io`. Une liste et non un
motif : ajouter une image du dépôt est une décision.
"""

IMAGE_DU_DEPOT = re.compile(rf"^\$\{{(?:{'|'.join(sorted(IMAGES_DU_DEPOT))}):\?")
"""Une référence d'image qui interpole l'une de ces variables, sous garde `:?`."""


def _images_tirees_du_compose(compose: Path) -> dict[str, str]:
    """Les images d'un compose que Docker **tire** d'un registre, par nom de service."""
    services: dict[str, dict[str, Any]] = document_yaml(compose)["services"]
    return {
        nom: str(bloc.get("image", ""))
        for nom, bloc in services.items()
        if "build" not in bloc and not IMAGE_DU_DEPOT.match(str(bloc.get("image", "")))
    }


def test_le_depot_construit_les_images_attendues() -> None:
    """Témoin positif des paramétrages par Dockerfile — rougit à toute image ajoutée ou ôtée."""
    assert {_relatif(d) for d in dockerfiles()} == {
        "api/Dockerfile",
        "infra/postgres/Dockerfile",
        # Le serveur d'essai SSE de #157, hors du produit : épinglé, mais Dependabot ne le suit pas.
        "essais/sse/Dockerfile",
    }, "témoin : les Dockerfiles du dépôt ont changé"


def test_le_dockerfile_declare_les_etapes_attendues() -> None:
    """Témoin positif des paramétrages sur le Dockerfile — rougit à toute étape ajoutée ou ôtée.

    Par noms d'étapes et non par compte : l'échec dit laquelle manque ou apparaît.
    """
    assert [etape for _, etape in etapes_du_dockerfile()] == ["uv", "build", None], (
        "témoin : les étapes du Dockerfile ont changé"
    )


IMAGES_TIREES_ATTENDUES = {COMPOSE: {"postgres"}, COMPOSE_PROD: {"caddy"}}
"""Témoin par compose : la production tire `caddy` ; sa base est une image du dépôt."""


@pytest.mark.parametrize("compose", COMPOSES, ids=nom_du_fichier)
def test_le_compose_tire_les_images_attendues(compose: Path) -> None:
    """Témoin positif du compose — rougit à tout service tiré en plus, pour forcer la discussion."""
    assert set(_images_tirees_du_compose(compose)) == IMAGES_TIREES_ATTENDUES[compose], (
        f"témoin : les services tirés de {compose.name} ont changé"
    )


@pytest.mark.parametrize(
    ("dockerfile", "image"),
    [
        pytest.param(dockerfile, image, id=f"{_relatif(dockerfile)}-{rang}")
        for dockerfile in dockerfiles()
        for rang, (image, _) in enumerate(etapes_du_dockerfile(dockerfile))
    ],
)
def test_chaque_image_de_base_d_un_dockerfile_porte_une_empreinte(
    dockerfile: Path, image: str
) -> None:
    assert EMPREINTE.match(image), f"{_relatif(dockerfile)} tire {image!r} sans empreinte"


@pytest.mark.parametrize(
    ("compose", "service", "image"),
    [
        pytest.param(compose, service, image, id=f"{compose.name}-{service}")
        for compose in COMPOSES
        for service, image in sorted(_images_tirees_du_compose(compose).items())
    ],
)
def test_chaque_image_tiree_du_compose_porte_une_empreinte(
    compose: Path, service: str, image: str
) -> None:
    assert EMPREINTE.match(image), f"{service} de {compose.name} tire {image!r} sans empreinte"


@pytest.mark.parametrize("dockerfile", dockerfiles(), ids=_relatif)
def test_tout_copy_from_nomme_une_etape_du_dockerfile(dockerfile: Path) -> None:
    """Toute source d'un `COPY --from` est une étape nommée de ce Dockerfile — jamais une image.

    Une source qui n'est pas une étape est une image tirée en douce, que Dependabot ne suivra
    jamais. L'inclusion seule : la réciproque (« toute étape nommée est copiée ») interdirait
    l'idiome `AS runtime` sur l'étape finale, dont rien ne copie. Le témoin est le test suivant.
    """
    etapes_nommees = {etape for _, etape in etapes_du_dockerfile(dockerfile) if etape}
    sources = set(_sources_des_copies(dockerfile))
    assert sources <= etapes_nommees, (
        f"`COPY --from` depuis {sorted(sources - etapes_nommees)} dans {_relatif(dockerfile)} : "
        "Dependabot ne les suivra pas"
    )


def test_le_dockerfile_copie_depuis_les_etapes_attendues() -> None:
    """Témoin positif du test précédent — rougit si le motif cesse de lire un `COPY --from`."""
    assert set(_sources_des_copies()) == {"uv", "build"}, (
        "témoin : les sources de `COPY --from` attendues ont changé"
    )


def test_l_image_python_est_celle_que_le_projet_epingle() -> None:
    """`api/.python-version` choisit l'interpréteur ; le Dockerfile ne peut pas en livrer un autre.

    Dependabot proposera `python:3.14-slim` comme il propose une empreinte : ce test rend cette PR
    rouge, pour qu'un humain la tranche en montant les deux fichiers ensemble. L'ensemble vide —
    plus aucun `FROM python` reconnu — est un rouge, pas un vert par défaut.
    """
    assert PYTHON_VERSION.exists(), f"{PYTHON_VERSION.name} manque sous api/ : qui choisit Python ?"
    version = PYTHON_VERSION.read_text(encoding="utf-8").strip()
    versions = {
        tag.split("-", 1)[0]
        for tag in tags_de("python", (image for image, _ in etapes_du_dockerfile()))
    }
    assert versions == {version}, (
        f"le Dockerfile livre Python {sorted(versions)}, `api/.python-version` dit {version} : "
        "les monter ensemble"
    )


def test_la_ci_teste_sur_les_images_que_le_compose_fait_tourner() -> None:
    """Mêmes services, même `image:tag` dans les `services:` de la CI et dans le compose local.

    Seul le compose porte l'empreinte, seul lui est suivi par Dependabot ; la CI doit tester sur
    la même chose — sinon les migrations ne sont prouvées sur rien. **Le contrat est une
    égalité**, dans les deux sens : la CI ne cesse pas de lever un service en silence, et le
    compose local ne tire rien que la suite ne teste. Un outil de confort du poste (`adminer`,
    `mailpit`) n'a donc pas sa place ici tel quel : le jour où l'un arrive, Compose a le mot pour
    « pas levé par défaut » — `profiles:` — et c'est cette clé qui l'exclura, comme `build:`
    exclut l'image du paquet. Pas avant.
    """
    jobs = document_yaml(CI)["jobs"]
    assert "ci" in jobs, f"le job de tests de ci.yml ne s'appelle plus `ci` : {sorted(jobs)}"
    assert "services" in jobs["ci"], "le job `ci` ne lève plus aucun service"
    services_de_la_ci = {nom: bloc["image"] for nom, bloc in jobs["ci"]["services"].items()}
    services_du_compose = {
        nom: sans_empreinte(image) for nom, image in _images_tirees_du_compose(COMPOSE).items()
    }
    assert services_de_la_ci == services_du_compose, (
        f"CI {services_de_la_ci} ≠ compose {services_du_compose} : monter les deux ensemble"
    )


def test_postgres_est_de_la_meme_majeure_en_local_en_ci_et_en_production() -> None:
    """Une seule majeure de PostgreSQL : le compose local, la CI, et l'image de production.

    ADR `backend-03` : PostgreSQL 17 partout. La CI qui joue les migrations sur une autre majeure
    que la production ne prouverait rien. Majeure et non empreinte : Dependabot monte le compose
    et le Dockerfile par deux PR distinctes, et une égalité d'empreintes rougirait chacune.
    """
    sources = {
        "compose local": [document_yaml(COMPOSE)["services"]["postgres"]["image"]],
        "CI": [document_yaml(CI)["jobs"]["ci"]["services"]["postgres"]["image"]],
        _relatif(DOCKERFILE_POSTGRES): [i for i, _ in etapes_du_dockerfile(DOCKERFILE_POSTGRES)],
    }
    majeures = {
        source: [tag.split(".", 1)[0] for tag in tags_de("postgres", images)]
        for source, images in sources.items()
    }
    assert all(len(lues) == 1 for lues in majeures.values()), (
        f"une image `postgres` et une seule par source attendue : {majeures}"
    )
    (majeure, *autres) = {lue for (lue,) in majeures.values()}
    assert not autres and majeure.isdigit(), (
        f"majeures de PostgreSQL divergentes ou illisibles : {majeures} — les monter ensemble"
    )
