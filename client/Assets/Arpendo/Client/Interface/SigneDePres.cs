using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le signe vu de tout près (spec UX §4, « La place du signe ») : son hexagone porte le titre, son anneau tramé
    /// et son œuf séparent les zones de la page. Fait pour le pseudo, l'Accueil et la couleur, à la même place sur les
    /// trois. Un décor, bord à bord, pour le toucher comme pour le lecteur d'écran.
    /// </summary>
    /// <remarks>
    /// Il descend de ce qu'il lui manque pour porter la plus haute des têtes de ces trois pages, mesurées sur
    /// leurs textes, dans la zone sûre : sa place ne dépend donc pas de la page affichée. À 100 %, sous
    /// une barre d'état ordinaire, elles tiennent, et rien ne descend. Ce qui est sous lui le suit (<see cref="PoserDessous"/>).
    /// </remarks>
    public sealed class SigneDePres : VisualElement
    {
        // Les repères de la spec UX §4, en parts de l'écran : une unité du tracé, et le centre de l'hexagone.
        const float Unite = 0.022f, CentreEnLargeur = 0.42f, CentreEnHauteur = -0.12f;

        // Le vide entre les lettres et le bord de l'hexagone : celui du dessin validé
        // (documents/audit-visuel/directions/g/etats/pages.css, --descente).
        const float Ecart = 8f;

        static readonly CustomStyleProperty<Color> Fond = new CustomStyleProperty<Color>("--signe-fond");
        static readonly CustomStyleProperty<Color> Bande = new CustomStyleProperty<Color>("--signe-bande");
        static readonly CustomStyleProperty<Color> Plein = new CustomStyleProperty<Color>("--signe-plein");

        readonly Bloc _carre = new Bloc("signe-de-pres__carre", new Forme("signe-de-pres__trame"));
        readonly Bloc _tetes;
        readonly List<(VisualElement Element, float Part)> _dessous = new List<(VisualElement, float)>();
        (Color Fond, Color Bande, Color Plein) _teintes;

        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        public SigneDePres(IReadOnlyDictionary<string, string> textes)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("calque");
            _carre.generateVisualContent += Dessiner;
            _carre.RegisterCallback<CustomStyleResolvedEvent>(resolu => Teinter(resolu.customStyle));
            Add(_carre);

            _tetes = new Bloc("signe-de-pres__tetes", TeteDeLaMarque(textes), new Bloc("tete", new Texte(Texte.Titre, textes["pseudoTitre"])), new Bloc("tete", new Texte(Texte.Titre, textes["couleurTitre"])));
            var zone = new ZoneSure();
            zone.Add(_tetes);
            Add(zone);
            foreach (var element in _tetes.Query<Texte>().ToList().Concat(new VisualElement[] { this, _tetes }))
                element.RegisterCallback<GeometryChangedEvent>(_ => Placer());
        }

        /// <summary>La tête de l'Accueil : le nom, puis l'accroche.</summary>
        public static VisualElement TeteDeLaMarque(IReadOnlyDictionary<string, string> textes)
        {
            var tete = new Bloc("tete", new Texte(Texte.Nom, textes["marqueNom"]), new Texte(Texte.Corps, textes["marqueAccroche"]));
            tete.AddToClassList("tete--marque");
            return tete;
        }

        /// <summary>Pose un dessin dans le carré du signe, sur son œuf et sous sa trame ; il le remplit.</summary>
        public void PoserDansLOeuf(VisualElement dessin) => _carre.Insert(0, dessin);

        /// <summary>
        /// Garde le haut d'un élément, posé au haut de la page, à une part de la hauteur de l'écran, plus la descente
        /// du signe : sa marge du haut.
        /// </summary>
        /// <param name="element">Un élément d'une page que le signe remplit.</param>
        /// <param name="part">La part de la hauteur : le repère de la spec UX §4.</param>
        public void PoserDessous(VisualElement element, float part)
        {
            _dessous.Add((element, part));
            Placer();
        }

        void Placer()
        {
            var ecran = layout.size;
            // Jamais mis en page, il n'a rien à mesurer.
            if (!(ecran.y > 0f))
                return;
            var unite = Unite * ecran.y;
            var centre = new Vector2(CentreEnLargeur * ecran.x, CentreEnHauteur * ecran.y);
            var descente = Descente(centre, unite);
            var carre = Signe.Carre(centre + descente * Vector2.up, Signe.Cote * unite);
            (_carre.style.left, _carre.style.top, _carre.style.width, _carre.style.height) = (carre.x, carre.y, carre.width, carre.height);
            foreach (var (element, part) in _dessous)
                element.style.marginTop = part * ecran.y + descente;
        }

        // Ce qui manque à l'hexagone pour porter chaque ligne des trois têtes. Il se rétrécit vers sa pointe : c'est
        // le coin bas d'une ligne, à gauche ou à droite, qui en sort le premier.
        // ponytail: ses deux côtés verticaux ne comptent pas ; un texte à space-5 du bord ne les atteint que sur un écran
        // moins haut que deux fois sa largeur environ. À compter le jour où un tel écran se vise.
        float Descente(Vector2 centre, float unite)
        {
            var (coin, pointe) = (Signe.Hexagone[2] - Signe.Centre, Signe.Hexagone[3] - Signe.Centre);
            var pente = (pointe.y - coin.y) / coin.x;
            float Manque(Vector2 place) => place.y + Ecart + Mathf.Abs(place.x - centre.x) * pente - (centre.y + pointe.y * unite);

            return _tetes.Query<Texte>().ToList().SelectMany(CoinsBas).Select(Manque).Append(0f).Max();
        }

        // Dans ce signe, les deux coins bas de chaque ligne d'un texte.
        IEnumerable<Vector2> CoinsBas(Texte texte) => texte.Lignes()
            .SelectMany(ligne => new[] { new Vector2(0f, ligne.Bas), new Vector2(ligne.Largeur, ligne.Bas) })
            .Select(place => this.WorldToLocal(texte.LocalToWorld(place)));

        void Teinter(ICustomStyle style)
        {
            style.TryGetValue(Fond, out var fond);
            style.TryGetValue(Bande, out var bande);
            style.TryGetValue(Plein, out var plein);
            if ((fond, bande, plein).Equals(_teintes))
                return;
            _teintes = (fond, bande, plein);
            _carre.MarkDirtyRepaint();
        }

        void Dessiner(MeshGenerationContext contexte)
        {
            var unite = _carre.contentRect.width / Signe.Cote;
            if (!(unite > 0f))
                return;
            var crayon = contexte.painter2D;
            (crayon.lineWidth, crayon.lineJoin) = (Signe.Trait * unite, LineJoin.Round);
            (crayon.fillColor, crayon.strokeColor) = (_teintes.Fond, _teintes.Bande);
            crayon.TracerLeContour(Signe.DansLeCarre(Signe.Oeuf, unite));
            crayon.Fill();
            crayon.Stroke();
            crayon.fillColor = _teintes.Plein;
            crayon.TracerLeContour(Signe.DansLeCarre(Signe.Hexagone, unite));
            crayon.Fill();
        }
    }
}
