using System;
using System.Threading.Tasks;
using Arpendo.Client.Compte;
using Arpendo.Client.Demarrage;
using Arpendo.Client.Reseau;
using Arpendo.Domaine.Reseau;
using UnityEngine;

namespace Arpendo.Client.Banc
{
    /// <summary>
    /// PROVISOIRE : retiré par l'issue de l'écran Connexion (spec UX §4), qui le remplace. Le banc de
    /// connexion des builds de développement (PR #184, réponse V3 du go), que <c>Amorce</c> monte sur
    /// Android seulement : se connecter, lire son compte (<c>GET /v1/compte</c>), forcer un jeton, se
    /// déconnecter, supprimer le compte.
    /// </summary>
    /// <remarks>
    /// Un outil de développement en IMGUI, sans asset ni UXML, hors des écrans du produit. Chaque
    /// geste affiche son issue et l'écrit au journal, préfixée de <c>banc de connexion : </c>, à lire
    /// par <c>adb logcat -s Unity</c> : l'identifiant et le pseudo du compte, l'adresse, les codes et
    /// les raisons. Jamais un jeton : le texte d'une réponse du relais n'en porte pas, et une
    /// exception ne s'écrit que par sa classe.
    /// </remarks>
    public sealed class BancDeConnexion : MonoBehaviour
    {
        const string Prefixe = "banc de connexion : ";

        // 1 dp vaut 1 px à la densité de référence d'Android, 160 dpi.
        const float DpiDeReference = 160f;

        // La cible tactile minimale, en dp : --touch-target-min de la spec UX §1.4 (Jetons/Commun.uss).
        const float HauteurDeBouton = 48f;

        RelaisAvecAdresse relais;
        ClientDuCompte compte;
        string journal = "";
        bool occupe;

        void Start()
        {
            var configuration = Configuration.Lire();
            if (configuration == null)
            {
                Noter("configuration absente : la build n'a écrit ni API_BASE_URL ni GOOGLE_WEB_CLIENT_ID");
                return;
            }
            var android = new RelaisAndroid(configuration);
            var numeroDeBuild = android.NumeroDeBuild();
            relais = new RelaisAvecAdresse(android);
            var client = new ClientHttp(new TransportUnity(), new Reprises(delai => Task.Delay(delai)), numeroDeBuild);
            compte = new ClientDuCompte(relais, client, configuration.RacineApi);
            Noter($"build {numeroDeBuild}, api {configuration.RacineApi}, adresse {Adresse()}");
        }

        void OnGUI()
        {
            var echelle = Screen.dpi > 0 ? Screen.dpi / DpiDeReference : 1f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(echelle, echelle, 1f));
            GUILayout.BeginArea(Zone(Screen.safeArea, Screen.height, echelle));
            GUI.enabled = relais != null && !occupe;
            Geste("Se connecter", async () => $"{await relais.SeConnecter()}, adresse {Adresse()}");
            Geste("Mon compte", async () => Decrire(await compte.MonCompte()));
            Geste("Jeton forcé", async () => (await relais.JetonAcces(forcer: true)).ToString());
            Geste("Se déconnecter", async () => $"{await relais.SeDeconnecter()}, adresse {Adresse()}");
            Geste("Supprimer le compte", async () => $"{await relais.SupprimerCompte()}, adresse {Adresse()}");
            GUI.enabled = true;
            GUILayout.Label(journal);
            GUILayout.EndArea();
        }

        /// <summary>
        /// La zone du banc, en unités d'IMGUI : la moitié basse de la zone sûre. La moitié haute reste
        /// au banc de saisie (PR #181), qu'une build de développement monte aussi, en haut de l'écran.
        /// </summary>
        /// <param name="zoneSure">La zone sûre, en pixels, origine en bas à gauche (<c>Screen.safeArea</c>).</param>
        /// <param name="hauteurEcran">La hauteur de l'écran, en pixels.</param>
        /// <param name="echelle">Les pixels par unité d'IMGUI.</param>
        /// <returns>Le rectangle, origine en haut à gauche, comme le veut IMGUI.</returns>
        public static Rect Zone(Rect zoneSure, float hauteurEcran, float echelle)
        {
            var moitie = zoneSure.height / 2f;
            var haut = hauteurEcran - zoneSure.yMax + moitie;
            return new Rect(zoneSure.x / echelle, haut / echelle, zoneSure.width / echelle, moitie / echelle);
        }

        // Un bouton, et son geste lancé au toucher ; un seul geste à la fois.
        void Geste(string nom, Func<Task<string>> geste)
        {
            if (GUILayout.Button(nom, GUILayout.Height(HauteurDeBouton)))
                Lancer(nom, geste);
        }

        async void Lancer(string nom, Func<Task<string>> geste)
        {
            occupe = true;
            try
            {
                Noter($"{nom} → {await geste()}");
            }
            catch (Exception e)
            {
                Noter($"{nom} → exception {e.GetType().Name}");
            }
            finally
            {
                occupe = false;
            }
        }

        string Adresse() => relais.Adresse ?? "aucune";

        static string Decrire(ReponseDuCompte reponse)
        {
            if (reponse.Id != null)
                return $"compte {reponse.Id}, pseudo {reponse.Pseudo ?? "aucun"}";
            if (reponse.Issue.SansJeton != null)
                return reponse.Issue.SansJeton.ToString();
            return Decrire(reponse.Issue.Echange);
        }

        static string Decrire(EchangeClasse echange) =>
            echange.Raison == null ? echange.Issue.ToString() : $"{echange.Issue}({echange.Raison})";

        void Noter(string ligne)
        {
            journal = ligne + Environment.NewLine + journal;
            Debug.Log(Prefixe + ligne);
        }
    }
}
