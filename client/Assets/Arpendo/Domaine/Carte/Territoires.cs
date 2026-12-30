using System;
using System.Collections.Generic;
using System.Linq;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// Les tuiles possédées d'une partie et ma couleur (spec UX §3.3). Il en déduit les bords et les tuiles à prendre, et
    /// les rend par paquets ; chaque entrée dit quels paquets elle oblige à reconstruire.
    /// </summary>
    /// <remarks>
    /// Un paquet est la cellule parente de résolution 7 : 343 tuiles au plus, dont les sommets tiennent dans des indices
    /// de 16 bits.
    /// </remarks>
    public sealed class Territoires
    {
        // Une tuile vue au moins une fois : possédée, à prendre, ou redevenue libre. Une tuile inconnue est libre.
        // ponytail: jamais oubliée, son contour non plus ; les oublier si une partie dépasse des dizaines de milliers de tuiles.
        sealed class Tuile
        {
            public Tuile(ulong index, IReadOnlyList<PointDeCarte> contour)
            {
                Index = index;
                Sommets = contour.Select(PointMercator.De).ToArray();
                Voisines = new Tuile[contour.Count];
            }

            public ulong Index { get; }

            public PointMercator[] Sommets { get; }

            // Par côté, du sommet de même rang au suivant ; null si elle est inconnue.
            public Tuile[] Voisines { get; }

            public bool EstPossedee { get; set; }

            public int? ColorId { get; set; }
        }

        readonly Dictionary<ulong, Tuile> tuiles = new Dictionary<ulong, Tuile>();
        readonly Dictionary<ulong, List<Tuile>> paquets = new Dictionary<ulong, List<Tuile>>();
        readonly AretesCommunes<(Tuile Tuile, int Cote)> aretes = new AretesCommunes<(Tuile, int)>();

        // Hors de la palette, elle n'est celle d'aucune tuile.
        int? maCouleur;

        /// <summary>Remplace ma couleur et toutes les tuiles : une tuile absente de l'ensemble redevient libre.</summary>
        /// <param name="colorId">Mon <c>color_id</c> ; absent ou hors de la palette, aucune tuile n'est à prendre.</param>
        /// <param name="ensemble">Les tuiles possédées. Une tuile répétée garde son dernier état.</param>
        /// <returns>Les paquets à reconstruire.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Un index n'est pas celui d'une tuile : rien n'a changé.</exception>
        public IReadOnlyCollection<ulong> Remplacer(int? colorId, IEnumerable<EtatDeTuile> ensemble)
        {
            var retirees = tuiles.Values.Where(tuile => tuile.EstPossedee).Select(tuile => EtatDeTuile.Libre(tuile.Index));
            return Appliquer(colorId, retirees.Concat(ensemble));
        }

        /// <summary>Change des tuiles, ensemble.</summary>
        /// <param name="changements">L'état que prend chaque tuile. Une tuile répétée garde le dernier.</param>
        /// <returns>Les paquets à reconstruire : ceux des tuiles changées et de leurs voisines connues.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Une tuile possédée n'a pas l'index d'une tuile : rien n'a
        /// changé.</exception>
        public IReadOnlyCollection<ulong> Changer(IEnumerable<EtatDeTuile> changements) => Appliquer(maCouleur, changements);

        /// <summary>Ce qu'un paquet dessine.</summary>
        /// <param name="paquet">L'index du paquet, tel que rendu par une entrée.</param>
        /// <returns>Le paquet ; sans tuile, s'il n'a rien à dessiner.</returns>
        public PaquetDeTuiles Paquet(ulong paquet)
        {
            // Libre, une tuile est à prendre si elle touche une des miennes ; sinon, rien ne la dessine.
            var dessinees = paquets.TryGetValue(paquet, out var connues)
                ? connues.Where(tuile => tuile.EstPossedee || tuile.Voisines.Any(EstAMoi)).ToList()
                : new List<Tuile>();
            if (dessinees.Count == 0)
                return new PaquetDeTuiles(default, Array.Empty<TuileDessinee>());
            var origine = dessinees[0].Sommets[0];
            return new PaquetDeTuiles(origine.EnDegres(), dessinees.Select(tuile => Dessiner(tuile, origine)).ToArray());
        }

        IReadOnlyCollection<ulong> Appliquer(int? nouvelleCouleur, IEnumerable<EtatDeTuile> etats)
        {
            var derniers = new Dictionary<ulong, EtatDeTuile>();
            foreach (var etat in etats)
                derniers[etat.Tuile] = etat;
            // Un index invalide lève ici, avant tout changement.
            foreach (var etat in derniers.Values.Where(etat => etat.EstPossedee))
                Connaitre(etat.Tuile);

            var changees = new HashSet<Tuile>(derniers.Values.Select(Poser).Where(tuile => tuile != null));
            if (nouvelleCouleur != maCouleur)
            {
                changees.UnionWith(tuiles.Values.Where(EstAMoi));
                maCouleur = nouvelleCouleur;
                changees.UnionWith(tuiles.Values.Where(EstAMoi));
            }

            foreach (var voisine in changees.Where(EstAMoi).SelectMany(tuile => GrilleH3.Voisines(tuile.Index)).ToList())
                Connaitre(voisine);
            return new HashSet<ulong>(changees.SelectMany(tuile => tuile.Voisines.Append(tuile))
                .Where(tuile => tuile != null).Select(tuile => PaquetDe(tuile.Index)));
        }

        // La tuile, si cet état la change ; sinon null.
        Tuile Poser(EtatDeTuile etat)
        {
            if (!tuiles.TryGetValue(etat.Tuile, out var tuile) || (tuile.EstPossedee, tuile.ColorId) == (etat.EstPossedee, etat.ColorId))
                return null;
            (tuile.EstPossedee, tuile.ColorId) = (etat.EstPossedee, etat.ColorId);
            return tuile;
        }

        // Entre une tuile, avec son contour, et la lie à ses voisines déjà connues.
        void Connaitre(ulong index)
        {
            if (tuiles.ContainsKey(index))
                return;
            var contour = GrilleH3.Contour(index);
            var tuile = new Tuile(index, contour);
            for (var cote = 0; cote < contour.Count; cote++)
            {
                if (aretes.Apparier(contour[cote], contour[(cote + 1) % contour.Count], (tuile, cote), out var autre))
                    (tuile.Voisines[cote], autre.Tuile.Voisines[autre.Cote]) = (autre.Tuile, tuile);
            }

            tuiles.Add(index, tuile);
            if (!paquets.TryGetValue(PaquetDe(index), out var paquet))
                paquets.Add(PaquetDe(index), paquet = new List<Tuile>());
            paquet.Add(tuile);
        }

        bool EstAMoi(Tuile tuile) => maCouleur != null && tuile?.ColorId == maCouleur;

        static TuileDessinee Dessiner(Tuile tuile, PointMercator origine) => new TuileDessinee(
            tuile.Index,
            !tuile.EstPossedee,
            tuile.ColorId,
            tuile.Sommets.Select(origine.Vers).Select(sommet => ((float)sommet.Est, (float)sommet.Nord)).ToArray(),
            tuile.Voisines.Select(voisine => Trait(tuile, voisine)).ToArray());

        static TraitDeTuile Trait(Tuile tuile, Tuile voisine)
        {
            var voisinePossedee = voisine?.EstPossedee == true;
            if (!tuile.EstPossedee)
                return voisinePossedee ? TraitDeTuile.Rien : TraitDeTuile.Tirete;
            return voisinePossedee && voisine.ColorId == tuile.ColorId ? TraitDeTuile.Interne : TraitDeTuile.Bord;
        }

        // Les bits d'un index H3 : la résolution aux bits 52 à 55, puis un chiffre de 3 bits par résolution, celui de la
        // 15 en dernier ; un chiffre au-delà de la résolution vaut 7.
        static ulong PaquetDe(ulong tuile)
        {
            const int BitsDeLaResolution = 52;
            const int Resolution = 7;
            const int ChiffresEffaces = 3 * (15 - Resolution);
            return (tuile & ~(0xFUL << BitsDeLaResolution)) | ((ulong)Resolution << BitsDeLaResolution) | ((1UL << ChiffresEffaces) - 1);
        }
    }
}
