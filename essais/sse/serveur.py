"""Le serveur d'essai SSE de l'issue #157 — hors du produit.

Il sert, derrière le `Caddyfile` de production monté tel quel, la route SSE contre laquelle le
transport C# du prototype 1 (ADR `client-05`) est mesuré, et les commandes qui provoquent les cas
des seuils : émettre, se taire, révoquer, redémarrer. Bibliothèque standard seule. Mode d'emploi
et format des mesures : `README.md`, à côté. #47 a repris la VM qui le portait,
puis l'a reconstruite.

- `GET /essai/flux`, sous `Authorization: Bearer <jeton>` — le flux `text/event-stream` ;
- `POST /essai/jeton`, `/essai/revoquer`, `/essai/emettre`, `/essai/silence`,
  `/essai/redemarrer`, sous `X-Essai-Cle` — les commandes des mesures.

Les événements sont journalisés dans `JOURNAL` et relus au démarrage : la reprise par
`Last-Event-ID` traverse un redémarrage. Les jetons vivent en mémoire : un redémarrage les
invalide, et le client redemande le sien sur le 401 — ce qui est voulu.
"""

import hmac
import json
import math
import os
import secrets
import sys
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from typing import Any

ADRESSE = ("0.0.0.0", 8000)
"""Toutes les interfaces du conteneur, port 8000 : l'amont `api:8000` d'`infra/Caddyfile`."""

JOURNAL = Path("/donnees/evenements.jsonl")
"""Un objet `{"id": n, "donnees": {...}}` par ligne, sur le volume du service `api`."""

BATTEMENT_S = 20.0
"""Secondes sans écrire avant un battement : dans la fenêtre de 15 à 30 s de l'étude 04."""

BATTEMENT = b": battement\n\n"

TAILLE_MAX_CORPS = 4096
"""Octets acceptés au plus dans le corps d'une commande ; au-delà, 413."""

DUREE_JETON_PAR_DEFAUT = "900"
"""Secondes de validité d'un jeton : les 15 min du jeton d'accès de l'ADR `backend-09`."""


def lire_configuration() -> tuple[bytes, int]:
    """La clé des commandes et la durée d'un jeton, lues dans l'environnement — sinon l'arrêt.

    `ESSAI_SSE_CLE` est requise et non vide : sans elle, quiconque joint le 443 commanderait le
    serveur. `ESSAI_SSE_DUREE_JETON` est un entier de secondes, au moins 1 ; absente ou vide, elle
    vaut `DUREE_JETON_PAR_DEFAUT`.
    """
    cle = os.environ.get("ESSAI_SSE_CLE", "")
    if not cle.strip():
        sys.exit("ESSAI_SSE_CLE est requise et non vide : la clé des routes de commande.")
    duree = os.environ.get("ESSAI_SSE_DUREE_JETON") or DUREE_JETON_PAR_DEFAUT
    if not (duree.isascii() and duree.isdigit()) or int(duree) < 1:
        sys.exit("ESSAI_SSE_DUREE_JETON est un entier de secondes, au moins 1.")
    return cle.encode(), int(duree)


def charger(journal: Path) -> list[str]:
    """Les données JSON de chaque événement journalisé, la n-ième d'id n — sinon l'arrêt.

    Une dernière ligne sans fin de ligne est une écriture coupée par l'arrêt du processus : elle
    est retranchée du fichier. Son événement n'a été ni accusé ni diffusé — `Etat.emettre`
    n'accuse qu'après l'écriture complète —, et lui accoler le suivant corromprait les deux.
    """
    if not journal.exists():
        return []
    octets = journal.read_bytes()
    complet = octets[: octets.rfind(b"\n") + 1]
    if complet != octets:
        journal.write_bytes(complet)
    evenements: list[str] = []
    for ligne in complet.decode().splitlines():
        enregistrement = json.loads(ligne)
        if enregistrement["id"] != len(evenements) + 1:
            sys.exit(f"{journal} : id {enregistrement['id']} hors de la suite 1, 2, 3…")
        evenements.append(json.dumps(enregistrement["donnees"]))
    return evenements


def nombre_fini(valeur: object) -> float | None:
    """`valeur` en flottant si c'est un nombre JSON fini (ni booléen, NaN ni infini), ou None."""
    if isinstance(valeur, bool) or not isinstance(valeur, int | float):
        return None
    try:
        flottant = float(valeur)
    except OverflowError:
        return None
    return flottant if math.isfinite(flottant) else None


def trame(identifiant: int, donnees: str) -> bytes:
    """Un événement SSE : son `id`, ses données JSON sur une ligne, la ligne vide qui le clôt."""
    return f"id: {identifiant}\ndata: {donnees}\n\n".encode()


class Etat:
    """L'état partagé par les connexions : événements, jetons, silence — sous une seule condition.

    Toute lecture et toute écriture prennent `condition` ; chaque changement la notifie, et les flux
    en attente se réveillent pour relire l'état.
    """

    def __init__(self, journal: Path, duree_jeton: int) -> None:
        self.condition = threading.Condition()
        self.evenements = charger(journal)
        self.journal = journal.open("a", encoding="utf-8")
        self.duree_jeton = duree_jeton
        self.jetons: dict[str, int] = {}
        self.silence_jusqua = 0.0

    def dernier_id(self) -> int:
        """L'id du dernier événement émis, 0 avant le premier."""
        with self.condition:
            return len(self.evenements)

    def emettre_jeton(self) -> tuple[str, int]:
        """Un jeton neuf et son `exp`, en secondes depuis l'époque Unix."""
        jeton, exp = secrets.token_hex(32), int(time.time()) + self.duree_jeton
        with self.condition:
            self.jetons[jeton] = exp
        return jeton, exp

    def expiration(self, jeton: str) -> int | None:
        """L'`exp` de `jeton`, ou None s'il est inconnu, révoqué ou expiré."""
        with self.condition:
            exp = self.jetons.get(jeton)
        return exp if exp is not None and exp > time.time() else None

    def revoquer(self) -> None:
        """Révoque tous les jetons émis jusque-là ; leurs flux se ferment à leur réveil."""
        with self.condition:
            self.jetons.clear()
            self.condition.notify_all()

    def emettre(self, donnees: dict[str, Any]) -> int:
        """Journalise l'événement suivant, le rend aux flux ouverts, et rend son id.

        L'écriture est poussée jusqu'au disque avant l'accusé : un événement accusé survit à un
        redémarrage, et la reprise n'en perd aucun.
        """
        with self.condition:
            identifiant = len(self.evenements) + 1
            self.journal.write(json.dumps({"id": identifiant, "donnees": donnees}) + "\n")
            self.journal.flush()
            os.fsync(self.journal.fileno())
            self.evenements.append(json.dumps(donnees))
            self.condition.notify_all()
            return identifiant

    def taire(self, secondes: float) -> None:
        """Pendant `secondes`, aucun flux n'écrit ; ce qui est émis entre-temps part ensuite."""
        with self.condition:
            self.silence_jusqua = time.monotonic() + secondes

    def attendre(
        self, jeton: str, exp: int, curseur: int, battement_a: float
    ) -> tuple[str | None, list[str]]:
        """Bloque jusqu'à ce qu'un flux ait à écrire ou à se fermer.

        Rend `(motif, [])` quand il se ferme — `révocation`, ou `exp` du jeton qui l'a ouvert —,
        sinon `(None, nouveaux)` : les données des événements d'id supérieur à `curseur`, ou la
        liste vide quand le battement est dû (`battement_a`, horloge monotone). Pendant un silence,
        rien n'est dû.
        """
        with self.condition:
            while True:
                if jeton not in self.jetons:
                    return "révocation", []
                reste = exp - time.time()
                if reste <= 0:
                    return "exp", []
                maintenant = time.monotonic()
                if self.silence_jusqua > maintenant:
                    echeance = self.silence_jusqua
                elif len(self.evenements) > curseur or maintenant >= battement_a:
                    return None, self.evenements[curseur:]
                else:
                    echeance = battement_a
                self.condition.wait(min(reste, echeance - maintenant))


class Gestionnaire(BaseHTTPRequestHandler):
    """Une requête : le flux en `GET`, une commande en `POST`.

    HTTP/1.0, le défaut de `BaseHTTPRequestHandler` : chaque réponse ferme sa connexion, et le corps
    du flux est délimité par cette fermeture, sans `Content-Length`.
    """

    etat: Etat
    cle: bytes

    def log_message(self, modele: str, *args: Any) -> None:
        """Le journal d'accès, sur la sortie standard. Il ne lit aucun en-tête : ni jeton ni clé."""
        # Les caractères de contrôle d'une ligne de requête s'échappent, comme dans le défaut.
        ligne = (modele % args).translate(self._control_char_table)
        print(f"{self.log_date_time_string()} {ligne}", flush=True)

    def do_GET(self) -> None:
        """`/essai/flux` : 401 sans jeton valide, sinon le flux, repris après `Last-Event-ID`."""
        if self.path != "/essai/flux":
            self.send_error(404)
            return
        jeton = self.headers.get("Authorization", "").removeprefix("Bearer ")
        exp = self.etat.expiration(jeton)
        if exp is None:
            self.send_response(401)
            self.send_header("WWW-Authenticate", "Bearer")
            self.send_header("Content-Length", "0")
            self.end_headers()
            return
        reprise = self.headers.get("Last-Event-ID")
        if reprise is None:
            curseur = self.etat.dernier_id()
        elif reprise.isascii() and reprise.isdigit():
            curseur = int(reprise)
        else:
            self.send_error(400, "Last-Event-ID : un entier positif ou nul")
            return
        self.send_response(200)
        self.send_header("Content-Type", "text/event-stream")
        self.send_header("Cache-Control", "no-cache")
        self.end_headers()
        self._diffuser(jeton, exp, curseur)

    def _diffuser(self, jeton: str, exp: int, curseur: int) -> None:
        """Écrit le flux jusqu'à sa fermeture ; journalise son ouverture et sa fermeture."""
        self.log_message("flux ouvert après l'id %d", curseur)
        debut = time.monotonic()
        battement_a = debut + BATTEMENT_S
        try:
            while True:
                motif, nouveaux = self.etat.attendre(jeton, exp, curseur, battement_a)
                if motif is not None:
                    break
                if nouveaux:
                    paquet = b"".join(
                        trame(curseur + rang, donnees) for rang, donnees in enumerate(nouveaux, 1)
                    )
                else:
                    paquet = BATTEMENT
                self.wfile.write(paquet)
                curseur += len(nouveaux)
                battement_a = time.monotonic() + BATTEMENT_S
        except OSError:
            motif = "client parti"
        duree = time.monotonic() - debut
        self.log_message("flux fermé (%s) après %.0f s, à l'id %d", motif, duree, curseur)

    def do_POST(self) -> None:
        """Une commande : 404 hors des routes, 403 sans la clé, 400 sur un corps invalide."""
        commande = self.COMMANDES.get(self.path)
        if commande is None:
            self.send_error(404)
            return
        cle = self.headers.get("X-Essai-Cle", "").encode()
        if not hmac.compare_digest(cle, self.cle):
            self.send_error(403)
            return
        champs, action = commande
        corps = self._lire_corps(champs)
        if corps is not None:
            action(self, corps)

    def _lire_corps(self, champs: frozenset[str]) -> dict[str, Any] | None:
        """Le corps JSON, objet aux seuls `champs` (`{}` s'il est vide), ou None si refusé."""
        longueur = self.headers.get("Content-Length", "0")
        if not (longueur.isascii() and longueur.isdigit()):
            self.send_error(400, "Content-Length illisible")
            return None
        if int(longueur) > TAILLE_MAX_CORPS:
            self.send_error(413)
            return None
        brut = self.rfile.read(int(longueur))
        if not brut:
            return {}
        try:
            corps = json.loads(brut)
        except ValueError:
            corps = None
        if not isinstance(corps, dict) or not corps.keys() <= champs:
            self.send_error(400, f"un objet JSON, champs permis : {', '.join(sorted(champs))}")
            return None
        return corps

    def _repondre(self, code: int, corps: dict[str, Any] | None = None) -> None:
        """Une réponse JSON ; sans corps ni longueur si `corps` est None, comme le veut un 204."""
        octets = b"" if corps is None else json.dumps(corps).encode()
        self.send_response(code)
        if octets:
            self.send_header("Content-Type", "application/json")
            self.send_header("Content-Length", str(len(octets)))
        self.end_headers()
        self.wfile.write(octets)

    def _jeton(self, corps: dict[str, Any]) -> None:
        """Un jeton neuf, valable `ESSAI_SSE_DUREE_JETON` secondes."""
        jeton, exp = self.etat.emettre_jeton()
        self._repondre(200, {"jeton": jeton, "exp": exp})

    def _revoquer(self, corps: dict[str, Any]) -> None:
        """Révoque tous les jetons émis jusque-là et ferme leurs flux."""
        self.etat.revoquer()
        self._repondre(204)

    def _emettre(self, corps: dict[str, Any]) -> None:
        """L'événement suivant, de données `{"t": t}` — `t` est l'horloge de l'émetteur, ou null."""
        t = corps.get("t")
        if t is not None and nombre_fini(t) is None:
            self.send_error(400, "t : un nombre fini, ou null")
            return
        self._repondre(200, {"id": self.etat.emettre({"t": t})})

    def _silence(self, corps: dict[str, Any]) -> None:
        """Les flux se taisent `secondes` s sans fermer : l'outil du seuil « connexion morte »."""
        secondes = nombre_fini(corps.get("secondes"))
        if secondes is None or secondes <= 0:
            self.send_error(400, "secondes : un nombre fini supérieur à 0")
            return
        self.etat.taire(secondes)
        self._repondre(204)

    def _redemarrer(self, corps: dict[str, Any]) -> None:
        """Répond 202, puis sort ; la politique de redémarrage du conteneur relance le serveur."""
        self.log_message("redémarrage commandé")
        self._repondre(202)
        os._exit(0)

    COMMANDES = {
        "/essai/jeton": (frozenset(), _jeton),
        "/essai/revoquer": (frozenset(), _revoquer),
        "/essai/emettre": (frozenset({"t"}), _emettre),
        "/essai/silence": (frozenset({"secondes"}), _silence),
        "/essai/redemarrer": (frozenset(), _redemarrer),
    }
    """Chaque route de commande : les champs permis de son corps, et son action."""


def main() -> None:
    """Lit la configuration, relit le journal, et sert jusqu'à l'arrêt du processus."""
    Gestionnaire.cle, duree_jeton = lire_configuration()
    Gestionnaire.etat = Etat(JOURNAL, duree_jeton)
    print(
        f"serveur d'essai SSE sur le port {ADRESSE[1]}, {Gestionnaire.etat.dernier_id()} "
        "événements relus",
        flush=True,
    )
    ThreadingHTTPServer(ADRESSE, Gestionnaire).serve_forever()


if __name__ == "__main__":
    main()
