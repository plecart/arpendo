"""Le compose de production applique-t-il, service par service, la table de durcissement du §13.10 ?

Cadrage §13.10, « Durcissement des conteneurs » : une table de mesures dont l'issue #45 exige que
chacune soit **lisible dans le fichier**. Lisible, c'est bien ; tenue par un test, c'est mieux —
un `read_only: true` retiré « pour débloquer un déploiement » ne se remarque pas dans un diff de
soixante lignes, et personne ne lève cette pile sur le poste. Ce module lit le fichier comme YAML,
sans Docker ; ce que seul Docker peut dire (le `config` qui interpole, la validation du Caddyfile)
est joué par le job `image` de la CI.

Chaque ligne de la table est un test, ou une clause d'un test paramétré sur les services : la table
est la spécification, le fichier est l'implémentation, et ce module est ce qui les compare.

Deux mesures viennent de l'image plutôt que du compose pour les services bâtis sur l'image du
paquet : `USER` et `HEALTHCHECK` sont dans `api/Dockerfile`, une seule déclaration pour tous les
environnements. Le garde va les y lire plutôt que d'exiger une redite dans le compose.

La base a ses propres gardes (ADR `backend-03`, décision 2 ; décision 4 de #153) : les trois
réglages d'archivage de `postgres`, les données en lecture seule dans `pg-backup`, le marqueur en
lecture seule dans le `worker`, un même réglage de WAL-G des deux côtés, chaque secret sous `:?`
avec sa valeur de poste — et un tour de la boucle de `pg-backup`, joué par `sh` avec un faux
`wal-g`. Aucune sauvegarde réelle (décision 7) : la première preuve est le déploiement, #47.
"""

import os
import re
import subprocess
from collections.abc import Callable, Iterator
from functools import partial
from itertools import pairwise
from pathlib import Path, PurePosixPath
from typing import Any, NamedTuple

import pytest
import yaml
from conftest import (
    CADDYFILE,
    COMPOSE_PROD,
    DOCKERFILE,
    DOCKERFILE_POSTGRES,
    ENV_EXAMPLE,
    document_yaml,
    instructions_du_dockerfile,
    secondes,
    services_du_paquet,
)

UTILISATEURS_PRIVILEGIES = {"root", "0"}
"""Les écritures de `user:` (ou de `USER`) qui désignent root — interdites à chaque service."""

REAJOUTS_DE_CAPACITE = {"caddy": ["NET_BIND_SERVICE"]}
"""Le seul réajout que la table tolère (« réajout explicite si strictement nécessaire »).

`caddy`, et une seule capacité : le binaire de l'image officielle porte une capacité de fichier
(`getcap` → `cap_net_bind_service=ep`), et un `exec` échoue quand elle manque à l'ensemble
*bounding* — mesuré. Le port 443, lui, n'est pas privilégié dans un conteneur Docker. Tout autre
réajout, sur tout autre service, rougit ici : la liste est le contrat.
"""

PORTS_PUBLIES = {"caddy": ["443:443/tcp"]}
"""« Un seul port publié » : `caddy` sur 443, en TCP, rien d'autre — quelle que soit la syntaxe.

Le protocole fait partie du contrat : un UDP 443 publié « en plus » annoncerait un HTTP/3 que le
Caddyfile désactive, et une normalisation qui l'oublierait laisserait passer cette écriture-là.
"""

LE_CADDYFILE = CADDYFILE.read_text(encoding="utf-8")
"""Le Caddyfile du dépôt ; les témoins en lisent des copies fautives, en mémoire."""

GRACE_PERIOD = re.compile(r"^\s*grace_period\s+(\S+)(?:\s+#.*)?\s*$", re.M)
"""Le délai que Caddy s'accorde pour fermer ses connexions à l'arrêt — unité lue par `secondes`.

Un commentaire de fin de ligne est du Caddyfile légal : le motif le tolère, sinon une écriture
valide produirait le message « ne pose pas de grace_period », faux.
"""


def _services() -> dict[str, dict[str, Any]]:
    """Les services du compose de production, par nom."""
    services: dict[str, dict[str, Any]] = document_yaml(COMPOSE_PROD)["services"]
    return services


def _par_service() -> list[Any]:
    return [pytest.param(nom, bloc, id=nom) for nom, bloc in sorted(_services().items())]


def _garanti_par_le_dockerfile(nom: str, instruction: str) -> str | None:
    """L'argument de `instruction` dans `api/Dockerfile`, pour un service du paquet.

    Un service du paquet (`services_du_paquet`, la seule règle d'identité) tourne sur l'image que
    `api/Dockerfile` construit : ce qu'il déclare vaut pour le service. Pour une image tirée, rien
    n'est garanti — `None`.
    """
    if nom not in services_du_paquet(COMPOSE_PROD):
        return None
    trouve = re.search(rf"^{instruction}\s+(.+)$", DOCKERFILE.read_text(encoding="utf-8"), re.M)
    return trouve[1].strip() if trouve else None


class Montage(NamedTuple):
    """Un volume monté dans un service : sa source, sa cible, et s'il est en lecture seule."""

    source: str
    cible: str
    lecture_seule: bool


def _montages(bloc: dict[str, Any]) -> list[Montage]:
    """Les volumes d'un service, syntaxe courte (`source:cible[:mode]`) ou longue (`source:`).

    La syntaxe courte se découpe sur `:` : une source interpolée sous garde (`${…:?…}`) s'écrit
    donc en syntaxe longue, et c'est ce que fait le compose.
    """
    montages = []
    for volume in bloc.get("volumes", []):
        if isinstance(volume, str):
            # Un chemin seul est la cible d'un volume anonyme : il n'a pas de source.
            parties = volume.split(":") if ":" in volume else ["", volume]
            source, cible, mode = (*parties, "")[:3]
            montages.append(Montage(source, cible, "ro" in mode.split(",")))
        else:
            source, cible = str(volume.get("source", "")), str(volume.get("target", ""))
            montages.append(Montage(source, cible, volume.get("read_only") is True))
    return montages


def _port(publie: Any) -> str:
    """Un port publié en `[ip:]hôte:conteneur/protocole`, écrit court (`"443:443"`) ou long.

    Tout ce qui distingue deux publications est rendu — `host_ip` s'il y en a une, le protocole
    toujours, `tcp` à défaut comme Compose — pour que les deux syntaxes convergent vers la même
    chaîne : ni un `/udp` ni une boucle locale ne s'évaporent dans l'une des deux.
    """
    if isinstance(publie, dict):
        hote = f"{publie['host_ip']}:" if publie.get("host_ip") else ""
        protocole = publie.get("protocol", "tcp")
        return f"{hote}{publie.get('published', '')}:{publie.get('target', '')}/{protocole}"
    court = str(publie)
    return court if "/" in court else f"{court}/tcp"


def _tmpfs(bloc: dict[str, Any]) -> list[str]:
    """Les cibles `tmpfs` d'un service, clé courte `tmpfs:` ou volume long `type: tmpfs`."""
    cibles = [str(cible).split(":", 1)[0] for cible in bloc.get("tmpfs", [])]
    cibles += [
        str(volume["target"])
        for volume in bloc.get("volumes", [])
        if isinstance(volume, dict) and volume.get("type") == "tmpfs"
    ]
    return cibles


def test_le_compose_de_production_declare_les_services_attendus() -> None:
    """Témoin positif des paramétrages : les cinq services, la base et sa sauvegarde comprises."""
    assert set(_services()) == {"caddy", "api", "worker", "postgres", "pg-backup"}, (
        "témoin : les services du compose de production ont changé"
    )


def test_seul_caddy_publie_un_port_et_c_est_443() -> None:
    """« Un seul port publié » — lu sur tous les services à la fois, pas seulement sur `caddy`."""
    publies = {nom: [_port(p) for p in bloc.get("ports", [])] for nom, bloc in _services().items()}
    assert {nom: ports for nom, ports in publies.items() if ports} == PORTS_PUBLIES, (
        f"ports publiés : {publies} ; attendu {PORTS_PUBLIES}, et rien d'autre"
    )


@pytest.mark.parametrize(("nom", "bloc"), _par_service())
def test_chaque_service_tourne_sous_un_utilisateur_non_root(nom: str, bloc: dict[str, Any]) -> None:
    """« Jamais de conteneur applicatif en root » : `user:` ici, ou `USER` dans le Dockerfile."""
    utilisateur = str(bloc.get("user") or _garanti_par_le_dockerfile(nom, "USER") or "")
    assert utilisateur, (
        f"`{nom}` n'a ni `user:` ni `USER` d'image : l'image tirée décide, et c'est root"
    )
    assert utilisateur.split(":")[0] not in UTILISATEURS_PRIVILEGIES, f"`{nom}` tourne en root"


@pytest.mark.parametrize(("nom", "bloc"), _par_service())
def test_chaque_service_a_un_systeme_de_fichiers_en_lecture_seule(
    nom: str, bloc: dict[str, Any]
) -> None:
    """`read_only: true` + au moins un `tmpfs` : rien d'écrit ailleurs que là où on l'a décidé."""
    assert bloc.get("read_only") is True, f"`{nom}` n'est pas en `read_only: true`"
    assert _tmpfs(bloc), f"`{nom}` est en lecture seule sans aucun `tmpfs` : où écrit-il ?"


@pytest.mark.parametrize(("nom", "bloc"), _par_service())
def test_chaque_service_abandonne_toutes_les_capacites(nom: str, bloc: dict[str, Any]) -> None:
    """`cap_drop: ALL`, puis les seuls réajouts du contrat ; `no-new-privileges` partout."""
    assert bloc.get("cap_drop") == ["ALL"], f"`{nom}` ne fait pas `cap_drop: [ALL]`"
    assert bloc.get("cap_add", []) == REAJOUTS_DE_CAPACITE.get(nom, []), (
        f"`{nom}` réajoute {bloc.get('cap_add')} : seul {REAJOUTS_DE_CAPACITE} est toléré"
    )
    assert "no-new-privileges:true" in bloc.get("security_opt", []), (
        f"`{nom}` n'active pas `no-new-privileges`"
    )


@pytest.mark.parametrize(("nom", "bloc"), _par_service())
def test_chaque_service_est_borne_redemarre_et_sonde(nom: str, bloc: dict[str, Any]) -> None:
    """Limites de ressources, `restart: unless-stopped`, `healthcheck` : le bas de la table."""
    assert bloc.get("mem_limit"), (
        f"`{nom}` n'a pas de `mem_limit` : un emballement emporte la machine"
    )
    assert bloc.get("cpus"), f"`{nom}` n'a pas de `cpus`"
    assert bloc.get("restart") == "unless-stopped", f"`{nom}` n'a pas `restart: unless-stopped`"
    assert bloc.get("healthcheck") or _garanti_par_le_dockerfile(nom, "HEALTHCHECK"), (
        f"`{nom}` n'a pas de `healthcheck`, ni ici ni dans le Dockerfile du paquet"
    )


MEMOIRE_DES_SERVICES = 1536
"""Mo : ce que les plafonds des cinq services peuvent réunir, dimensionnés pour les 2 Go d'une CPX12
et gardés sur la CX23 (ADR `backend-13`, « Décision », point 3, et « Corrigé le »)."""

MEMOIRE_PENDANT_UN_DEPLOIEMENT = 1856
"""Mo : les mêmes, plus la migration éphémère — un second conteneur du service `api`, que le
déployeur lance pendant que la pile tourne."""


def test_les_plafonds_de_tous_les_services_tiennent_dans_la_machine() -> None:
    """Un `mem_limit` par service ne protège que si leur somme tient : sinon c'est le noyau qui
    choisit sa victime, `postgres` compris. Et aucun `cpus` n'atteint un vCPU : un service
    emballé laisse aux autres, et à SSH, de quoi répondre. La migration d'un déploiement s'ajoute à
    la pile, aux plafonds de l'`api` : agrandir l'`api` compte deux fois."""
    services = _services()
    memoire = {nom: int(bloc["mem_limit"].removesuffix("m")) for nom, bloc in services.items()}
    assert sum(memoire.values()) <= MEMOIRE_DES_SERVICES, (
        f"{sum(memoire.values())} Mo de plafonds, {MEMOIRE_DES_SERVICES} au plus : {memoire}"
    )
    deploiement = sum(memoire.values()) + memoire["api"]
    assert deploiement <= MEMOIRE_PENDANT_UN_DEPLOIEMENT, (
        f"{deploiement} Mo pendant un déploiement, {MEMOIRE_PENDANT_UN_DEPLOIEMENT} au plus"
    )
    processeur = {nom: bloc["cpus"] for nom, bloc in services.items() if bloc["cpus"] >= 1}
    assert not processeur, f"services qui peuvent prendre un vCPU entier : {processeur}"


@pytest.mark.parametrize(("nom", "bloc"), _par_service())
def test_aucun_service_ne_monte_le_socket_docker(nom: str, bloc: dict[str, Any]) -> None:
    """« Socket Docker jamais monté » : ce serait une évasion triviale vers root sur l'hôte."""
    fautifs = [montage.source for montage in _montages(bloc) if "docker.sock" in montage.source]
    assert not fautifs, f"`{nom}` monte {fautifs}"


def _choisissent_leur_journal(services: dict[str, dict[str, Any]]) -> set[str]:
    """Les services qui déclarent `logging:`, quel qu'en soit le pilote."""
    return {nom for nom, bloc in services.items() if "logging" in bloc}


@pytest.mark.parametrize(("nom", "bloc"), _par_service())
def test_aucun_service_ne_choisit_son_journal(nom: str, bloc: dict[str, Any]) -> None:
    """Le pilote `journald` vient du démon Docker (ADR `backend-14`) ; un `logging:` l'emporterait.

    Les lignes du service échapperaient alors à la seule rétention qui tienne les 30 jours de la
    politique de confidentialité, adresse IP comprise.
    """
    assert not _choisissent_leur_journal({nom: bloc}), f"`{nom}` déclare {bloc['logging']}"


@pytest.mark.parametrize(
    ("ancre", "ajout", "attendus"),
    [
        pytest.param(
            "\n  caddy:\n", "    logging: {driver: json-file}\n", {"caddy"}, id="un-service"
        ),
        pytest.param(
            "\nx-durci: &durci\n",
            "  logging: {options: {max-size: 10m}}\n",
            set(_services()),
            id="bloc-commun",
        ),
    ],
)
def test_le_garde_voit_un_service_qui_choisit_son_journal(
    ancre: str, ajout: str, attendus: set[str]
) -> None:
    """Témoin, sur des composes fautifs en mémoire : déclaré en propre, ou hérité de `x-durci`."""
    compose = COMPOSE_PROD.read_text(encoding="utf-8")
    assert compose.count(ancre) == 1, f"témoin : {ancre!r} n'est plus au compose"
    fautif = yaml.safe_load(compose.replace(ancre, ancre + ajout))
    assert _choisissent_leur_journal(fautif["services"]) == attendus


def test_l_api_ne_croit_que_le_reseau_du_compose() -> None:
    """`FORWARDED_ALLOW_IPS` est le CIDR du sous-réseau déclaré, littéral — jamais `*`.

    Uvicorn ne réécrit `request.client` que pour un pair de cette liste (cadrage §13.7) ; le
    sous-réseau est **fixé** par `ipam`, sinon Docker en choisit un à chaque création du réseau et
    la valeur littérale cesserait de correspondre sans qu'aucune erreur ne le dise.
    """
    reseaux: dict[str, Any] = document_yaml(COMPOSE_PROD)["networks"]
    sous_reseaux = [
        str(config.get("subnet", ""))
        for reseau in reseaux.values()
        for config in (reseau.get("ipam", {}).get("config") or [])
    ]
    assert len(sous_reseaux) == 1, f"un seul sous-réseau fixé attendu, lu {sous_reseaux}"
    confiance = str(_services()["api"]["environment"].get("FORWARDED_ALLOW_IPS", ""))
    assert confiance == sous_reseaux[0], (
        f"`api` croit {confiance!r}, le sous-réseau déclaré est {sous_reseaux[0]!r}"
    )
    assert "*" not in confiance


def test_le_caddyfile_vide_le_flux_sans_attendre() -> None:
    """§13.7 : « le vidage immédiat doit être configuré explicitement » — `flush_interval -1`.

    Sur tout le `reverse_proxy`, sans matcher : le chemin de la route SSE ne se recopie pas, et le
    défaut de Caddy (vidage sur `text/event-stream` seulement) est une heuristique qu'on ne veut pas
    devoir connaître. Lu tel quel, le Caddyfile n'étant pas du YAML.
    """
    assert re.search(r"^\s*flush_interval\s+-1\s*$", LE_CADDYFILE, re.M), (
        "le Caddyfile ne pose pas `flush_interval -1` : la SSE arriverait par paquets en production"
    )


@pytest.mark.parametrize(("nom", "bloc"), _par_service())
def test_chaque_service_porte_un_delai_d_arret_explicite(nom: str, bloc: dict[str, Any]) -> None:
    """§13.7 : « à porter explicitement dans le fichier compose », jamais le défaut de Docker.

    Le défaut de Docker dépend de la version — 1 s sur 29.2.1, mesuré. `test_compose.py` garde
    l'ordre borne uvicorn / délai pour les points d'entrée du paquet ; ceci garde la **présence**
    du délai sur chaque service, `caddy` compris : il tient la moitié client de chaque flux SSE.
    """
    assert bloc.get("stop_grace_period"), (
        f"`{nom}` n'a pas de `stop_grace_period` : Docker s'en tient à son défaut, 1 s sur 29.2.1"
    )


def test_caddy_ferme_ses_connexions_avant_que_docker_n_abrege() -> None:
    """Même ordre que borne uvicorn / délai Docker, côté proxy : `grace_period` sous le délai.

    Sans `grace_period`, Caddy attend ses connexions ouvertes **indéfiniment** (« eternal grace
    period » dans son journal, mesuré) : c'est le SIGKILL de Docker qui trancherait, et les flux
    SSE côté client tomberaient brutalement au lieu d'être fermés proprement.
    """
    grace = GRACE_PERIOD.search(LE_CADDYFILE)
    assert grace, (
        "le Caddyfile ne pose pas de `grace_period` : Caddy attendrait ses connexions sans fin"
    )
    delai = str(_services()["caddy"].get("stop_grace_period", ""))
    assert delai, "`stop_grace_period` de caddy absent"
    assert secondes(grace[1]) < secondes(delai), (
        f"Caddy s'accorde {grace[1]} là où Docker le tue à {delai} : le SIGKILL arrive le premier"
    )


OPTIONS_GLOBALES = "{"
"""L'ouverture du bloc d'options globales, en tête du Caddyfile."""

SITE = "{$SITE_DOMAIN} {"
"""L'ouverture du bloc de `arpendo.fr`, dont le domaine vient de l'environnement de `caddy`."""

RELAIS = ["/v1/auth/nonce", "/v1/compte/suppression-web"]
"""Les deux routes de l'api que `arpendo.fr` relaie (ADR `backend-07`, `backend-10`, `backend-12`).

Au chemin exact, sans joker : le path matcher de Caddy est exact par défaut (doc Caddy « Request
matchers », lue le 22 décembre 2026), et le reste de l'api ne s'atteint que par son domaine.
"""

LETS_ENCRYPT = "https://acme-v02.api.letsencrypt.org/directory"
"""Le répertoire ACME de production de Let's Encrypt (doc Let's Encrypt « ACME Protocol Updates »,
« API Endpoints », lue le 22 décembre 2026)."""


def _directives(ouverture: str, caddyfile: str = LE_CADDYFILE) -> list[list[str]]:
    """Les lignes d'un bloc de premier niveau du Caddyfile, découpées en mots, sans commentaires.

    Le bloc va de la ligne `ouverture` à la première accolade fermante en début de ligne : les
    blocs imbriqués sont indentés, et leurs lignes sont rendues avec les autres.
    """
    bloc = re.search(rf"^{re.escape(ouverture)}\n(.*?)^\}}", caddyfile, re.M | re.S)
    assert bloc, f"le Caddyfile n'ouvre pas de bloc `{ouverture}`"
    lignes = (ligne.strip() for ligne in bloc[1].splitlines())
    return [ligne.split() for ligne in lignes if ligne and not ligne.startswith("#")]


def _du_site(directive: str, caddyfile: str = LE_CADDYFILE) -> list[list[str]]:
    """Les arguments de chaque ligne de `arpendo.fr` qui commence par ce mot."""
    return [mots for nom, *mots in _directives(SITE, caddyfile) if nom == directive]


def _valeurs_de_poste() -> dict[str, str]:
    """Les valeurs que `.env.example` pose, par variable — vides comprises."""
    lignes = ENV_EXAMPLE.read_text(encoding="utf-8").splitlines()
    return {cle: valeur for cle, egal, valeur in (ligne.partition("=") for ligne in lignes) if egal}


def test_le_site_ne_relaie_a_l_api_que_ses_deux_routes() -> None:
    """Un seul `reverse_proxy` sur `arpendo.fr`, vers `api:8000`, borné aux deux chemins exacts.

    La page de suppression de #155 appelle l'api depuis sa propre origine, sans CORS. Un relais
    plus large — un joker, un `reverse_proxy` sans matcher — ouvrirait toute l'api sous un second
    domaine.
    """
    relais = _du_site("reverse_proxy")
    assert len(relais) == 1, f"`arpendo.fr` porte {len(relais)} `reverse_proxy`, un seul attendu"
    matcher, *amonts = relais[0]
    assert amonts == ["api:8000"], f"`arpendo.fr` relaie vers {amonts}, attendu `api:8000`"
    assert matcher.startswith("@"), f"le relais de `arpendo.fr` n'est pas borné : {matcher!r}"
    definitions = _du_site(matcher)
    assert definitions == [["path", *RELAIS]], (
        f"`{matcher}` est défini par {definitions} ; attendu le seul `path {' '.join(RELAIS)}`"
    )


SITE_COMPRESSE_SANS_LES_RELAIS = {
    "encode": [["@hors_relais"]],
    "@hors_relais": [["not", "path", *RELAIS]],
}
"""La seule compression attendue : tout `arpendo.fr`, sauf les deux routes relayées à l'api."""


def _compression(caddyfile: str = LE_CADDYFILE) -> dict[str, list[list[str]]]:
    """Ce que `arpendo.fr` compresse : sa directive `encode`, et le matcher qui la borne."""
    encode = _du_site("encode", caddyfile)
    matchers = {mots[0] for mots in encode if mots and mots[0].startswith("@")}
    return {"encode": encode} | {nom: _du_site(nom, caddyfile) for nom in sorted(matchers)}


@pytest.mark.parametrize(
    ("ligne", "fautive"),
    [
        pytest.param("\tencode @hors_relais\n", "", id="absente"),
        pytest.param("\tencode @hors_relais\n", "\tencode\n", id="partout"),
        pytest.param("\tencode @hors_relais\n", "\tencode @api\n", id="relais"),
        pytest.param(f"not path {RELAIS[0]} ", "not path ", id="un-relais-compresse"),
    ],
)
def test_le_garde_voit_chaque_compression_fautive(ligne: str, fautive: str) -> None:
    """Témoin, sur des Caddyfile fautifs en mémoire."""
    assert ligne in LE_CADDYFILE
    assert _compression(LE_CADDYFILE.replace(ligne, fautive)) != SITE_COMPRESSE_SANS_LES_RELAIS


def test_le_garde_voit_une_compression_sur_l_api() -> None:
    """Témoin, en mémoire : la seconde moitié du garde ci-dessous."""
    ouverture = "{$API_DOMAIN} {"
    fautif = LE_CADDYFILE.replace(f"{ouverture}\n", f"{ouverture}\n\tencode\n")
    assert "encode" in {nom for nom, *_ in _directives(ouverture, fautif)}


def test_le_site_compresse_ses_fichiers_et_pas_ce_que_rend_l_api() -> None:
    """Sans `encode`, le grand signe part en entier : 216 Ko, au lieu de 16 au plus (#249,
    décision 9).

    Aucun `encode` sur le domaine de l'api : Caddy y passe le flux SSE sans le tamponner (cadrage
    §13.7), et l'api compresse elle-même l'état complet d'une partie (§7.1).
    """
    assert _compression() == SITE_COMPRESSE_SANS_LES_RELAIS
    assert "encode" not in {nom for nom, *_ in _directives("{$API_DOMAIN} {")}


def test_le_site_sert_le_reste_depuis_un_repertoire_du_depot_monte_en_lecture_seule() -> None:
    """Hors des deux relais, `file_server` sert `infra/site/`, que `caddy` ne peut pas écrire.

    Le contenu des pages a ses propres gardes, `test_site.py`.
    """
    racines = _du_site("root")
    assert len(racines) == 1 and racines[0][:1] == ["*"], f"racine de `arpendo.fr` : {racines}"
    racine = racines[0][1]
    assert _du_site("file_server") == [[]], "`arpendo.fr` ne sert pas ses fichiers"
    montes = [m for m in _montages(_services()["caddy"]) if m.cible == racine]
    assert montes == [Montage("./site", racine, True)], (
        f"`caddy` monte {racine} ainsi : {montes} ; attendu `infra/site/` en lecture seule"
    )


def test_le_domaine_du_site_a_sur_le_poste_une_valeur_distincte_de_celui_de_l_api() -> None:
    """Deux sites Caddy ne se partagent pas une adresse."""
    poste = _valeurs_de_poste()
    assert poste.get("SITE_DOMAIN") not in {None, "", poste.get("API_DOMAIN")}, (
        f"valeurs de poste : SITE_DOMAIN={poste.get('SITE_DOMAIN')!r}, "
        f"API_DOMAIN={poste.get('API_DOMAIN')!r} — attendues non vides et distinctes"
    )


def _sans_garde(environnement: dict[str, str]) -> list[str]:
    """Les variables qu'un service ne reçoit pas de la variable de même nom, sous `:?`."""
    return [nom for nom, valeur in environnement.items() if not valeur.startswith(f"${{{nom}:?")]


@pytest.mark.parametrize(
    "valeur",
    [
        pytest.param("${GOOGLE_WEB_CLIENT_ID}", id="nue"),
        pytest.param("${GOOGLE_WEB_CLIENT_ID?absente}", id="vide-admise"),
        pytest.param("${GOOGLE_WEB_CLIENT_ID:-}", id="defaut-vide"),
        pytest.param("${GOOGLE_CLIENT_ID:?absente}", id="autre-variable"),
        pytest.param("1-a.apps.googleusercontent.com", id="recopiee"),
        pytest.param("", id="vide"),
    ],
)
def test_le_garde_voit_chaque_variable_recue_sans_garde(valeur: str) -> None:
    """Témoin, sur des valeurs fautives en mémoire."""
    assert _sans_garde({"GOOGLE_WEB_CLIENT_ID": valeur}) == ["GOOGLE_WEB_CLIENT_ID"]


def test_caddy_recoit_sous_garde_chaque_variable_du_caddyfile() -> None:
    """Ce que le Caddyfile lit de l'environnement et ce que `caddy` reçoit sont le même ensemble.

    Une variable absente ou vide, Caddy la remplace par rien (doc Caddy « Environment variables »,
    lue le 25 décembre 2026) : une adresse de site disparaîtrait, ou la page de suppression
    recevrait un identifiant de client vide. Sous `:?`, Compose refuse avant.
    """
    lignes = LE_CADDYFILE.splitlines()
    code = "\n".join(ligne for ligne in lignes if not ligne.lstrip().startswith("#"))
    lues = set(re.findall(r"\{\$(\w+)", code))
    assert lues == {"API_DOMAIN", "SITE_DOMAIN", "GOOGLE_WEB_CLIENT_ID"}, (
        f"variables lues par le Caddyfile : {sorted(lues)}"
    )
    recues: dict[str, str] = _services()["caddy"]["environment"]
    assert set(recues) == lues, f"`caddy` reçoit {sorted(recues)}, le Caddyfile lit {sorted(lues)}"
    assert _sans_garde(recues) == [], "variables que `caddy` reçoit sans garde `:?`"


Politique = dict[str, set[str]]
"""Une politique de sécurité du contenu : les sources de chaque directive."""

POLITIQUE_SANS_SCRIPT: Politique = {
    "default-src": {"'none'"},
    "style-src": {"'self'"},
    "font-src": {"'self'"},
    "img-src": {"'self'"},
    "base-uri": {"'none'"},
    "form-action": {"'none'"},
    "frame-ancestors": {"'none'"},
}
"""La politique de tout `arpendo.fr`, hors de la page de suppression (#155, décision 7), avec les
polices du site (#249)."""

POLITIQUE_DE_LA_SUPPRESSION: Politique = {
    **POLITIQUE_SANS_SCRIPT,
    "script-src": {"'self'", "https://accounts.google.com/gsi/client"},
    "style-src": {"'self'", "'unsafe-inline'", "https://accounts.google.com/gsi/style"},
    "img-src": {"'self'", "data:"},
    "frame-src": {"https://accounts.google.com/gsi/"},
    "connect-src": {"'self'", "https://accounts.google.com/gsi/"},
}
"""La même, plus ce que demande Google Identity Services, et rien d'autre : la source ou la
mesure de chaque ajout est dans `documents/setup/google-oauth.md` §3."""

UNSAFE_TOLERE = {("@suppression", "style-src", "'unsafe-inline'")}
"""Le seul `unsafe-` du site : les styles en ligne, sur la page de suppression. Jamais un script."""

CHEMIN_DE_LA_SUPPRESSION = ["path_regexp", "^/suppression-du-compte$"]
"""Le seul chemin, une fois normalisé par Caddy, qui reçoit la politique large. Une expression
régulière, parce que `path` ignore la casse (doc Caddy « Request matchers », lue le 25 décembre
2026)."""


def _en_tetes_du_site(caddyfile: str = LE_CADDYFILE) -> dict[str, dict[str, str]]:
    """Les `header` de `arpendo.fr` : par matcher (`""` sans), la valeur de chaque champ."""
    en_tetes: dict[str, dict[str, str]] = {}
    for mots in _du_site("header", caddyfile):
        matcher = mots.pop(0) if mots[0].startswith(("@", "/", "*")) else ""
        champ, *valeur = mots
        champs = en_tetes.setdefault(matcher, {})
        assert champ not in champs, f"{champ} posé deux fois sous {matcher!r}"
        champs[champ] = " ".join(valeur).strip('"')
    return en_tetes


def _politique(en_tete: str) -> Politique:
    """Une politique de sécurité du contenu, lue de son en-tête.

    Le navigateur ne garde que la première de deux directives de même nom, un `dict` la dernière :
    un doublon est refusé.
    """
    directives = [directive.split() for directive in en_tete.split(";")]
    politique = {nom: set(sources) for nom, *sources in directives}
    assert len(politique) == len(directives), f"directive en double : {en_tete}"
    return politique


def _politiques_du_site() -> dict[str, Politique]:
    """Les politiques de sécurité du contenu de `arpendo.fr`, par matcher."""
    return {
        matcher: _politique(champs["Content-Security-Policy"])
        for matcher, champs in _en_tetes_du_site().items()
        if "Content-Security-Policy" in champs
    }


def _unsafe_refuses(politiques: dict[str, Politique]) -> set[tuple[str, str, str]]:
    """Chaque `unsafe-` hors de `UNSAFE_TOLERE` : le matcher, la directive et la source."""
    presents = {
        (matcher, directive, source)
        for matcher, politique in politiques.items()
        for directive, sources in politique.items()
        for source in sources
        if "unsafe-" in source.lower()
    }
    return presents - UNSAFE_TOLERE


def test_toute_reponse_du_site_porte_les_en_tetes_communs() -> None:
    """Sans matcher : pages, fichiers, 404 et relais compris."""
    assert _en_tetes_du_site().get("") == {
        "X-Content-Type-Options": "nosniff",
        "Referrer-Policy": "strict-origin-when-cross-origin",
    }


def test_seule_la_page_de_suppression_autorise_un_script() -> None:
    """La politique sans script est le défaut ; la large ne vaut qu'à l'adresse de la page.

    Deux matchers dont l'un est la négation de l'autre : toute requête en satisfait un et un seul,
    si bien qu'aucun `header` n'écrase l'autre, quel que soit l'ordre où Caddy les exécute.
    """
    assert _politiques_du_site() == {
        "@hors_suppression": POLITIQUE_SANS_SCRIPT,
        "@suppression": POLITIQUE_DE_LA_SUPPRESSION,
    }
    assert _du_site("@suppression") == [CHEMIN_DE_LA_SUPPRESSION]
    assert _du_site("@hors_suppression") == [["not", *CHEMIN_DE_LA_SUPPRESSION]]


@pytest.mark.parametrize(
    ("matcher", "directive", "source"),
    [
        ("@suppression", "script-src", "'unsafe-inline'"),
        ("@suppression", "script-src", "'unsafe-eval'"),
        ("@suppression", "script-src", "'unsafe-hashes'"),
        ("@suppression", "script-src", "'UNSAFE-INLINE'"),
        ("@suppression", "default-src", "'unsafe-inline'"),
        ("@hors_suppression", "style-src", "'unsafe-inline'"),
        ("@hors_suppression", "script-src", "'unsafe-inline'"),
    ],
)
def test_le_garde_voit_chaque_unsafe_refuse(matcher: str, directive: str, source: str) -> None:
    """Témoin, sur des politiques fautives en mémoire : le garde du site s'appuie sur lui."""
    assert _unsafe_refuses({matcher: {directive: {"'self'", source}}}) == {
        (matcher, directive, source)
    }


def test_aucun_script_unsafe_et_les_styles_en_ligne_sur_la_seule_page_de_suppression() -> None:
    """Un script en ligne, injecté dans une page, ne tourne pas — page de suppression comprise."""
    assert _unsafe_refuses(_politiques_du_site()) == set()


def test_la_fenetre_de_google_garde_le_lien_avec_la_page_de_suppression() -> None:
    """`same-origin-allow-popups`, et sur cette page seule : `same-origin` couperait la fenêtre de
    connexion de la page qui l'ouvre (même guide de Google, « Cross Origin Opener Policy »)."""
    isolees = {
        matcher: champs["Cross-Origin-Opener-Policy"]
        for matcher, champs in _en_tetes_du_site().items()
        if "Cross-Origin-Opener-Policy" in champs
    }
    assert isolees == {"@suppression": "same-origin-allow-popups"}


CONFIGURATION = "/configuration.json"
"""Le chemin où la page de suppression lit l'identifiant du client Web (#155, décision 9)."""


def test_les_pages_se_servent_sans_extension() -> None:
    """`/confidentialite` rend `confidentialite.html` ; sans repli, un inconnu reste un 404."""
    assert _du_site("try_files") == [["{path}", "{path}.html"]]


def test_l_adresse_en_html_de_chaque_page_renvoie_a_son_adresse() -> None:
    """Servie à son chemin en `.html`, la page de suppression n'aurait pas son script : ni champ, ni
    message. Une cible écrite en toutes lettres, jamais composée du chemin demandé."""
    pages = sorted((CADDYFILE.parent / "site").glob("*.html"))
    attendues = [[f"/{page.name}", f"/{page.stem}", "permanent"] for page in pages]
    assert sorted(_du_site("redir")) == attendues


def test_la_page_recoit_l_identifiant_que_verifie_l_api() -> None:
    """`/configuration.json` rend `GOOGLE_WEB_CLIENT_ID`, la variable que l'api lit comme `aud`."""
    corps = '`{"google_web_client_id":"{$GOOGLE_WEB_CLIENT_ID}"}`'
    assert _du_site("respond") == [[CONFIGURATION, corps]]
    assert _en_tetes_du_site().get(CONFIGURATION) == {"Content-Type": "application/json"}


@pytest.mark.parametrize(
    ("lecture", "juste", "fautif"),
    [
        pytest.param(
            partial(_du_site, "try_files"),
            "try_files {path} {path}.html",
            "try_files {path} {path}.html /suppression-du-compte.html",
            id="inconnu-servi",
        ),
        pytest.param(
            partial(_du_site, "try_files"),
            "try_files {path} {path}.html",
            "",
            id="chemins-non-resolus",
        ),
        pytest.param(
            partial(_du_site, "redir"),
            "redir /suppression-du-compte.html /suppression-du-compte permanent",
            "",
            id="redirection-absente",
        ),
        pytest.param(
            partial(_du_site, "redir"),
            "redir /suppression-du-compte.html /suppression-du-compte permanent",
            "redir /suppression-du-compte.html /suppression-du-compte",
            id="redirection-temporaire",
        ),
        pytest.param(
            partial(_du_site, "respond"),
            '"{$GOOGLE_WEB_CLIENT_ID}"',
            '"1-a.apps.googleusercontent.com"',
            id="identifiant-recopie",
        ),
        pytest.param(
            partial(_du_site, "respond"),
            "respond /configuration.json",
            "respond /config.json",
            id="autre-chemin",
        ),
        pytest.param(
            _en_tetes_du_site,
            "header /configuration.json Content-Type application/json",
            "",
            id="type-absent",
        ),
        pytest.param(
            _en_tetes_du_site,
            "Content-Type application/json",
            "Content-Type text/html",
            id="type-html",
        ),
    ],
)
def test_le_lecteur_du_site_voit_chaque_forme_fautive(
    lecture: Callable[[str], Any], juste: str, fautif: str
) -> None:
    """Témoin, sur une copie fautive du Caddyfile en mémoire : les trois gardes ci-dessus comparent
    ces lectures à leur valeur attendue."""
    assert LE_CADDYFILE.count(juste) == 1, f"témoin : `{juste}` n'est plus au Caddyfile"
    assert lecture(LE_CADDYFILE.replace(juste, fautif)) != lecture(LE_CADDYFILE)


def test_caddy_n_emet_ses_certificats_que_par_let_s_encrypt() -> None:
    """L'émetteur est épinglé : l'enregistrement CAA `0 issue "letsencrypt.org"` suffit alors.

    Par défaut, Caddy essaie Let's Encrypt puis ZeroSSL (doc Caddy « Automatic HTTPS », « Issuer
    fallback », lue le 22 décembre 2026) : un CAA qui n'autorise que Let's Encrypt ferait échouer
    ce repli en silence. Un seul `acme_ca`, dans les options globales, et aucun autre émetteur.
    """
    assert ["acme_ca", LETS_ENCRYPT] in _directives(OPTIONS_GLOBALES), (
        f"les options globales n'épinglent pas `acme_ca {LETS_ENCRYPT}`"
    )
    emetteurs = re.findall(r"^\s*(acme_ca|cert_issuer|issuer)\b", LE_CADDYFILE, re.M)
    assert emetteurs == ["acme_ca"], f"émetteurs déclarés dans le Caddyfile : {emetteurs}"


ARCHIVAGE = {"archive_mode": "on", "archive_command": "wal-g wal-push %p", "archive_timeout": "60"}
"""L'archivage continu de l'ADR `backend-03`, décision 2 : chaque WAL part chez WAL-G, et un WAL
incomplet part au bout d'une minute — on perd au plus une minute environ."""

PGDATA = "/var/lib/postgresql/data"
"""Le répertoire des données dans l'image officielle `postgres:17` (`ENV PGDATA` de l'image)."""

VARIABLES_DE_LA_BASE = {
    "POSTGRES_PASSWORD",
    "WALG_SSH_PREFIX",
    "SSH_PORT",
    "SSH_USERNAME",
    "SSH_PRIVATE_KEY_HOST_PATH",
    "WALG_LIBSODIUM_KEY",
}
"""Ce que le `.env` du serveur fournit à `postgres` et à `pg-backup` (décision 4 de #153)."""

VARIABLES_DU_DEPLOIEMENT = {"ARPENDO_IMAGE", "POSTGRES_IMAGE", "ARPENDO_VERSION"}
"""Ce que `infra/deployer.sh` écrit dans `deploiement.env` : les deux images et le tag déployé."""

README_INFRA = COMPOSE_PROD.parent / "README.md"
"""La doc de la production, dont une table dit au porteur quoi écrire dans le `.env` du serveur."""

INTERPOLATION = re.compile(r"(?<!\$)\$\{(?P<nom>\w+)(?P<garde>:?[?-])?")
"""Une interpolation de Compose, `${NOM}` ou gardée (`:?`, `?`, `:-`, `-`) ; `$$` échappe."""

BOUCLE_DE_SAUVEGARDE = DOCKERFILE_POSTGRES.parent / "pg-backup.sh"
"""Le script que `pg-backup` exécute, copié dans l'image par `infra/postgres/Dockerfile`."""


def _chaines(valeur: Any) -> Iterator[str]:
    """Toutes les chaînes d'un document YAML, à toute profondeur — clés comprises."""
    if isinstance(valeur, str):
        yield valeur
    elif isinstance(valeur, dict):
        for cle, sous_valeur in valeur.items():
            yield from _chaines(cle)
            yield from _chaines(sous_valeur)
    elif isinstance(valeur, list):
        for element in valeur:
            yield from _chaines(element)


def _interpolations() -> list[tuple[str, str]]:
    """Chaque interpolation du compose de production : la variable, et son garde (`""` sans).

    Lue dans le YAML chargé et non dans le texte : un commentaire qui cite `${…}` n'interpole rien.
    """
    return [
        (m["nom"], m["garde"] or "")
        for chaine in _chaines(document_yaml(COMPOSE_PROD))
        for m in INTERPOLATION.finditer(chaine)
    ]


def _reglages_du_serveur(commande: list[str]) -> dict[str, str]:
    """Les `-c clé=valeur` d'une commande `postgres`, par clé."""
    return dict(valeur.split("=", 1) for option, valeur in pairwise(commande) if option == "-c")


def test_postgres_archive_chaque_wal_par_wal_g() -> None:
    """Les trois réglages d'archivage, passés au serveur sur sa ligne de commande."""
    commande = list(_services()["postgres"].get("command") or [])
    assert commande[:1] == ["postgres"], f"`postgres` ne lance pas le serveur : {commande}"
    reglages = _reglages_du_serveur(commande)
    assert {cle: reglages.get(cle) for cle in ARCHIVAGE} == ARCHIVAGE, (
        f"réglages d'archivage lus : {reglages}, attendus : {ARCHIVAGE}"
    )


def test_postgres_n_ecrit_pas_la_ligne_refusee_dans_ses_journaux() -> None:
    """Le `DETAIL` d'une contrainte violée cite la ligne entière, positions comprises : `terse` le
    tait (ADR `backend-14`, « Décision », point 1)."""
    commande = list(_services()["postgres"].get("command") or [])
    assert _reglages_du_serveur(commande).get("log_error_verbosity") == "terse"


def test_pg_backup_lit_les_donnees_de_postgres_en_lecture_seule() -> None:
    """Même volume que `postgres`, en lecture seule : `backup-push` n'y écrit rien (mesuré).

    WAL-G lit les fichiers et reçoit l'étiquette de sauvegarde par la connexion — une sauvegarde
    non exclusive. Mesuré le 13 décembre 2026 sur conteneurs jetables : `backup-push`,
    `delete retain` et `backup-list` sortent en 0 sur un volume de données monté `:ro`.
    """
    (donnees,) = [m for m in _montages(_services()["postgres"]) if m.cible == PGDATA]
    assert not donnees.lecture_seule, "`postgres` monte ses propres données en lecture seule"
    assert donnees.source in document_yaml(COMPOSE_PROD).get("volumes", {}), (
        f"les données de `postgres` ne sont pas un volume nommé : {donnees.source}"
    )
    montes = [m for m in _montages(_services()["pg-backup"]) if m.source == donnees.source]
    assert montes == [Montage(donnees.source, PGDATA, True)], (
        f"`pg-backup` monte les données ainsi : {montes} ; attendu en lecture seule sur {PGDATA}"
    )


def test_le_marqueur_de_pg_backup_est_monte_en_lecture_seule_dans_le_worker() -> None:
    """`pg-backup` date le marqueur ; le `worker` en lit la date, sans pouvoir l'écrire.

    Un `worker` qui pourrait écrire le marqueur pourrait aussi faire taire l'alerte qu'il émet.
    """
    marqueur = PurePosixPath(_services()["pg-backup"]["environment"]["BACKUP_MARKER"])
    ecrits = [m for m in _montages(_services()["pg-backup"]) if m.cible == str(marqueur.parent)]
    assert len(ecrits) == 1 and not ecrits[0].lecture_seule, (
        f"`pg-backup` doit monter en écriture le répertoire de {marqueur} : {ecrits}"
    )
    (ecrit,) = ecrits
    lus = [m for m in _montages(_services()["worker"]) if m.source == ecrit.source]
    assert lus == [ecrit._replace(lecture_seule=True)], (
        f"le `worker` monte le marqueur ainsi : {lus} ; attendu {ecrit.cible} en lecture seule"
    )


@pytest.mark.parametrize(
    "variables", [VARIABLES_DE_LA_BASE, VARIABLES_DU_DEPLOIEMENT], ids=["base", "deploiement"]
)
def test_chaque_variable_du_serveur_est_exigee_sous_garde(variables: set[str]) -> None:
    """`:?` sur chaque variable du serveur : une valeur absente **ou vide** arrête Compose.

    Un mot de passe ou une clé de chiffrement vide ne doit jamais atteindre un conteneur — WAL-G
    archiverait en clair, ou pas du tout, sans un mot. Un tag vide, `Settings` le refuserait
    aussi, mais au démarrage du conteneur : Compose le refuse en lisant le fichier, avant d'avoir
    touché à la version qui tourne.
    """
    gardes: dict[str, set[str]] = {}
    for nom, garde in _interpolations():
        gardes.setdefault(nom, set()).add(garde)
    lues = {nom: gardes.get(nom) for nom in variables}
    assert lues == dict.fromkeys(variables, {":?"}), (
        f"gardes lus par variable : {lues} ; chacune attendue, et toujours sous `:?`"
    )


def _variables_du_env_du_serveur() -> list[str]:
    """Les variables que nomme la première colonne de la table « Le `.env` du serveur »."""
    (section,) = re.findall(
        r"^### Le `\.env` du serveur\n(.*?)^#",
        README_INFRA.read_text(encoding="utf-8"),
        re.M | re.S,
    )
    cellules = re.findall(r"^\| (`[^|]+) \|", section, re.M)
    return [nom for cellule in cellules for nom in re.findall(r"`(\w+)`", cellule)]


def test_la_table_du_env_du_serveur_nomme_chaque_variable_que_le_porteur_ecrit() -> None:
    """Celles que le compose interpole, moins celles qu'écrit le déployeur, une fois chacune.

    Le porteur remplit le `.env` du serveur sur cette table : une variable qui y manque ne se voit
    qu'au premier déploiement, et un `SENTRY_DSN` oublié ne se voit pas du tout.
    """
    attendues = {nom for nom, _ in _interpolations()} - VARIABLES_DU_DEPLOIEMENT
    assert sorted(_variables_du_env_du_serveur()) == sorted(attendues)


def test_toute_variable_exigee_a_une_valeur_de_poste() -> None:
    """Le `docker compose config` du job `image`, joué ici : chaque `:?` a sa valeur de poste.

    `.env.example` porte une valeur **factice** pour chacune (décision 8 de #153) — jamais réelle.
    """
    exigees = {nom for nom, garde in _interpolations() if garde == ":?"}
    pourvues = {cle for cle, valeur in _valeurs_de_poste().items() if valeur}
    assert exigees <= pourvues, f"sans valeur de poste dans .env.example : {exigees - pourvues}"


def test_le_modele_range_les_archives_sous_home() -> None:
    """Le `WALG_SSH_PREFIX` de `.env.example` désigne un répertoire sous `/home/`.

    WAL-G prend le chemin de l'URL comme absolu, et une Storage Box n'est inscriptible que sous
    `/home/` (`infra/README.md`, table des variables de WAL-G) : un `.env` de serveur rempli sur un
    modèle sans `/home/` n'archiverait rien.
    """
    prefixe = _valeurs_de_poste()["WALG_SSH_PREFIX"]
    assert re.fullmatch(r"ssh://[^/]+/home/.+", prefixe), (
        f"`.env.example` propose {prefixe!r} ; attendu `ssh://<hôte>/home/<répertoire>`"
    )


@pytest.mark.parametrize("nom", ["api", "worker", "pg-backup"])
def test_chaque_client_de_la_base_attend_qu_elle_soit_saine(nom: str) -> None:
    """Chacun se connecte au démarrage : une base encore en initialisation le ferait échouer."""
    assert _services()[nom].get("depends_on", {}).get("postgres") == {
        "condition": "service_healthy"
    }, f"`{nom}` n'attend pas que `postgres` soit sain"


def test_l_api_et_le_worker_joignent_postgres_avec_ses_identifiants() -> None:
    """`DATABASE_URL` se compose vers `postgres:5432`, avec le mot de passe que la base reçoit.

    Même chaîne, garde compris, que le `POSTGRES_PASSWORD` du service : deux écritures
    différentes du même secret finissent par diverger.
    """
    base = _services()["postgres"]["environment"]
    attendue = (
        f"postgresql+asyncpg://{base['POSTGRES_USER']}:{base['POSTGRES_PASSWORD']}"
        f"@postgres:5432/{base['POSTGRES_DB']}"
    )
    for nom, bloc in sorted(services_du_paquet(COMPOSE_PROD).items()):
        assert bloc["environment"]["DATABASE_URL"] == attendue, f"`{nom}` vise une autre base"


def _reglage_de_wal_g(nom: str) -> dict[str, Any]:
    """Les variables de WAL-G d'un service — son stockage (`WALG_`, `SSH_`) et son chiffrement."""
    environnement: dict[str, Any] = _services()[nom]["environment"]
    return {cle: v for cle, v in environnement.items() if cle.startswith(("WALG_", "SSH_"))}


def test_pg_backup_joint_postgres_avec_ses_identifiants_et_le_meme_wal_g() -> None:
    """`pg-backup` parle à la même base et au même stockage que `postgres` qui archive.

    Un stockage ou une clé de chiffrement différents feraient deux jeux d'archives dont aucun ne
    se restaure seul.
    """
    base, sauvegarde = (_services()[nom]["environment"] for nom in ("postgres", "pg-backup"))
    assert {cle: sauvegarde.get(cle) for cle in ("PGHOST", "PGUSER", "PGPASSWORD")} == {
        "PGHOST": "postgres",
        "PGUSER": base["POSTGRES_USER"],
        "PGPASSWORD": base["POSTGRES_PASSWORD"],
    }, "`pg-backup` ne joint pas `postgres` avec ses identifiants"
    assert _reglage_de_wal_g("postgres") == _reglage_de_wal_g("pg-backup"), (
        "WAL-G n'est pas réglé pareil des deux côtés"
    )
    assert _reglage_de_wal_g("postgres").get("WALG_LIBSODIUM_KEY_TRANSFORM") == "hex", (
        "la clé libsodium n'est pas lue en hexadécimal"
    )


def test_un_wal_deja_archive_ne_s_ecrase_jamais() -> None:
    """Un volume de données perdu sous `postgres` en marche : il redémarre seul sur une base vide,
    dont les WAL peuvent porter les noms des anciens. Sans ce réglage, WAL-G v3.0.10 les remplace
    sans erreur ; avec lui, l'archivage échoue, et le `worker` alerte.
    """
    assert _reglage_de_wal_g("postgres").get("WALG_PREVENT_WAL_OVERWRITE") == "true"


@pytest.mark.parametrize("nom", ["postgres", "pg-backup"])
def test_la_cle_ssh_de_wal_g_est_montee_en_lecture_seule(nom: str) -> None:
    """La clé de la Storage Box vient de l'hôte, en lecture seule, là où WAL-G la cherche."""
    bloc = _services()[nom]
    cle = bloc["environment"]["SSH_PRIVATE_KEY_PATH"]
    montes = [m for m in _montages(bloc) if m.cible == cle]
    assert montes and montes[0].lecture_seule, f"`{nom}` ne monte pas {cle} en lecture seule"
    assert montes[0].source.startswith("${SSH_PRIVATE_KEY_HOST_PATH:?"), (
        f"`{nom}` monte la clé depuis {montes[0].source} : attendu le chemin de l'hôte, sous garde"
    )


FAUX_WAL_G = (
    '#!/bin/sh\necho "wal-g $*" >> "$JOURNAL"\n'
    'case "$1" in backup-push) exit "${ECHEC_SAUVEGARDE:-0}" ;; '
    'delete) exit "${ECHEC_RETENTION:-0}" ;; esac\n'
)
"""Un `wal-g` qui note ses arguments et réussit, sauf l'étape qu'on lui demande de rater."""

FAUX_SLEEP = '#!/bin/sh\necho "sleep $*" >> "$JOURNAL"\nkill -TERM "$PPID"\n'
"""Un `sleep` qui note sa durée puis envoie SIGTERM à la boucle — l'arrêt de `docker stop`."""

FAUSSE_HORLOGE = '#!/bin/sh\necho "$MAINTENANT"\n'
"""Un `date` arrêté sur `MAINTENANT` — la boucle ne lit l'heure que par `date +%s`."""

MAINTENANT = 1_700_000_000
"""L'heure du test, en secondes Unix (novembre 2023) — bien avant celle où le vrai `touch` date."""

JOUR = 86_400

SAUVEGARDE = "wal-g backup-push donnees"
RETENTION = "wal-g delete retain FULL 7 --confirm"
"""La commande de l'ADR `backend-03` (« Décision », point 2), au mot près."""

ATTENTE = f"sleep {JOUR}"
TOUR = [SAUVEGARDE, RETENTION, ATTENTE]
"""Un tour complet : sauvegarder, appliquer la rétention, attendre 24 h."""

EN_ECHEC = "#!/bin/sh\nexit 1\n"
ILLISIBLE = "#!/bin/sh\necho pas-un-nombre\n"


@pytest.mark.parametrize(
    ("age", "faux_en_plus", "echec", "appels", "touche"),
    [
        pytest.param(None, {}, {}, TOUR, True, id="marqueur-absent"),
        pytest.param(JOUR + 60, {}, {}, TOUR, True, id="marqueur-de-plus-de-24-h"),
        pytest.param(JOUR, {}, {}, TOUR, True, id="marqueur-de-24-h-pile"),
        pytest.param(2 * 3600, {}, {}, [f"sleep {JOUR - 2 * 3600}"], False, id="marqueur-de-2-h"),
        pytest.param(-3600, {}, {}, [ATTENTE], False, id="marqueur-dans-le-futur"),
        pytest.param(3600, {"stat": EN_ECHEC}, {}, TOUR, True, id="marqueur-illisible"),
        pytest.param(3600, {"stat": ILLISIBLE}, {}, TOUR, True, id="date-du-marqueur-illisible"),
        pytest.param(3600, {"date": EN_ECHEC}, {}, TOUR, True, id="horloge-illisible"),
        pytest.param(
            None, {}, {"ECHEC_SAUVEGARDE": "1"}, [SAUVEGARDE, ATTENTE], False, id="sauvegarde-ratee"
        ),
        pytest.param(None, {}, {"ECHEC_RETENTION": "1"}, TOUR, True, id="retention-ratee"),
    ],
)
def test_un_tour_de_pg_backup_attend_le_jour_entame_puis_sauvegarde_et_applique_la_retention(
    tmp_path: Path,
    age: int | None,
    faux_en_plus: dict[str, str],
    echec: dict[str, str],
    appels: list[str],
    touche: bool,
) -> None:
    """Un tour de la boucle, joué par `sh` avec un faux `wal-g` et une horloge arrêtée.

    Au démarrage, la boucle finit le jour qu'a ouvert la dernière sauvegarde réussie : un marqueur
    de moins de 24 h fait attendre ce qu'il en reste, jamais plus de 24 h — même daté du futur —, et
    sans sauvegarde avant. Absent, vieux d'au moins 24 h ou illisible, elle sauvegarde tout de
    suite : dans le doute, une sauvegarde de trop plutôt qu'une de moins. Ainsi les redémarrages
    n'ajoutent aucune sauvegarde, et `retain FULL 7` couvre de 6 à 7 jours, jamais plus.

    Puis `backup-push`, le marqueur daté dès la réussite, `delete retain FULL 7 --confirm`
    seulement après une sauvegarde réussie, et 24 h d'attente. Le faux `sleep` envoie SIGTERM : la
    boucle doit sortir en 0 sans attendre — sinon `docker stop` attendrait son délai, puis tuerait.
    `sh` est celui que `just` exige déjà sur chaque poste ; en CI, le `dash` du runner Ubuntu, le
    même interpréteur que la base Debian de l'image.
    """
    binaires = tmp_path / "bin"
    binaires.mkdir()
    faux = {"wal-g": FAUX_WAL_G, "sleep": FAUX_SLEEP, "date": FAUSSE_HORLOGE, **faux_en_plus}
    for nom, corps in faux.items():
        (binaires / nom).write_text(corps, encoding="utf-8", newline="\n")
        (binaires / nom).chmod(0o755)
    journal, marqueur = tmp_path / "journal", tmp_path / "marqueur"
    if age is not None:
        marqueur.touch()
        os.utime(marqueur, (MAINTENANT - age, MAINTENANT - age))
    environnement = {
        **os.environ,
        **echec,
        "PATH": f"{binaires}{os.pathsep}{os.environ['PATH']}",
        "PGDATA": "donnees",
        "BACKUP_MARKER": marqueur.as_posix(),
        "JOURNAL": journal.as_posix(),
        "MAINTENANT": str(MAINTENANT),
    }

    fini = subprocess.run(
        ["sh", BOUCLE_DE_SAUVEGARDE.as_posix()],
        env=environnement,
        capture_output=True,
        text=True,
        timeout=10,
    )

    assert fini.returncode == 0, f"la boucle ne sort pas proprement sur SIGTERM : {fini.stderr}"
    assert journal.read_text(encoding="utf-8").splitlines() == appels
    # Daté par le vrai `touch`, le marqueur est bien postérieur à l'horloge arrêtée du test.
    assert (marqueur.exists() and marqueur.stat().st_mtime > MAINTENANT + JOUR) is touche


def test_pg_backup_execute_la_boucle_que_l_image_installe() -> None:
    """La commande du service est le script que le Dockerfile copie dans l'image — pas un autre."""
    copie = re.search(
        rf"^COPY\s.*\b{BOUCLE_DE_SAUVEGARDE.name}\s+(\S+)$",
        instructions_du_dockerfile(DOCKERFILE_POSTGRES),
        re.M,
    )
    assert copie, f"`infra/postgres/Dockerfile` ne copie pas {BOUCLE_DE_SAUVEGARDE.name}"
    assert _services()["pg-backup"].get("command") == [PurePosixPath(copie[1]).name], (
        f"`pg-backup` n'exécute pas {copie[1]}"
    )


def test_l_image_prepare_le_repertoire_du_marqueur() -> None:
    """Le répertoire que l'image crée à `postgres` est celui où `pg-backup` date le marqueur.

    Un volume nommé neuf hérite du propriétaire de ce répertoire. Monté ailleurs, il naît à root,
    en 755, et la boucle sous `999:999` ne peut plus dater le marqueur — mesuré le 13 décembre 2026,
    `touch` refusé ; seule l'alerte de la sauvegarde trop ancienne le dirait, 26 h plus tard.
    """
    marqueur = PurePosixPath(_services()["pg-backup"]["environment"]["BACKUP_MARKER"])
    prepares = re.findall(
        r"^RUN\s+install\s+-d\s+-o\s+postgres\s+-g\s+postgres\s+(\S+)$",
        instructions_du_dockerfile(DOCKERFILE_POSTGRES),
        re.M,
    )
    assert prepares == [str(marqueur.parent)], (
        f"`infra/postgres/Dockerfile` prépare {prepares} à `postgres`, le marqueur est {marqueur}"
    )
