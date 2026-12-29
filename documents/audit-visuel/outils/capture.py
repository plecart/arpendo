"""Capture une page en PNG avec Chrome sans fenêtre (audit visuel d'Arpendo).

Usage
    python capture.py --url <adresse ou fichier .html> --sortie x.png
        [--largeur 390] [--hauteur 844] [--echelle 1] [--sombre] [--pleine-page]
        [--attente 8000] [--delai-max 90]

Exemples
    # Page servie en local, format téléphone, mode sombre, image de 780 x 1688
    python capture.py --url http://127.0.0.1:8123/cgu.html --echelle 2 --sombre --sortie cgu.png
    # Toute la hauteur d'un fichier local, en bureau
    python capture.py --url page.html --largeur 1440 --hauteur 900 --pleine-page --sortie p.png

Comportement
    - --largeur et --hauteur sont en pixels CSS ; l'image fait largeur x echelle de large.
    - Sous 500 px de fenêtre, Chrome coupe la page à droite : sous 600 px (et toujours avec
      --pleine-page), la page est chargée dans un iframe de la taille demandée, posé dans une page
      d'enrobage, et l'image est rognée à l'iframe. Une page qui refuse l'iframe (X-Frame-Options,
      frame-ancestors) sort en erreur.
    - --pleine-page lance Chrome deux fois : une mesure de la hauteur du contenu (jamais moins que
      --hauteur), par le protocole DevTools, puis la capture à cette hauteur. Les unités vh
      suivent alors la hauteur mesurée.
    - --attente est le budget de temps virtuel, en ms, laissé aux scripts et aux polices à la
      capture.
    - Chaque lancement a son profil Chrome neuf, supprimé ensuite : plusieurs captures peuvent
      tourner en parallèle. Les fichiers temporaires suivent les variables TEMP / TMP.
    - Au-delà de 6000 px d'image en hauteur, la capture est faite par tranches puis recollée.
    - La variable d'environnement CHROME remplace le chemin de chrome.exe.
    - Code de sortie non nul si l'image manque ou si un délai est dépassé.
"""

import argparse
import base64
import contextlib
import html
import json
import os
import re
import shutil
import socket
import struct
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

from PIL import Image

CHROME = os.environ.get("CHROME", r"C:\Program Files\Google\Chrome\Application\chrome.exe")
SEUIL_IFRAME = 600
FENETRE_ENROBAGE = 800
# Une capture très haute sort blanche : au-delà, l'image est prise par tranches puis recollée.
TRANCHE_MAX = 6000
PIXELS_MAX = 40000

# La hauteur du document, les polices chargées et la mise en page retombée.
HAUTEUR_DU_CONTENU = """document.fonts.ready.then(() => new Promise((rendre) => setTimeout(() => rendre(
  Math.ceil(Math.max(document.documentElement.scrollHeight, document.body?.scrollHeight ?? 0))
), 1000)))"""


def adresse(cible):
    """Une adresse telle quelle ; un fichier local en file://, sa requête et son ancre gardées."""
    if re.match(r"(https?|file|data):", cible):
        return cible
    chemin, suite = cible, ""
    if not Path(chemin).is_file():
        decoupe = re.match(r"([^?#]*)([?#].*)", cible)
        if decoupe:
            chemin, suite = decoupe.groups()
    if not Path(chemin).is_file():
        sys.exit(f"erreur : fichier introuvable : {cible}")
    return Path(chemin).resolve().as_uri() + suite


def verifier_iframe(url):
    """Refuse d'avance une page qui interdit l'iframe : l'image serait vide."""
    if not url.startswith("http"):
        return
    try:
        with urllib.request.urlopen(url, timeout=15) as reponse:
            entetes = reponse.headers
    except (urllib.error.URLError, OSError):
        return  # Chrome dira lui-même ce qu'il en est.
    politique = " ".join(entetes.get_all("Content-Security-Policy") or [])
    if entetes.get("X-Frame-Options") or "frame-ancestors" in politique:
        sys.exit(f"erreur : la page refuse l'iframe ; capturer à {SEUIL_IFRAME} px ou plus : {url}")


def supprimer(dossier):
    """Chrome relâche parfois ses fichiers un peu après sa sortie."""
    for _ in range(10):
        shutil.rmtree(dossier, ignore_errors=True)
        if not dossier.exists():
            return
        time.sleep(0.3)
    print(f"attention : profil non supprimé : {dossier}", file=sys.stderr)


@contextlib.contextmanager
def chrome(url, fenetre, options, arguments):
    """Un processus Chrome et son profil neuf ; à la sortie, l'arbre est arrêté, le profil effacé."""
    profil = Path(tempfile.mkdtemp(prefix="capture-chrome-"))
    commande = [
        CHROME,
        "--headless=new",
        f"--user-data-dir={profil}",
        "--no-first-run",
        "--no-default-browser-check",
        "--disable-extensions",
        "--mute-audio",
        "--hide-scrollbars",
        "--allow-file-access-from-files",
        f"--window-size={fenetre[0]},{fenetre[1]}",
        f"--force-device-scale-factor={arguments.echelle}",
        *(["--force-dark-mode"] if arguments.sombre else []),
        *options,
        url,
    ]
    # Chrome écrit aussi dans le dossier temporaire : le sien va dans le profil, effacé avec.
    environnement = {**os.environ, "TEMP": str(profil), "TMP": str(profil)}
    processus = None
    try:
        processus = subprocess.Popen(
            commande, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, env=environnement
        )
        yield processus, profil
    finally:
        if processus and processus.poll() is None:
            # Tout l'arbre de ce lancement, et lui seul.
            subprocess.run(["taskkill", "/T", "/F", "/PID", str(processus.pid)], capture_output=True)
            processus.wait()
        supprimer(profil)


class DevTools:
    """Le strict nécessaire du protocole DevTools : une WebSocket, des appels en série."""

    def __init__(self, adresse_ws, delai):
        parties = urllib.parse.urlsplit(adresse_ws)
        self.prise = socket.create_connection((parties.hostname, parties.port), timeout=delai)
        self.flux = self.prise.makefile("rb")
        cle = base64.b64encode(os.urandom(16)).decode()
        self.prise.sendall(
            (
                f"GET {parties.path} HTTP/1.1\r\nHost: {parties.netloc}\r\nUpgrade: websocket\r\n"
                f"Connection: Upgrade\r\nSec-WebSocket-Key: {cle}\r\nSec-WebSocket-Version: 13\r\n\r\n"
            ).encode()
        )
        if b" 101 " not in self.flux.readline():
            raise OSError("WebSocket refusée par Chrome")
        while self.flux.readline() not in (b"\r\n", b""):
            pass
        self.numero = 0
        self.evenements = []

    def fermer(self):
        self.flux.close()
        self.prise.close()

    def _ecrire(self, texte):
        charge = texte.encode()
        if len(charge) < 126:
            entete = struct.pack("!BB", 0x81, 0x80 | len(charge))
        else:
            entete = struct.pack("!BBH", 0x81, 0x80 | 126, len(charge))
        masque = os.urandom(4)
        self.prise.sendall(entete + masque + bytes(o ^ masque[i % 4] for i, o in enumerate(charge)))

    def _lire(self):
        morceaux = b""
        while True:
            premier, second = self.flux.read(2)
            taille = second & 0x7F
            if taille == 126:
                taille = struct.unpack("!H", self.flux.read(2))[0]
            elif taille == 127:
                taille = struct.unpack("!Q", self.flux.read(8))[0]
            morceaux += self.flux.read(taille)
            if premier & 0x80:
                return json.loads(morceaux)

    def appeler(self, methode, **parametres):
        self.numero += 1
        self._ecrire(json.dumps({"id": self.numero, "method": methode, "params": parametres}))
        while True:
            message = self._lire()
            if message.get("id") == self.numero:
                if "error" in message:
                    raise OSError(f"{methode} : {message['error']['message']}")
                return message["result"]
            self.evenements.append(message.get("method"))

    def attendre(self, evenement):
        while evenement not in self.evenements:
            self.evenements.append(self._lire().get("method"))

    def cadrer(self, largeur, hauteur, echelle):
        self.appeler("Emulation.setDeviceMetricsOverride", width=largeur, height=hauteur, deviceScaleFactor=echelle, mobile=False)

    def charger(self, url):
        self.appeler("Page.enable")
        navigation = self.appeler("Page.navigate", url=url)
        if "errorText" in navigation:
            raise OSError(navigation["errorText"])
        self.attendre("Page.loadEventFired")

    def evaluer(self, expression):
        """La valeur d'une expression, promesse attendue ; une erreur de la page devient une OSError."""
        rendu = self.appeler("Runtime.evaluate", expression=expression, awaitPromise=True, returnByValue=True)
        if "exceptionDetails" in rendu:
            raise OSError(rendu["exceptionDetails"].get("exception", {}).get("description", "erreur dans la page"))
        return rendu["result"].get("value")


def port_devtools(processus, profil, delai):
    """Chrome écrit le port qu'il a choisi dans son profil."""
    fichier = profil / "DevToolsActivePort"
    limite = time.monotonic() + delai
    while time.monotonic() < limite and processus.poll() is None:
        if fichier.is_file() and fichier.read_text().count("\n"):
            return int(fichier.read_text().split()[0])
        time.sleep(0.1)
    raise OSError("Chrome n'a pas ouvert son port DevTools")


@contextlib.contextmanager
def onglet(arguments, fenetre=(FENETRE_ENROBAGE, FENETRE_ENROBAGE)):
    """Un Chrome à piloter : l'onglet vide qu'il ouvre, par le protocole DevTools."""
    # Sans carte graphique, deux captures du même écran sont identiques à l'octet ; avec, il arrive qu'elles diffèrent.
    with chrome("about:blank", fenetre, ["--remote-debugging-port=0", "--disable-gpu"], arguments) as (processus, profil):
        port = port_devtools(processus, profil, arguments.delai_max)
        with urllib.request.urlopen(f"http://127.0.0.1:{port}/json/list", timeout=15) as reponse:
            cible = next(c for c in json.load(reponse) if c["type"] == "page")
        ouvert = DevTools(cible["webSocketDebuggerUrl"], arguments.delai_max)
        try:
            yield ouvert
        finally:
            ouvert.fermer()


def mesurer_hauteur(url, arguments):
    """La hauteur du contenu à la largeur demandée, jamais moins que la hauteur demandée."""
    fenetre = (max(FENETRE_ENROBAGE, arguments.largeur), arguments.hauteur)
    try:
        with onglet(arguments, fenetre) as page:
            page.cadrer(arguments.largeur, arguments.hauteur, arguments.echelle)
            page.charger(url)
            hauteur = page.evaluer(HAUTEUR_DU_CONTENU)
        return max(int(hauteur), arguments.hauteur)
    except (OSError, ValueError, KeyError, StopIteration) as erreur:
        sys.exit(f"erreur : hauteur du contenu non mesurée : {erreur!r}")


def photographier(url, fenetre, image, arguments):
    options = [f"--virtual-time-budget={arguments.attente}", f"--screenshot={image}"]
    with chrome(url, fenetre, options, arguments) as (processus, _):
        try:
            processus.wait(timeout=arguments.delai_max)
        except subprocess.TimeoutExpired:
            sys.exit(f"erreur : Chrome n'a pas répondu en {arguments.delai_max} s")


def enrobage(dossier, url, largeur, hauteur, decalage=0):
    """La page d'enrobage : la page demandée dans un iframe à la taille voulue, remonté de
    `decalage` pixels pour n'en montrer qu'une tranche."""
    page = dossier / "enrobage.html"
    page.write_text(
        '<!doctype html><meta charset="utf-8">'
        "<style>html,body{margin:0;padding:0;overflow:hidden}"
        "iframe{display:block;border:0;position:absolute;left:0;"
        f"top:{-decalage}px;width:{largeur}px;height:{hauteur}px}}</style>"
        f'<body><iframe scrolling="no" src="{html.escape(url)}"></iframe>',
        encoding="utf-8",
    )
    return page.as_uri()


def assembler(dossier, url, hauteur, avec_iframe, arguments):
    """L'image rognée à la taille demandée, en une ou plusieurs tranches."""
    largeur, echelle = arguments.largeur, arguments.echelle
    tranche = int(TRANCHE_MAX / echelle) if avec_iframe else hauteur
    image = Image.new("RGB", (round(largeur * echelle), round(hauteur * echelle)))
    for decalage in range(0, hauteur, tranche):
        visible = min(tranche, hauteur - decalage)
        cible, fenetre = url, (largeur, hauteur)
        if avec_iframe:
            cible = enrobage(dossier, url, largeur, hauteur, decalage)
            fenetre = (max(FENETRE_ENROBAGE, largeur), visible)
        brute = dossier / "brute.png"
        brute.unlink(missing_ok=True)
        photographier(cible, fenetre, brute, arguments)
        if not brute.is_file() or not brute.stat().st_size:
            sys.exit("erreur : Chrome n'a pas produit d'image")
        attendue = (round(largeur * echelle), round(visible * echelle))
        with Image.open(brute) as prise:
            if prise.width < attendue[0] or prise.height < attendue[1]:
                sys.exit(f"erreur : image {prise.size} plus petite que {attendue}")
            image.paste(prise.crop((0, 0, *attendue)).convert("RGB"), (0, round(decalage * echelle)))
    return image


def capturer(arguments):
    url = adresse(arguments.url)
    largeur, hauteur = arguments.largeur, arguments.hauteur
    avec_iframe = largeur < SEUIL_IFRAME or arguments.pleine_page
    if avec_iframe:
        verifier_iframe(url)
    sortie = Path(arguments.sortie).resolve()
    sortie.parent.mkdir(parents=True, exist_ok=True)
    sortie.unlink(missing_ok=True)

    with tempfile.TemporaryDirectory(prefix="capture-", ignore_cleanup_errors=True) as temporaire:
        dossier = Path(temporaire)
        if arguments.pleine_page:
            hauteur = mesurer_hauteur(url, arguments)
        if hauteur * arguments.echelle > PIXELS_MAX:
            sys.exit(f"erreur : {hauteur} px x {arguments.echelle} dépasse {PIXELS_MAX} px")
        rognee = assembler(dossier, url, hauteur, avec_iframe, arguments)

    rognee.save(sortie)
    if all(mini == maxi for mini, maxi in rognee.getextrema()):
        print("attention : image d'une seule couleur", file=sys.stderr)
    print(f"{sortie} : {largeur} x {hauteur} CSS, image {rognee.width} x {rognee.height}")


def main():
    for flux in (sys.stdout, sys.stderr):
        flux.reconfigure(encoding="utf-8")
    lecteur = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    lecteur.add_argument("--url", required=True, help="adresse ou fichier .html local")
    lecteur.add_argument("--sortie", required=True, help="PNG à écrire")
    lecteur.add_argument("--largeur", type=int, default=390)
    lecteur.add_argument("--hauteur", type=int, default=844)
    lecteur.add_argument("--echelle", type=float, default=1)
    lecteur.add_argument("--sombre", action="store_true")
    lecteur.add_argument("--pleine-page", action="store_true")
    lecteur.add_argument("--attente", type=int, default=8000, help="temps virtuel en ms")
    lecteur.add_argument("--delai-max", type=int, default=90, help="par lancement, en secondes")
    capturer(lecteur.parse_args())


if __name__ == "__main__":
    main()
