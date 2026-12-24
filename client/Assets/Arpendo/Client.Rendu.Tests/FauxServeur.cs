using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Arpendo.Client.Rendu.Tests
{
    /// <summary>
    /// Un serveur TCP sur la boucle locale, d'une seule connexion : il lit la requête, le corps
    /// que dit <c>Content-Length</c> compris, puis écrit la réponse donnée et ferme ; sans réponse, il
    /// garde la connexion ouverte jusqu'à sa fin. Ses attentes ne reviennent pas sur le fil d'Unity.
    /// </summary>
    public sealed class FauxServeur : IDisposable
    {
        readonly TcpListener ecoute = new TcpListener(IPAddress.Loopback, 0);
        TcpClient connexion;

        public FauxServeur(string reponse = null)
        {
            ecoute.Start();
            Requete = Servir(reponse);
        }

        public string Url => "http://127.0.0.1:" + ((IPEndPoint)ecoute.LocalEndpoint).Port + "/version";

        /// <summary>La requête reçue, en-têtes et corps compris, une fois la réponse écrite.</summary>
        public Task<string> Requete { get; }

        // null si le serveur est fermé avant la fin de la requête : une tentative qui ne l'a
        // jamais jointe, ou qui l'a quitté en route.
        async Task<string> Servir(string reponse)
        {
            try
            {
                return await Repondre(reponse).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is ObjectDisposedException || exception is SocketException || exception is IOException)
            {
                return null;
            }
        }

        async Task<string> Repondre(string reponse)
        {
            connexion = await ecoute.AcceptTcpClientAsync().ConfigureAwait(false);
            var flux = connexion.GetStream();
            var requete = new StringBuilder();
            var tampon = new byte[1024];
            int lus;
            while (!Complete(requete.ToString()) && (lus = await flux.ReadAsync(tampon, 0, tampon.Length).ConfigureAwait(false)) > 0)
                requete.Append(Encoding.ASCII.GetString(tampon, 0, lus));
            if (reponse != null)
            {
                var octets = Encoding.UTF8.GetBytes(reponse);
                await flux.WriteAsync(octets, 0, octets.Length).ConfigureAwait(false);
                connexion.Close();
            }
            return requete.ToString();
        }

        static bool Complete(string requete)
        {
            var finDesEnTetes = requete.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            if (finDesEnTetes < 0)
                return false;
            var longueur = Regex.Match(requete, @"^Content-Length: *(\d+)", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            return !longueur.Success || requete.Length - (finDesEnTetes + 4) >= int.Parse(longueur.Groups[1].Value);
        }

        public void Dispose()
        {
            connexion?.Close();
            ecoute.Stop();
        }
    }
}
