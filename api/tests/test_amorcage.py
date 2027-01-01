"""Le script d'amorçage d'une VM neuve, `infra/amorcage.sh` (#47), joué par `sh`.

Le porteur le lance une fois, en root, sur une VM Hetzner fraîchement reconstruite : il prépare
l'hôte — paquets, journaux, Docker, comptes, SSH — et la pile naît au premier déploiement. Il agit
en root sur un serveur joignable : toute précondition se vérifie avant le moindre changement
(première table). La suite le déroule contre de faux binaires — `apt-get`, `useradd`, `visudo`,
`sshd`… — qui notent leurs arguments dans un journal : l'ordre est le contrat, et les droits posés
s'y lisent. Les chemins système vivent sous un préfixe relatif au répertoire du test
(`AMORCAGE_PREFIXE`), pour que le journal attendu s'écrive en constantes et que le contenu des
fichiers écrits se relise. Aucune fixture de `conftest.py` : ni base ni application ici.

`sh` est celui que `just` exige déjà sur chaque poste ; en CI, le `dash` du runner Ubuntu.
"""

import subprocess
from configparser import ConfigParser
from pathlib import Path

import pytest
from scripts_infra import DEPLOYEUR, RACINE_DU_SERVEUR, faux, jouer, poser_faux

PREFIXE = "prefixe"
ADMIN = "porteur"
PUBLIQUE = "deploiement.pub"
"""Le fichier de la clé publique de déploiement, relatif au répertoire du test."""

CLE = "AAAAC3NzaC1lZDI1NTE5AAAAIJMSVxUowlXqTMX5BJ1SVys+VoluexJEEUrd9by4gb/9"
"""Une clé ed25519 jetable, tirée de `ssh-keygen -t ed25519` : 68 caractères en base64."""

LIGNE_PUBLIQUE = f"ssh-ed25519 {CLE} deploiement@arpendo\n"
CLES_ROOT = "ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAIRootRootRoot porteur@poste\n"
CLE_WALG = f"{RACINE_DU_SERVEUR}/walg-ssh-key"

OS_RELEASE = (
    'PRETTY_NAME="Ubuntu 24.04.3 LTS"\n'
    'NAME="Ubuntu"\n'
    'VERSION_ID="24.04"\n'
    'VERSION="24.04.3 LTS (Noble Numbat)"\n'
    "VERSION_CODENAME=noble\n"
    "ID=ubuntu\n"
    "ID_LIKE=debian\n"
    "UBUNTU_CODENAME=noble\n"
)
"""Le `/etc/os-release` d'Ubuntu 24.04, relu sur WSL Ubuntu le 22 décembre 2026, URL ôtées."""

ENV_DU_SERVEUR = f"{RACINE_DU_SERVEUR.removeprefix('/')}/.env"
"""Le `.env` du serveur, relatif au préfixe."""

SECRETS = (
    f"POSTGRES_PASSWORD=factice\nSSH_PRIVATE_KEY_HOST_PATH={CLE_WALG}\nPIEGE=$(touch source)\n"
)
"""Le `.env` du serveur. `PIEGE` créerait un fichier `source` si le script sourçait le `.env`."""

SQUELETTE: dict[str, str] = {
    "etc/os-release": OS_RELEASE,
    "root/.ssh/authorized_keys": CLES_ROOT,
    ENV_DU_SERVEUR: SECRETS,
    CLE_WALG.removeprefix("/"): "clé privée factice\n",
}
"""Ce que porte la VM quand le porteur lance l'amorçage : une Ubuntu 24.04, sa clé
d'administration posée pour root, et ce qu'il a préparé — le `.env` et la clé de la Storage Box."""

REPERTOIRES = [
    "etc/ssh/sshd_config.d",
    "etc/apt/apt.conf.d",
    "etc/apt/sources.list.d",
    "etc/sudoers.d",
]
"""Les répertoires qu'une Ubuntu 24.04 porte déjà, et où le script écrit."""


JOURNALD = "etc/systemd/journald.conf.d/zz-arpendo.conf"
DAEMON = "etc/docker/daemon.json"
REGLAGE_LU = "réglage lu : "


def _note_le_reglage(motif: str, fichier: str) -> str:
    """Le shell d'un faux qui note, quand ses arguments portent `motif`, que `fichier` est déjà en
    place sous le préfixe : le service qui démarre là lit ce réglage-là."""
    return (
        f'case "$*" in *{motif}*) [ ! -s {PREFIXE}/{fichier} ] || '
        f"echo '{REGLAGE_LU}{fichier}' >> \"$JOURNAL\" ;; esac\n"
    )


FAUX = {
    nom: faux(nom)
    for nom in [
        "curl",
        "usermod",
        "install",
        "visudo",
        "sshd",
        "chown",
        "chmod",
    ]
} | {
    # Docker démarre dès son installation : son réglage doit déjà être en place.
    "apt-get": faux("apt-get", _note_le_reglage("docker-ce", DAEMON)),
    "systemctl": faux("systemctl", _note_le_reglage("journald", JOURNALD)),
    # Les utilisateurs créés survivent d'un amorçage à l'autre : le rejeu les retrouve.
    "useradd": faux("useradd", 'for nom; do :; done\necho "$nom" >> "$UTILISATEURS"\n'),
    "id": faux(
        "id",
        'if [ "$1" = -u ]; then echo "$UID_FAUX"; exit 0; fi\ngrep -qx "$1" "$UTILISATEURS"\n',
    ),
    # `git clone <url> <répertoire>` crée le répertoire, que le rejeu retrouve, et note le
    # `umask` sous lequel le clone s'écrit.
    "git": faux(
        "git",
        'if [ "$1" = clone ]; then mkdir -p "$3"; echo "umask $(umask)" >> "$JOURNAL"; fi\n',
    ),
    "readlink": faux("readlink", 'echo "$SH_CIBLE"\n'),
    "stat": faux("stat", 'echo "$DROITS"\n'),
    "dpkg": faux("dpkg", "echo amd64\n"),
}

ID_ROOT = "id -u"
SH = f"readlink -f {PREFIXE}/bin/sh"
STAT = f"stat -c %U:%a {PREFIXE}/{ENV_DU_SERVEUR}"
LECTURES = {ID_ROOT, SH, STAT}
"""Ce que le script lance avant de changer quoi que ce soit : il ne fait que lire."""

KEYRINGS = f"{PREFIXE}/etc/apt/keyrings"
SUDOERS = f"{PREFIXE}/etc/sudoers.d"
SSH_ADMIN = f"{PREFIXE}/home/{ADMIN}/.ssh"
SSH_DEPLOIEMENT = f"{PREFIXE}/home/deploiement/.ssh"
DEPOT = f"{PREFIXE}{RACINE_DU_SERVEUR}/depot"
CLE_WALG_HOTE = f"{PREFIXE}{CLE_WALG}"

CREE_ADMIN = f"useradd --create-home --shell /bin/bash {ADMIN}"
CREE_DEPLOIEMENT = "useradd --create-home --shell /bin/sh deploiement"
CLONE = f"git clone https://github.com/plecart/arpendo.git {DEPOT}"
UMASK_DU_CLONE = "umask 0022"
"""Le clone reste lisible de `caddy`, qui en monte le Caddyfile, même sous le `umask` 077 d'un
porteur prudent — celui sous lequel `_amorcer` lance le script."""
VISUDO_ADMIN = f"visudo -cf {SUDOERS}/.arpendo-admin"
VISUDO_DEPLOYER = f"visudo -cf {SUDOERS}/.arpendo-deployer"
SSHD_T = "sshd -t"
RECHARGE_SSH = "systemctl try-reload-or-restart ssh"

NOMINAL = [
    ID_ROOT,
    SH,
    STAT,
    "apt-get update",
    "apt-get -y -o Dpkg::Options::=--force-confdef -o Dpkg::Options::=--force-confold upgrade",
    "apt-get -y install ca-certificates curl git unattended-upgrades",
    "systemctl restart systemd-journald",
    f"{REGLAGE_LU}{JOURNALD}",
    f"install -m 0755 -d {KEYRINGS}",
    f"curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o {KEYRINGS}/docker.asc",
    f"chmod a+r {KEYRINGS}/docker.asc",
    "dpkg --print-architecture",
    "apt-get update",
    "apt-get -y install docker-ce docker-ce-cli containerd.io docker-buildx-plugin "
    "docker-compose-plugin",
    f"{REGLAGE_LU}{DAEMON}",
    "systemctl enable docker",
    "systemctl restart docker",
    f"id {ADMIN}",
    CREE_ADMIN,
    f"usermod -aG sudo {ADMIN}",
    f"chown {ADMIN}:{ADMIN} {SSH_ADMIN} {SSH_ADMIN}/authorized_keys",
    f"chmod 700 {SSH_ADMIN}",
    f"chmod 600 {SSH_ADMIN}/authorized_keys",
    f"chmod 0440 {SUDOERS}/.arpendo-admin",
    VISUDO_ADMIN,
    "id deploiement",
    CREE_DEPLOIEMENT,
    f"chown deploiement:deploiement {SSH_DEPLOIEMENT} {SSH_DEPLOIEMENT}/authorized_keys",
    f"chmod 700 {SSH_DEPLOIEMENT}",
    f"chmod 600 {SSH_DEPLOIEMENT}/authorized_keys",
    f"chmod 0440 {SUDOERS}/.arpendo-deployer",
    VISUDO_DEPLOYER,
    CLONE,
    UMASK_DU_CLONE,
    f"install -m 755 {DEPOT}/infra/deployer.sh {PREFIXE}{DEPLOYEUR}",
    f"chown 999:999 {CLE_WALG_HOTE}",
    f"chmod 0400 {CLE_WALG_HOTE}",
    SSHD_T,
    RECHARGE_SSH,
]
"""L'ordre de l'amorçage : les préconditions, les paquets, les journaux — avant Docker, dont le
premier démarrage lit déjà le sien —, Docker, l'administrateur, le compte de déploiement, le dépôt
et le déployeur, la clé de la Storage Box — puis SSH durci en dernier, quand l'administrateur peut
déjà se connecter : un échec en chemin ne ferme pas la porte au porteur."""

REJEU = [
    appel for appel in NOMINAL if appel not in {CREE_ADMIN, CREE_DEPLOIEMENT, CLONE, UMASK_DU_CLONE}
]
"""Un second amorçage ne recrée ni les comptes ni le clone, et repasse tout le reste — Docker
redémarré compris, qui lit alors le réglage de ses journaux s'il était déjà installé."""

CLES_DEPLOIEMENT = (
    f'restrict,command="sudo -n {DEPLOYEUR} \\"$SSH_ORIGINAL_COMMAND\\"" ssh-ed25519 {CLE}\n'
)

ECRITS = {
    "etc/ssh/sshd_config.d/00-arpendo.conf": (
        "PasswordAuthentication no\nKbdInteractiveAuthentication no\nPermitRootLogin no\n"
    ),
    "etc/apt/apt.conf.d/20auto-upgrades": (
        'APT::Periodic::Update-Package-Lists "1";\nAPT::Periodic::Unattended-Upgrade "1";\n'
    ),
    "etc/apt/sources.list.d/docker.sources": (
        "Types: deb\n"
        "URIs: https://download.docker.com/linux/ubuntu\n"
        "Suites: noble\n"
        "Components: stable\n"
        "Architectures: amd64\n"
        "Signed-By: /etc/apt/keyrings/docker.asc\n"
    ),
    JOURNALD: (
        "[Journal]\n"
        "Storage=persistent\n"
        "MaxFileSec=1day\n"
        "MaxRetentionSec=28day\n"
        "ForwardToSyslog=no\n"
    ),
    DAEMON: '{"log-driver": "journald"}\n',
    f"home/{ADMIN}/.ssh/authorized_keys": CLES_ROOT,
    "home/deploiement/.ssh/authorized_keys": CLES_DEPLOIEMENT,
    "etc/sudoers.d/arpendo-admin": f"{ADMIN} ALL=(ALL) NOPASSWD:ALL\n",
    "etc/sudoers.d/arpendo-deployer": f"deploiement ALL=(root) NOPASSWD: {DEPLOYEUR}\n",
}
"""Le contenu exact de chaque fichier que l'amorçage écrit, sous le préfixe."""


def _preparer(tmp_path: Path, fichiers: dict[str, str | None] | None = None) -> None:
    """Pose les faux binaires et la VM du porteur ; `fichiers` remplace (ou retire, à `None`) un
    fichier du squelette ou la clé publique."""
    poser_faux(tmp_path, FAUX)
    (tmp_path / "utilisateurs").write_text("", encoding="utf-8")
    for repertoire in REPERTOIRES:
        (tmp_path / PREFIXE / repertoire).mkdir(parents=True)
    contenus: dict[str, str | None] = {PUBLIQUE: LIGNE_PUBLIQUE}
    for chemin, contenu in {**SQUELETTE, **(fichiers or {})}.items():
        contenus[chemin if chemin == PUBLIQUE else f"{PREFIXE}/{chemin}"] = contenu
    for chemin, contenu in contenus.items():
        if contenu is not None:
            (tmp_path / chemin).parent.mkdir(parents=True, exist_ok=True)
            (tmp_path / chemin).write_text(contenu, encoding="utf-8", newline="")


def _amorcer(
    tmp_path: Path, *arguments: str, environnement: dict[str, str] | None = None
) -> tuple[subprocess.CompletedProcess[str], list[str] | None]:
    """Joue le script sur la VM préparée ; rend son issue et le journal des faux s'il existe."""
    return jouer(
        "amorcage.sh",
        tmp_path,
        arguments,
        {
            "AMORCAGE_PREFIXE": PREFIXE,
            "UTILISATEURS": (tmp_path / "utilisateurs").as_posix(),
            "UID_FAUX": "0",
            "SH_CIBLE": "/usr/bin/dash",
            "DROITS": "root:600",
            **(environnement or {}),
        },
        prelude="umask 077; ",
    )


def _arbre(tmp_path: Path) -> dict[str, bytes | None]:
    """Chaque chemin sous le préfixe, et son contenu — `None` pour un répertoire."""
    prefixe = tmp_path / PREFIXE
    return {
        chemin.relative_to(prefixe).as_posix(): None if chemin.is_dir() else chemin.read_bytes()
        for chemin in sorted(prefixe.rglob("*"))
    }


def _os_release(**champs: str) -> str:
    """Le `/etc/os-release` d'Ubuntu 24.04, un champ remplacé."""
    lignes = dict(ligne.split("=", 1) for ligne in OS_RELEASE.splitlines())
    return "".join(f"{cle}={valeur}\n" for cle, valeur in {**lignes, **champs}.items())


USAGE = "usage"

REFUS = [
    pytest.param([], {}, {}, 2, USAGE, id="aucun-argument"),
    pytest.param([ADMIN], {}, {}, 2, USAGE, id="un-argument"),
    pytest.param([ADMIN, PUBLIQUE, "x"], {}, {}, 2, USAGE, id="trois-arguments"),
    pytest.param(["", PUBLIQUE], {}, {}, 2, USAGE, id="nom-vide"),
    pytest.param(["Porteur", PUBLIQUE], {}, {}, 2, USAGE, id="nom-majuscule"),
    pytest.param(["1porteur", PUBLIQUE], {}, {}, 2, USAGE, id="nom-chiffre-en-tete"),
    pytest.param(["-porteur", PUBLIQUE], {}, {}, 2, USAGE, id="nom-tiret-en-tete"),
    pytest.param(["por_teur", PUBLIQUE], {}, {}, 2, USAGE, id="nom-souligne"),
    pytest.param(["porteùr", PUBLIQUE], {}, {}, 2, USAGE, id="nom-accentue"),
    pytest.param(["por teur", PUBLIQUE], {}, {}, 2, USAGE, id="nom-espace"),
    pytest.param(["porteur;id", PUBLIQUE], {}, {}, 2, USAGE, id="nom-point-virgule"),
    pytest.param(["porteur\nroot", PUBLIQUE], {}, {}, 2, USAGE, id="nom-saut-de-ligne"),
    pytest.param(["a" * 33, PUBLIQUE], {}, {}, 2, USAGE, id="nom-33-caracteres"),
    pytest.param(["root", PUBLIQUE], {}, {}, 2, USAGE, id="nom-root"),
    pytest.param(["deploiement", PUBLIQUE], {}, {}, 2, USAGE, id="nom-deploiement"),
    pytest.param([ADMIN, PUBLIQUE], {}, {"UID_FAUX": "1000"}, 1, "root", id="pas-root"),
    pytest.param(
        [ADMIN, PUBLIQUE], {"etc/os-release": None}, {}, 1, "Ubuntu 24.04", id="os-absent"
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {"etc/os-release": _os_release(VERSION_ID='"22.04"')},
        {},
        1,
        "Ubuntu 24.04",
        id="ubuntu-22-04",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {"etc/os-release": _os_release(ID="debian")},
        {},
        1,
        "Ubuntu 24.04",
        id="debian",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE], {}, {"SH_CIBLE": "/usr/bin/bash"}, 1, "dash", id="sh-n-est-pas-dash"
    ),
    pytest.param([ADMIN, "absente.pub"], {}, {}, 1, "absente.pub manque", id="cle-absente"),
    pytest.param([ADMIN, PUBLIQUE], {PUBLIQUE: ""}, {}, 1, "une ligne", id="cle-vide"),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {PUBLIQUE: LIGNE_PUBLIQUE * 2},
        {},
        1,
        "une ligne",
        id="cle-deux-lignes",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {PUBLIQUE: f"{LIGNE_PUBLIQUE}ssh-ed25519 {CLE}"},
        {},
        1,
        "une ligne",
        id="cle-seconde-ligne-sans-fin",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {PUBLIQUE: f'command="sh" ssh-ed25519 {CLE}\n'},
        {},
        1,
        "ssh-ed25519",
        id="cle-precedee-d-options",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {PUBLIQUE: f"ssh-rsa {CLE}\n"},
        {},
        1,
        "ssh-ed25519",
        id="cle-d-un-autre-type",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {PUBLIQUE: f"ssh-ed25519 {'AAAAB3NzaC1yc2EAAAAI'.ljust(len(CLE), 'A')}\n"},
        {},
        1,
        "ssh-ed25519",
        id="cle-dont-le-corps-n-est-pas-ed25519",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {PUBLIQUE: f"ssh-ed25519 {CLE[:-1]}\n"},
        {},
        1,
        "ssh-ed25519",
        id="cle-tronquee",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {PUBLIQUE: f"ssh-ed25519 {CLE}A\n"},
        {},
        1,
        "ssh-ed25519",
        id="cle-allongee",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {PUBLIQUE: f"ssh-ed25519 {CLE[:-1]}!\n"},
        {},
        1,
        "ssh-ed25519",
        id="cle-caractere-interdit",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {PUBLIQUE: f"ssh-ed25519 {CLE}\r\n"},
        {},
        1,
        "ssh-ed25519",
        id="cle-fin-de-ligne-windows",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {"root/.ssh/authorized_keys": None},
        {},
        1,
        "/root/.ssh/authorized_keys",
        id="cles-de-root-absentes",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {"root/.ssh/authorized_keys": ""},
        {},
        1,
        "/root/.ssh/authorized_keys",
        id="cles-de-root-vides",
    ),
    pytest.param([ADMIN, PUBLIQUE], {ENV_DU_SERVEUR: None}, {}, 1, ".env manque", id="env-absent"),
    pytest.param(
        [ADMIN, PUBLIQUE], {}, {"DROITS": "root:644"}, 1, "600", id="env-lisible-par-tous"
    ),
    pytest.param([ADMIN, PUBLIQUE], {}, {"DROITS": "porteur:600"}, 1, "600", id="env-pas-a-root"),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {ENV_DU_SERVEUR: "POSTGRES_PASSWORD=factice\n"},
        {},
        1,
        "SSH_PRIVATE_KEY_HOST_PATH",
        id="env-sans-chemin-de-cle",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {ENV_DU_SERVEUR: f"{SECRETS}SSH_PRIVATE_KEY_HOST_PATH={CLE_WALG}\n"},
        {},
        1,
        "SSH_PRIVATE_KEY_HOST_PATH",
        id="env-deux-chemins-de-cle",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {ENV_DU_SERVEUR: "SSH_PRIVATE_KEY_HOST_PATH=opt/arpendo/walg-ssh-key\n"},
        {},
        1,
        "absolu",
        id="env-chemin-de-cle-relatif",
    ),
    pytest.param(
        [ADMIN, PUBLIQUE],
        {CLE_WALG.removeprefix("/"): None},
        {},
        1,
        CLE_WALG,
        id="cle-de-la-storage-box-absente",
    ),
]


@pytest.mark.parametrize(("arguments", "fichiers", "environnement", "sortie", "motif"), REFUS)
def test_une_precondition_manquante_arrete_l_amorcage_avant_tout_changement(
    tmp_path: Path,
    arguments: list[str],
    fichiers: dict[str, str | None],
    environnement: dict[str, str],
    sortie: int,
    motif: str,
) -> None:
    """Sortie 2 sur un appel mal formé, 1 sur une précondition, un message qui nomme ce qui
    manque — et rien de changé : le script n'a fait que lire.

    Le motif attendu lie chaque cas à sa garde : un refus venu d'une autre garde ne le satisfait
    pas.
    """
    _preparer(tmp_path, fichiers)
    avant = _arbre(tmp_path)

    fini, journal = _amorcer(tmp_path, *arguments, environnement=environnement)

    assert fini.returncode == sortie, f"sortie {fini.returncode} : {fini.stderr}"
    assert motif in fini.stderr, f"le refus ne nomme pas « {motif} » : {fini.stderr}"
    assert set(journal or []) <= LECTURES, f"changements malgré le refus : {journal}"
    assert _arbre(tmp_path) == avant


@pytest.mark.parametrize(
    ("arguments", "publique"),
    [
        pytest.param(["a", PUBLIQUE], LIGNE_PUBLIQUE, id="nom-d-une-lettre"),
        pytest.param(["a" + "b-9" * 10 + "c", PUBLIQUE], LIGNE_PUBLIQUE, id="nom-32-caracteres"),
        pytest.param([ADMIN, PUBLIQUE], f"ssh-ed25519 {CLE}\n", id="cle-sans-commentaire"),
        pytest.param([ADMIN, PUBLIQUE], f"ssh-ed25519 {CLE} c", id="cle-sans-fin-de-ligne"),
    ],
)
def test_les_bornes_des_preconditions_sont_acceptees(
    tmp_path: Path, arguments: list[str], publique: str
) -> None:
    """Le nom `^[a-z][a-z0-9-]{0,31}$` à ses deux bornes, et la clé seule sur sa ligne, avec ou
    sans commentaire ni saut de ligne final : le compte de déploiement ne porte que la clé."""
    _preparer(tmp_path, {PUBLIQUE: publique})

    fini, _ = _amorcer(tmp_path, *arguments)

    assert fini.returncode == 0, f"sortie {fini.returncode} : {fini.stderr}"
    cles = tmp_path / PREFIXE / "home/deploiement/.ssh/authorized_keys"
    assert cles.read_text(encoding="utf-8") == CLES_DEPLOIEMENT


def test_un_amorcage_prepare_l_hote_dans_l_ordre_et_finit_par_durcir_ssh(tmp_path: Path) -> None:
    """Préconditions, paquets, journaux et Docker, administrateur, compte de déploiement, dépôt et
    déployeur, clé de la Storage Box, puis SSH — le `.env` jamais sourcé, aucun candidat de
    sudoers laissé.

    Les droits se lisent dans le journal : `.ssh` en 700 et `authorized_keys` en 600 au nom de
    chaque compte, chaque sudoers en 0440 avant `visudo`, la clé de la Storage Box à 999:999 en
    0400. Le compte de déploiement n'entre dans aucun groupe, `docker` compris.
    """
    _preparer(tmp_path)

    fini, journal = _amorcer(tmp_path, ADMIN, PUBLIQUE)

    assert fini.returncode == 0, f"sortie {fini.returncode} : {fini.stderr}"
    assert journal == NOMINAL
    assert not (tmp_path / "source").exists(), "le `.env` a été sourcé"
    assert sorted(p.name for p in (tmp_path / SUDOERS).iterdir()) == [
        "arpendo-admin",
        "arpendo-deployer",
    ], "un candidat de sudoers est resté"
    assert "tag" in fini.stdout and "22" in fini.stdout, f"la suite n'est pas dite : {fini.stdout}"
    suite = fini.stdout[fini.stdout.index("La suite") :]
    assert suite.index("restaurer la base") < suite.index("poser le tag"), (
        f"déployée d'abord, une base neuve écraserait les archives : {suite}"
    )
    assert "sudo true" in suite, f"`sudo -v` demande un mot de passe à l'administrateur : {suite}"


@pytest.mark.parametrize(("chemin", "contenu"), [pytest.param(*e, id=e[0]) for e in ECRITS.items()])
def test_un_amorcage_ecrit_chaque_fichier_au_caractere_pres(
    tmp_path: Path, chemin: str, contenu: str
) -> None:
    """SSH par clé seule et root interdit, mises à jour automatiques, dépôt officiel de Docker,
    journal du système et pilote de journaux de Docker, les deux `authorized_keys` et les deux
    sudoers."""
    _preparer(tmp_path)

    fini, _ = _amorcer(tmp_path, ADMIN, PUBLIQUE)

    assert fini.returncode == 0, f"sortie {fini.returncode} : {fini.stderr}"
    assert (tmp_path / PREFIXE / chemin).read_bytes().decode("utf-8") == contenu


def test_une_ligne_de_journal_est_effacee_avant_les_30_jours_promis(tmp_path: Path) -> None:
    """La politique de confidentialité promet 30 jours aux journaux du serveur (cadrage §12.2 ; ADR
    `backend-14`). `journald` efface un fichier entier, à la rotation qui suit la rétention de sa
    plus vieille ligne : l'âge maximal est la rétention plus la durée d'un fichier.

    Aucune copie ne part vers `rsyslog`, qui la garderait sous sa propre rétention : Ubuntu l'active
    par `/usr/lib/systemd/journald.conf.d/syslog.conf`, et entre deux fichiers de réglage, de
    quelque répertoire qu'ils viennent, c'est le dernier par ordre de nom qui l'emporte (`man
    journald.conf`, systemd 255).
    """
    _preparer(tmp_path)
    fini, _ = _amorcer(tmp_path, ADMIN, PUBLIQUE)
    assert fini.returncode == 0, f"sortie {fini.returncode} : {fini.stderr}"

    lu = ConfigParser()
    lu.read(tmp_path / PREFIXE / JOURNALD, encoding="utf-8")
    durees = [lu["Journal"][cle] for cle in ("MaxRetentionSec", "MaxFileSec")]
    assert sum(int(duree.removesuffix("day")) for duree in durees) <= 30, f"durées : {durees}"
    assert lu["Journal"]["ForwardToSyslog"] == "no"
    assert Path(JOURNALD).name > "syslog.conf", "le réglage d'Ubuntu l'emporterait"


@pytest.mark.parametrize(
    ("echec", "absent"),
    [
        pytest.param(VISUDO_ADMIN, "etc/sudoers.d/arpendo-admin", id="sudoers-admin-refuse"),
        pytest.param(
            VISUDO_DEPLOYER, "etc/sudoers.d/arpendo-deployer", id="sudoers-deployer-refuse"
        ),
        pytest.param(SSHD_T, "etc/ssh/sshd_config.d/00-arpendo.conf", id="sshd-refuse"),
    ],
)
def test_une_configuration_refusee_par_son_validateur_n_est_pas_mise_en_place(
    tmp_path: Path, echec: str, absent: str
) -> None:
    """`visudo -cf` refuse un sudoers, ou `sshd -t` la configuration : sortie 1, le fichier n'est
    pas en place — ni lui ni son candidat — et rien ne suit, pas même le rechargement de SSH."""
    _preparer(tmp_path)

    fini, journal = _amorcer(tmp_path, ADMIN, PUBLIQUE, environnement={"ECHEC": echec})

    assert fini.returncode == 1, f"sortie {fini.returncode} : {fini.stderr}"
    assert journal == NOMINAL[: NOMINAL.index(echec) + 1]
    restants = [p.name for p in (tmp_path / PREFIXE / absent).parent.iterdir()]
    assert not [nom for nom in restants if Path(absent).name in nom], f"laissé : {restants}"


def test_un_amorcage_rejoue_ne_recree_rien_et_laisse_l_hote_identique(tmp_path: Path) -> None:
    """Une reconstruction ratée se rejoue : le second passage retrouve les comptes et le clone,
    repasse tout le reste et réécrit chaque fichier à l'identique, sans doublon."""
    _preparer(tmp_path)
    premier, _ = _amorcer(tmp_path, ADMIN, PUBLIQUE)
    assert premier.returncode == 0, f"sortie {premier.returncode} : {premier.stderr}"
    apres_premier = _arbre(tmp_path)

    second, journal = _amorcer(tmp_path, ADMIN, PUBLIQUE)

    assert second.returncode == 0, f"sortie {second.returncode} : {second.stderr}"
    assert journal == REJEU
    assert _arbre(tmp_path) == apres_premier


def test_sans_surcharge_les_chemins_sont_ceux_du_systeme(tmp_path: Path) -> None:
    """`AMORCAGE_PREFIXE` vide ramène aux chemins du système : le premier qu'il lit manque ou
    n'est pas celui d'une VM préparée — `/etc/os-release` hors d'Ubuntu 24.04, sinon le
    `/root/.ssh/authorized_keys` qu'un utilisateur ne lit pas —, et le refus le nomme."""
    _preparer(tmp_path)
    avant = _arbre(tmp_path)

    fini, journal = _amorcer(tmp_path, ADMIN, PUBLIQUE, environnement={"AMORCAGE_PREFIXE": ""})

    assert fini.returncode == 1, f"sortie {fini.returncode} : {fini.stderr}"
    assert " /etc/os-release" in fini.stderr or " /root/.ssh/" in fini.stderr, fini.stderr
    assert PREFIXE not in fini.stderr, f"le préfixe des tests a servi : {fini.stderr}"
    assert set(journal or []) <= {ID_ROOT, "readlink -f /bin/sh"}, journal
    assert _arbre(tmp_path) == avant
