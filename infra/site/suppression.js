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

const titre = document.querySelector("h1");
const avertissement = document.getElementById("avertissement");
const confirmation = document.getElementById("confirmation");
const champ = document.getElementById("mot");
const boutonGoogle = document.getElementById("bouton-google");
const reessayer = document.getElementById("reessayer");
const message = document.getElementById("message");

let motEcrit = false;

/** Vrai dès qu'une suppression reste sans réponse connue : un compte est peut-être effacé. Le doute
 * dure jusqu'au rechargement : un 404 peut venir d'un autre compte Google. */
let sortInconnu = false;

/** Le numéro de l'essai en cours. Un essai abandonné — mot défait, jeton reçu, essai suivant — garde
 * l'ancien : ce qu'il rend ensuite, préparation tardive ou connexion finie trop tard, est ignoré. */
let essai = 0;

/** L'indicateur tourne à la place du bouton de Google : `site.css` le dessine sur `aria-busy`. */
function attendre(occupe) {
  boutonGoogle.setAttribute("aria-busy", occupe);
}

function abandonnerLEssai() {
  essai += 1;
  boutonGoogle.replaceChildren();
  attendre(false);
  if (document.activeElement === reessayer) champ.focus();
  reessayer.hidden = true;
}

/** Tant que le sort d'un compte est inconnu, aucun message ne dit qu'il n'a pas été supprimé. Seul
 * « Aucun compte » s'affiche encore : il ne parle que du compte Google de cet essai. L'aspect suit
 * le message affiché : lui seul refuse le champ. */
function annoncer(cas) {
  const affiche = sortInconnu && cas !== 404 ? "autre" : cas;
  message.textContent = MESSAGES[affiche];
  champ.setAttribute("aria-invalid", affiche === 404);
}

function effacerLeMessage() {
  message.textContent = "";
  champ.removeAttribute("aria-invalid");
}

/** Le compte supprimé, la réponse devient le titre, et rien ne propose plus de supprimer. Le titre
 * prend le focus : un lecteur d'écran l'annonce, et le focus ne reste pas sur un élément retiré. */
function montrerLaFin() {
  avertissement.remove();
  confirmation.remove();
  titre.textContent = MESSAGES[204];
  document.title = MESSAGES[204];
  titre.tabIndex = -1;
  titre.focus();
}

function demander(chemin, options) {
  return fetch(chemin, { ...options, signal: AbortSignal.timeout(ATTENTE_MAXIMALE_MS) });
}

async function lireJson(chemin, options) {
  const reponse = await demander(chemin, options);
  if (!reponse.ok) throw new Error(chemin, { cause: reponse.status });
  return reponse.json();
}

function googleEstCharge() {
  return Boolean(window.google?.accounts?.id);
}

/** Le chargement en cours de la bibliothèque de Google, partagé entre les essais. Un échec —
 * erreur, silence ou script sans la bibliothèque — s'oublie, pour que « Réessayer » la redemande ;
 * Chrome rattache cette demande à la première si elle est encore en vol. Un script arrivé après le
 * délai sert à l'essai suivant. */
let chargement = null;

async function chargerGoogle() {
  if (googleEstCharge()) return;
  chargement ??= new Promise((charge, echoue) => {
    const echouer = () => echoue(new Error("script de Google"));
    const script = document.createElement("script");
    script.src = SCRIPT_DE_GOOGLE;
    script.addEventListener("load", () => (googleEstCharge() ? charge() : echouer()));
    script.addEventListener("error", echouer);
    setTimeout(echouer, ATTENTE_MAXIMALE_MS);
    document.head.append(script);
  }).finally(() => {
    chargement = null;
  });
  await chargement;
}

/** Un nonce neuf et un bouton neuf. Le nonce ne se passe qu'à `initialize`, dont Google ne retient
 * que le dernier appel : chaque essai le refait. Un échec propose « Réessayer », et ne s'annonce que
 * si la page ne dit rien : la préparation qui suit une suppression garde son résultat affiché. */
async function preparerLeBouton() {
  abandonnerLEssai();
  attendre(true);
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
    attendre(false);
  } catch (erreur) {
    if (celuiCi !== essai) return;
    if (!message.textContent) annoncer(erreur.cause === 429 ? 429 : "autre");
    attendre(false);
    reessayer.hidden = false;
  }
}

async function supprimerLeCompte(jeton) {
  abandonnerLEssai();
  attendre(true);
  champ.disabled = true;
  effacerLeMessage();
  let cas = "autre";
  try {
    const reponse = await demander("/v1/compte/suppression-web", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ id_token: jeton }),
    });
    if (reponse.status in MESSAGES) cas = reponse.status;
  } catch {
    // Pas de réponse : « autre ».
  }
  if (cas === "autre") sortInconnu = true;
  if (cas === 204) {
    montrerLaFin();
    return;
  }
  annoncer(cas);
  champ.disabled = false;
  preparerLeBouton();
}

champ.addEventListener("input", () => {
  const ecrit = champ.value.trim().toLowerCase() === MOT;
  if (ecrit === motEcrit) return;
  motEcrit = ecrit;
  effacerLeMessage();
  if (ecrit) preparerLeBouton();
  else abandonnerLEssai();
});

reessayer.addEventListener("click", () => {
  effacerLeMessage();
  preparerLeBouton();
});

confirmation.hidden = false;
