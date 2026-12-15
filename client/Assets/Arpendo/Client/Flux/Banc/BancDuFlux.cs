using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Arpendo.Domaine.Flux;
using UnityEngine;
using UnityEngine.Networking;

namespace Arpendo.Client.Flux.Banc
{
    /// <summary>
    /// Le banc de mesure du prototype 1 de l'ADR client-05 (issue #157, décision « Les
    /// instruments ») : PROVISOIRE, retiré avant le merge avec ce dossier et <c>Editeur/Banc/</c>.
    /// </summary>
    /// <remarks>
    /// <para>Il ne démarre que dans l'APK de <c>Arpendo.Editeur.Banc.ConstruireBanc</c>, seule build
    /// qui porte la clé du serveur d'essai : sans elle — éditeur, tests, AAB du produit —, rien.</para>
    /// <para>Il ouvre <c>/essai/flux</c> par <see cref="ConnexionUnityWebRequest"/>, en
    /// <see cref="Version"/> ; émet un événement toutes les <see cref="PeriodeDEmissionS"/> tant
    /// que le flux est ouvert, et un à chaque reprise ; écrit le fichier de mesures au format
    /// d'<c>essais/sse/README.md</c>, « Le fichier de mesures », une ligne vidée à chaque écriture,
    /// sous <c>Application.persistentDataPath</c> — sur Android,
    /// <c>/sdcard/Android/data/com.arpendo.game/files/</c> —, nommé par la date de départ.</para>
    /// <para><c>connecte</c> s'écrit au premier octet de la réponse 200 : le serveur n'écrit rien
    /// avant son premier événement ou son premier battement, 20 s au plus.</para>
    /// </remarks>
    public sealed class BancDuFlux : MonoBehaviour
    {
        /// <summary>La ressource qui porte la clé, écrite par <c>ConstruireBanc</c> le temps d'une build.</summary>
        public const string RessourceDeLaCle = "EssaiSseCle";

        // HTTP/2 d'abord ; HttpForcedVersion.HTTP1_1 si (a) n'y tient pas les neuf seuils (issue
        // #157, décision « Ordre des essais »). Imposée, pour que la passe mesure bien la version
        // qu'elle nomme.
        const HttpForcedVersion Version = HttpForcedVersion.HTTP2;

        const string Serveur = "https://api.arpendo.fr/essai/";
        const double PeriodeDEmissionS = 5;
        const double PeriodeDesRelevesS = 60;
        const long NonAutorise = 401;
        static readonly CultureInfo Invariante = CultureInfo.InvariantCulture;

        readonly List<(EvenementSse evenement, double recuMs)> recus = new List<(EvenementSse, double)>();
        StreamWriter fichier;
        ConnexionMesuree connexion;
        string cle;

        // Un octet reçu depuis la dernière ouverture, sans fin, mort ni pause depuis.
        bool ouvert;
        bool enPause;
        double prochaineEmissionS;
        double debutDuReleveS;
        int imagesDuReleve;

        // Le t de l'émission de la dernière reprise, jusqu'à son retour par le flux.
        string tDeLaReprise;
        bool dejaConnecte;

        /// <summary>L'horloge du fichier de mesures, en ms.</summary>
        internal static double MaintenantMs => Time.realtimeSinceStartupAsDouble * 1000;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Demarrer()
        {
            var cle = Resources.Load<TextAsset>(RessourceDeLaCle);
            if (cle == null)
                return;
            var objet = new GameObject(nameof(BancDuFlux));
            DontDestroyOnLoad(objet);
            objet.AddComponent<BancDuFlux>().Lancer(cle.text.Trim(), objet.AddComponent<PiloteDuFlux>());
        }

        void Lancer(string cleDEssai, PiloteDuFlux pilote)
        {
            cle = cleDEssai;
            // Les sessions de 60 min se tiennent sans toucher l'écran : sa mise en veille serait une
            // pause, donc une coupure prévue, et fausserait le seuil « Connexion longue ».
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            var nom = "mesures-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", Invariante) + ".txt";
            fichier = new StreamWriter(Path.Combine(Application.persistentDataPath, nom), false, new UTF8Encoding(false))
            {
                AutoFlush = true,
            };
            debutDuReleveS = Time.realtimeSinceStartupAsDouble;
            connexion = new ConnexionMesuree(new ConnexionUnityWebRequest(Version), this);
            var relais = new FauxRelais(Serveur + "jeton", cle, force => Ecrire("jeton", force ? "1" : "0"));
            var flux = new FluxSse(Serveur + "flux", connexion, relais);
            flux.EvenementRecu += evenement => recus.Add((evenement, MaintenantMs));
            flux.Battement += () => Ecrire("battement");
            flux.Ferme += Terminer;
            flux.Morte += () =>
            {
                ouvert = false;
                Ecrire("morte", Nombre(MaintenantMs - connexion.DernierOctetMs));
            };
            pilote.Piloter(flux);
            flux.Ouvrir();
        }

        void Update()
        {
            var maintenantS = Time.realtimeSinceStartupAsDouble;
            imagesDuReleve++;
            if (ouvert && maintenantS >= prochaineEmissionS)
            {
                Emettre();
                prochaineEmissionS = maintenantS + PeriodeDEmissionS;
            }

            var dureeS = maintenantS - debutDuReleveS;
            if (dureeS >= PeriodeDesRelevesS)
            {
                Ecrire("memoire", MemoireOctets().ToString(Invariante));
                Ecrire("images", Nombre(imagesDuReleve / dureeS));
                debutDuReleveS = maintenantS;
                imagesDuReleve = 0;
            }
        }

        // Le premier appel, au démarrage, n'est pas une reprise.
        void OnApplicationPause(bool pause)
        {
            if (pause == enPause)
                return;
            enPause = pause;
            if (pause)
            {
                ouvert = false;
                Ecrire("pause");
                return;
            }

            Ecrire("reprise");
            debutDuReleveS = Time.realtimeSinceStartupAsDouble;
            imagesDuReleve = 0;
            // Avant la première connexion, le flux n'a pas d'id à reprendre : un événement émis
            // là ne lui reviendrait pas, et l'analyse le compterait perdu.
            if (dejaConnecte)
                tDeLaReprise = Emettre();
        }

        /// <summary>Le premier octet d'une réponse 200.</summary>
        internal void Connecter()
        {
            dejaConnecte = true;
            ouvert = true;
            Ecrire("connecte");
        }

        /// <summary>
        /// Écrit les événements reçus pendant un appel de <c>recu</c>, chacun avec sa part de sa
        /// durée.
        /// </summary>
        /// <param name="dureeMs">La durée de l'appel, en ms.</param>
        internal void Repartir(double dureeMs)
        {
            foreach (var (evenement, recuMs) in recus)
            {
                var t = Champ(evenement.Donnees, "t");
                var latence = double.TryParse(t, NumberStyles.Float, Invariante, out var envoyeMs)
                    ? Nombre(recuMs - envoyeMs)
                    : "";
                Ecrire(recuMs, "evenement", evenement.Id, latence, Nombre(dureeMs / recus.Count));
                if (t == tDeLaReprise)
                {
                    Ecrire(recuMs, "rattrape", latence);
                    tDeLaReprise = null;
                }
            }

            recus.Clear();
        }

        internal void Ecrire(string type, params string[] champs) => Ecrire(MaintenantMs, type, champs);

        void Ecrire(double tMs, string type, params string[] champs)
        {
            var ligne = new StringBuilder(Nombre(tMs)).Append(';').Append(type);
            foreach (var champ in champs)
                ligne.Append(';').Append(champ);
            fichier.WriteLine(ligne.ToString());
        }

        void Terminer(long code)
        {
            ouvert = false;
            Ecrire("fin", code.ToString(Invariante));
            if (code == NonAutorise)
                Ecrire("refus401");
        }

        // POST /essai/emettre {"t": <t_ms>}, puis la ligne envoi avec l'id rendu. Rend le t émis.
        string Emettre()
        {
            var t = Math.Round(MaintenantMs).ToString(Invariante);
            var requete = new UnityWebRequest(Serveur + "emettre", UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(@"{""t"": " + t + "}"))
                {
                    contentType = "application/json",
                },
                downloadHandler = new DownloadHandlerBuffer(),
            };
            requete.SetRequestHeader("X-Essai-Cle", cle);
            requete.SendWebRequest().completed += _ =>
            {
                if (requete.result == UnityWebRequest.Result.Success)
                    Ecrire("envoi", Champ(requete.downloadHandler.text, "id"));
                requete.Dispose();
            };
            return t;
        }

        /// <summary>
        /// La valeur d'un champ d'un objet JSON plat, sans ses guillemets ; <c>null</c> s'il manque.
        /// </summary>
        // ponytail: ni imbrication ni échappement, les réponses du serveur d'essai n'en ont pas.
        internal static string Champ(string json, string nom)
        {
            var cleDuChamp = '"' + nom + '"';
            var debut = json.IndexOf(cleDuChamp, StringComparison.Ordinal);
            if (debut < 0)
                return null;
            debut = json.IndexOf(':', debut + cleDuChamp.Length) + 1;
            var fin = json.IndexOfAny(new[] { ',', '}' }, debut);
            return json.Substring(debut, (fin < 0 ? json.Length : fin) - debut).Trim().Trim('"');
        }

        // La mémoire résidente du processus, VmRSS de /proc/self/status : tas géré et allocations
        // natives du transport compris. 0 hors de Linux.
        static long MemoireOctets()
        {
            const string Statut = "/proc/self/status";
            const string Prefixe = "VmRSS:";
            if (!File.Exists(Statut))
                return 0;
            foreach (var ligne in File.ReadLines(Statut))
            {
                if (ligne.StartsWith(Prefixe, StringComparison.Ordinal))
                    return 1024 * long.Parse(ligne.Substring(Prefixe.Length).Trim().Split(' ')[0], Invariante);
            }

            return 0;
        }

        static string Nombre(double valeur) => valeur.ToString("0.###", Invariante);
    }
}
