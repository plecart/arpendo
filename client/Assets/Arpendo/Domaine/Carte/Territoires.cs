using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Domaine.Partie;

namespace Arpendo.Domaine.Carte
{
    /// <summary>
    /// Les tuiles possédées d'une partie et ma couleur (spec UX §3.3). Il en déduit les bords et les tuiles à prendre, et
    /// les rend par paquets ; chaque entrée dit quels paquets elle oblige à reconstruire.
    /// </summary>
    /// <remarks>
    /// <para>Un paquet est la cellule parente de résolution 7 : 343 tuiles au plus, dont les sommets tiennent dans des
    /// indices de 16 bits.</para>
    /// <para>Une capture s'anime, une seule à la fois : d'ici à <see cref="Terminer"/>, la tuile capturée est un paquet de
    /// plus, sous son propre index, seule et telle qu'elle devient, à fondre sur celui qui la garde telle qu'elle était.
    /// Un changement de cette tuile ou d'une voisine, ou une autre capture, la termine d'abord.</para>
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

        // Ce qui se dessine d'une tuile.
        sealed class Aspect
        {
            public bool APrendre;
            public int? ColorId;
            public TraitDeTuile[] Traits;
        }

        readonly Dictionary<ulong, Tuile> tuiles = new Dictionary<ulong, Tuile>();
        readonly Dictionary<ulong, List<Tuile>> paquets = new Dictionary<ulong, List<Tuile>>();
        readonly AretesCommunes<(Tuile Tuile, int Cote)> aretes = new AretesCommunes<(Tuile, int)>();

        // La capture en cours : la tuile, et ce que son paquet en montre encore, null si rien ne la dessinait.
        (Tuile Tuile, Aspect Avant)? capture;

        /// <summary>Mon <c>color_id</c> ; <c>null</c> s'il manque ou n'est pas dans la palette.</summary>
        public int? MaCouleur { get; private set; }

        /// <summary>L'index de la tuile dont la capture est en cours ; <c>null</c> s'il n'y en a pas.</summary>
        public ulong? Capturee => capture?.Tuile.Index;

        /// <summary>Remplace ma couleur et toutes les tuiles : une tuile absente de l'ensemble redevient libre.</summary>
        /// <param name="colorId">Mon <c>color_id</c> ; absent ou hors de la palette, aucune tuile n'est à prendre.</param>
        /// <param name="ensemble">Les tuiles possédées. Une tuile répétée garde son dernier état.</param>
        /// <returns>Les paquets à reconstruire.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Un index n'est pas celui d'une tuile : rien n'a changé.</exception>
        public IReadOnlyCollection<ulong> Remplacer(int? colorId, IEnumerable<EtatDeTuile> ensemble)
        {
            var retirees = tuiles.Values.Where(tuile => tuile.EstPossedee).Select(tuile => EtatDeTuile.Libre(tuile.Index));
            return Appliquer(PaletteDesJoueurs.Reconnaitre(colorId), retirees.Concat(ensemble));
        }

        /// <summary>Change des tuiles, ensemble.</summary>
        /// <param name="changements">L'état que prend chaque tuile. Une tuile répétée garde le dernier.</param>
        /// <returns>Les paquets à reconstruire : ceux des tuiles changées et de leurs voisines connues.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Une tuile possédée n'a pas l'index d'une tuile : rien n'a
        /// changé.</exception>
        public IReadOnlyCollection<ulong> Changer(IEnumerable<EtatDeTuile> changements) => Appliquer(MaCouleur, changements);

        /// <summary>Capture une tuile : elle prend ma couleur, comme par <see cref="Changer"/>, et devient
        /// <see cref="Capturee"/>. Sans effet si elle l'a déjà.</summary>
        /// <param name="tuile">Son index H3.</param>
        /// <returns>Les paquets à reconstruire, dont celui de la tuile seule.</returns>
        /// <exception cref="ArgumentOutOfRangeException">L'index n'est pas celui d'une tuile : rien n'a changé.</exception>
        public IReadOnlyCollection<ulong> Capturer(ulong tuile)
        {
            Connaitre(tuile);
            var avant = AspectDe(tuiles[tuile]);
            var rendus = Changer(new[] { EtatDeTuile.Possedee(tuile, MaCouleur) });
            if (rendus.Count == 0)
                return rendus;
            var paquets = new HashSet<ulong>(rendus) { tuile };
            paquets.UnionWith(Terminer());
            capture = (tuiles[tuile], avant);
            return paquets;
        }

        /// <summary>Termine la capture en cours, s'il y en a une : la tuile n'est plus que ce qu'elle est devenue.</summary>
        /// <returns>Les paquets à reconstruire, dont celui de la tuile seule, désormais vide.</returns>
        public IReadOnlyCollection<ulong> Terminer()
        {
            if (!(Capturee is ulong tuile))
                return Array.Empty<ulong>();
            capture = null;
            return new[] { PaquetDe(tuile), tuile };
        }

        /// <summary>Ce qu'un paquet dessine.</summary>
        /// <param name="paquet">L'index du paquet, tel que rendu par une entrée.</param>
        /// <returns>Le paquet ; sans tuile, s'il n'a rien à dessiner.</returns>
        public PaquetDeTuiles Paquet(ulong paquet)
        {
            var dessinees = Contenu(paquet).Where(tuile => tuile.Aspect != null).ToList();
            if (dessinees.Count == 0)
                return new PaquetDeTuiles(default, Array.Empty<TuileDessinee>());
            var origine = dessinees[0].Tuile.Sommets[0];
            return new PaquetDeTuiles(origine, dessinees.Select(tuile => Dessiner(tuile.Tuile, tuile.Aspect, origine)).ToArray());
        }

        IEnumerable<(Tuile Tuile, Aspect Aspect)> Contenu(ulong paquet)
        {
            if (paquet == Capturee)
                return new[] { (tuiles[paquet], AspectDe(tuiles[paquet])) };
            return paquets.TryGetValue(paquet, out var connues)
                ? connues.Select(tuile => (tuile, tuile.Index == Capturee ? capture?.Avant : AspectDe(tuile)))
                : Enumerable.Empty<(Tuile, Aspect)>();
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
            if (nouvelleCouleur != MaCouleur)
            {
                changees.UnionWith(tuiles.Values.Where(EstAMoi));
                MaCouleur = nouvelleCouleur;
                changees.UnionWith(tuiles.Values.Where(EstAMoi));
            }

            foreach (var voisine in changees.Where(EstAMoi).SelectMany(tuile => GrilleH3.Voisines(tuile.Index)).ToList())
                Connaitre(voisine);
            var redessinees = new HashSet<Tuile>(changees.SelectMany(tuile => tuile.Voisines.Append(tuile)).Where(tuile => tuile != null));
            var rendus = new HashSet<ulong>(redessinees.Select(tuile => PaquetDe(tuile.Index)));
            // Un changement plus loin laisse la capture en cours aller à son terme.
            if (redessinees.Any(tuile => tuile.Index == Capturee))
                rendus.UnionWith(Terminer());
            return rendus;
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

        bool EstAMoi(Tuile tuile) => MaCouleur != null && tuile?.ColorId == MaCouleur;

        // Libre, une tuile est à prendre si elle touche une des miennes ; sinon, rien ne la dessine : null.
        Aspect AspectDe(Tuile tuile) => !tuile.EstPossedee && !tuile.Voisines.Any(EstAMoi) ? null : new Aspect
        {
            APrendre = !tuile.EstPossedee,
            ColorId = tuile.ColorId,
            Traits = tuile.Voisines.Select(voisine => Trait(tuile, voisine)).ToArray(),
        };

        static TuileDessinee Dessiner(Tuile tuile, Aspect aspect, PointMercator origine) => new TuileDessinee(
            tuile.Index,
            aspect.APrendre,
            aspect.ColorId,
            tuile.Sommets.Select(origine.Vers).Select(sommet => ((float)sommet.Est, (float)sommet.Nord)).ToArray(),
            aspect.Traits);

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
