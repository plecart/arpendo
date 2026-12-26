// La page de suppression du compte (#155, décisions 9 à 14 ; ADR `backend-10`, décision 7). Le mot
// « supprimer » écrit fait apparaître le bouton Google ; la connexion supprime le compte. Rien de
// Google ne se charge avant. Le jeton ne vit que le temps de son envoi : ni console, ni URL, ni
// stockage.

const MOT = "supprimer";
const SCRIPT_DE_GOOGLE = "https://accounts.google.com/gsi/client?hl=fr";

/** Au-delà, une requête sans réponse compte pour un réseau coupé. */
const ATTENTE_MAXIMALE_MS = 15_000;

const MESSAGES = {
  204: "Ton compte Arpendo a été supprimé.",
  404: "Aucun compte Arpendo n'est lié à ce compte Google.",
  503: "Google ne répond pas. Ton compte n'a pas été supprimé. Réessaie dans un instant.",
  429: "Trop d'essais. Ton compte n'a pas été supprimé. Réessaie dans une minute.",
  401: "La connexion a expiré. Ton compte n'a pas été supprimé. Reconnecte-toi.",
  autre: "Nous n'avons pas pu confirmer la suppression. Vérifie ta connexion et réessaie.",
};

const confirmation = document.getElementById("confirmation");
const champ = document.getElementById("mot");
const boutonGoogle = document.getElementById("bouton-google");
const reessayer = document.getElementById("reessayer");
const message = document.getElementById("message");

let motEcrit = false;

/** Le numéro de l'essai en cours. Un essai abandonné — mot défait, jeton reçu, essai suivant — garde
 * l'ancien : ce qu'il rend ensuite, préparation tardive ou connexion finie trop tard, est ignoré. */
let essai = 0;

function abandonnerLEssai() {
  essai += 1;
  boutonGoogle.replaceChildren();
  reessayer.hidden = true;
}

function demander(chemin, options) {
  return fetch(chemin, { ...options, signal: AbortSignal.timeout(ATTENTE_MAXIMALE_MS) });
}

async function lireJson(chemin, options) {
  const reponse = await demander(chemin, options);
  if (!reponse.ok) throw new Error(chemin, { cause: reponse.status });
  return reponse.json();
}

/** Le chargement de la bibliothèque de Google, fait une fois ; un échec s'oublie, pour que
 * « Réessayer » recharge. */
let bibliotheque = null;

function chargerGoogle() {
  bibliotheque ??= new Promise((charge, echoue) => {
    const script = document.createElement("script");
    script.src = SCRIPT_DE_GOOGLE;
    script.addEventListener("load", charge);
    script.addEventListener("error", () => {
      bibliotheque = null;
      echoue(new Error("script de Google"));
    });
    document.head.append(script);
  });
  return bibliotheque;
}

/** Un nonce neuf et un bouton neuf. Le nonce ne se passe qu'à `initialize`, dont Google ne retient
 * que le dernier appel : chaque essai le refait. */
async function preparerLeBouton() {
  abandonnerLEssai();
  const celuiCi = essai;
  try {
    const [{ google_web_client_id }, { nonce }] = await Promise.all([
      lireJson("/configuration.json"),
      lireJson("/v1/auth/nonce", { method: "POST" }),
      chargerGoogle(),
    ]);
    if (celuiCi !== essai) return;
    google.accounts.id.initialize({
      client_id: google_web_client_id,
      nonce,
      callback: ({ credential }) => {
        if (celuiCi === essai) supprimerLeCompte(credential);
      },
    });
    google.accounts.id.renderButton(boutonGoogle, { type: "standard", size: "large" });
  } catch (erreur) {
    if (celuiCi !== essai) return;
    message.textContent = erreur.cause === 429 ? MESSAGES[429] : MESSAGES.autre;
    reessayer.hidden = false;
  }
}

async function supprimerLeCompte(jeton) {
  abandonnerLEssai();
  champ.disabled = true;
  message.textContent = "";
  let statut;
  try {
    const reponse = await demander("/v1/compte/suppression-web", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ id_token: jeton }),
    });
    statut = reponse.status;
  } catch {
    statut = "autre";
  }
  message.textContent = MESSAGES[statut] ?? MESSAGES.autre;
  if (statut === 204) {
    confirmation.remove();
    return;
  }
  champ.disabled = false;
  preparerLeBouton();
}

champ.addEventListener("input", () => {
  const ecrit = champ.value.trim().toLowerCase() === MOT;
  if (ecrit === motEcrit) return;
  motEcrit = ecrit;
  message.textContent = "";
  if (ecrit) preparerLeBouton();
  else abandonnerLEssai();
});

reessayer.addEventListener("click", () => {
  message.textContent = "";
  preparerLeBouton();
});

confirmation.hidden = false;
