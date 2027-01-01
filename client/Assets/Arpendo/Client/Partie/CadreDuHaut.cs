using System;
using System.Collections.Generic;
using System.Linq;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Partie;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace Arpendo.Client.Partie
{
    /// <summary>
    /// Le haut du cadre de l'écran Jeu (spec UX §7.1) : sous une ligne qui contient la barre d'état, la couleur et le
    /// score du joueur à gauche, le temps restant à droite, chacun à la largeur de son contenu, la carte entre eux. Il
    /// se touche au travers. Sa hauteur est celle qu'il occupe en haut de l'écran.
    /// </summary>
    /// <remarks>
    /// Les deux parties s'empilent à gauche quand, à leurs valeurs les plus larges, elles ne laisseraient plus
    /// <see cref="CarteEntreLesParties"/> dp de carte entre elles : ni un score qui grandit, ni le format du temps, ne
    /// changent donc la disposition en cours de partie.
    /// </remarks>
    public sealed class CadreDuHaut : VisualElement
    {
        // En dp (spec UX §7.1).
        const float LigneAuMoins = 28f, CarteEntreLesParties = 24f;

        // Le temps se relit au moins une fois par minute : le joueur peut changer l'heure de son téléphone.
        static readonly TimeSpan RelectureAuPlusTard = TimeSpan.FromMinutes(1);

        readonly IReadOnlyDictionary<string, string> _textes;
        readonly Func<DateTimeOffset> _maintenant;
        readonly SurfaceHexagonale _hexagone = new SurfaceHexagonale("cadre__hexagone");
        readonly Texte _tuiles = new Texte(Texte.Titre);
        readonly Texte _points = new Texte(Texte.Etiquette);
        readonly Texte _tempsRestant = new Texte(Texte.Minuteur);
        readonly VisualElement _nombres;
        readonly VisualElement _partieDuScore;
        readonly VisualElement _partieDuTemps;
        readonly ContourDuCadre _contour;

        PartieActive _partie;
        ScoreAffiche _score;
        TempsRestant _temps;
        IVisualElementScheduledItem _relecture;
        bool _empile;

        /// <summary>Le cadre d'une partie que <see cref="Afficher"/> donnera, sans score reçu.</summary>
        /// <param name="textes">La table des textes (<see cref="Domaine.Interface.Textes"/>).</param>
        /// <param name="maintenant">L'heure du téléphone ; par défaut, la sienne.</param>
        public CadreDuHaut(IReadOnlyDictionary<string, string> textes, Func<DateTimeOffset> maintenant = null)
        {
            (_textes, _maintenant) = (textes, maintenant ?? (() => DateTimeOffset.UtcNow));
            pickingMode = PickingMode.Ignore;
            AddToClassList("cadre-du-haut");
            _tuiles.AddToClassList("cadre__valeur");
            _points.AddToClassList("cadre__sourdine");
            _tempsRestant.AddToClassList("cadre__valeur");
            var horloge = new Icone();
            horloge.Montrer(Icone.Horloge, "cadre__sourdine");

            _nombres = new Bloc("cadre__nombres", _tuiles, _points);
            _partieDuScore = new Bloc("cadre__partie", _hexagone, _nombres);
            _partieDuTemps = new Bloc("cadre__partie", horloge, _tempsRestant);
            _partieDuScore.AddToClassList("cadre__partie--score");
            _partieDuTemps.AddToClassList("cadre__partie--temps");
            _contour = new ContourDuCadre(Coins);
            Add(_contour);
            Add(_partieDuScore);
            Add(_partieDuTemps);

            Score = null;
            foreach (var element in new[] { this, _partieDuScore, _partieDuTemps, _tuiles, _points, _tempsRestant })
                element.RegisterCallback<GeometryChangedEvent>(_ => Disposer());
            // Le retour au premier plan est une relecture du système.
            Systeme.Suivre(this, () =>
            {
                LireLeTemps();
                Disposer();
            });
        }

        event Action LectureChangee;

        /// <summary>Le score reçu, ou <c>null</c> : un score pas encore reçu ne s'affiche jamais 0.</summary>
        public Score Score
        {
            set
            {
                _score = ScoreAffiche.Lire(_textes, value);
                (_tuiles.text, _points.text) = (_score.Tuiles, _score.Points);
                LectureChangee?.Invoke();
            }
        }

        /// <summary>Montre la couleur du joueur et le temps qui reste à sa partie.</summary>
        public void Afficher(PartieActive partie)
        {
            _partie = partie;
            _hexagone.Fond = PaletteDesJoueurs.Contient(partie.ColorId) ? CouleurDuJoueur.Lire(partie.ColorId) : (Color?)null;
            LireLeTemps();
        }

        /// <summary>Ajoute à la hiérarchie d'accessibilité un nœud pour le score et un pour le temps, qui se lisent en
        /// toutes lettres et ne s'annoncent pas quand ils changent.</summary>
        public void AjouterA(AccessibilityHierarchy hierarchie)
        {
            Ajouter(_partieDuScore, () => _score.Lecture);
            Ajouter(_partieDuTemps, () => _temps?.Lecture ?? "");

            void Ajouter(VisualElement partie, Func<string> lecture)
            {
                var noeud = Accessibilite.Ajouter(hierarchie, partie, AccessibilityRole.StaticText, lecture);
                LectureChangee += () => noeud.label = lecture();
            }
        }

        // Le texte ne change qu'à l'instant que donne TempsRestant : le reposer pareil ne réveille pas le rendu.
        void LireLeTemps()
        {
            if (_partie == null)
                return;
            var maintenant = _maintenant();
            _temps = TempsRestant.Lire(_textes, _partie.EndsAt, maintenant);
            _tempsRestant.text = _temps.Texte;
            _tempsRestant.EnableInClassList("cadre__valeur--bientot-finie", _temps.SousDixMinutes);
            LectureChangee?.Invoke();

            var attente = _temps.ProchainChangement - maintenant;
            var prochaine = attente < RelectureAuPlusTard ? attente.Value : RelectureAuPlusTard;
            _relecture?.Pause();
            _relecture = schedule.Execute(LireLeTemps).StartingIn((long)Math.Ceiling(prochaine.TotalMilliseconds));
        }

        void Disposer()
        {
            var pixelsParUnite = Ecran.PixelsParUnite(this);
            // Une partie jamais mise en page n'a rien à mesurer : sa mise en page rappellera.
            if (pixelsParUnite <= 0f || !(_nombres.layout.width > 0f) || !(_tempsRestant.layout.width > 0f))
                return;
            var systeme = Systeme.Courant;
            style.paddingTop = Mathf.Max(LigneAuMoins, (systeme.TailleDeLEcran.y - systeme.ZoneSure.yMax) / pixelsParUnite);

            var large = ScoreAffiche.Lire(_textes, Score.LePlusLarge);
            var duScore = Mathf.Max(LaPlusLarge(_tuiles, large.Tuiles), LaPlusLarge(_points, large.Points));
            var duTemps = LaPlusLarge(_tempsRestant, TempsRestant.LesPlusLarges(_textes).ToArray());
            // Autour de son contenu, la largeur d'une partie ne dépend ni de la valeur ni de la disposition.
            var parties = _partieDuScore.layout.width - _nombres.layout.width + duScore + _partieDuTemps.layout.width - _tempsRestant.layout.width + duTemps;
            _empile = layout.width - parties < CarteEntreLesParties;
            EnableInClassList("cadre-du-haut--empile", _empile);
            // Empilés, l'hexagone reste en face du nombre de tuiles. Sa hauteur mise en page ne servirait pas : arrondie au
            // pixel selon sa place, elle changerait avec celle qu'elle donne.
            _hexagone.style.top = _empile ? (_tuiles.HauteurDeLigne - _hexagone.layout.width * Hexagone.Hauteur) / 2f : 0f;
            _contour.MarkDirtyRepaint();
        }

        static float LaPlusLarge(Texte texte, params string[] valeurs) => valeurs.Append(texte.text).Max(texte.LargeurDe);

        // De gauche à droite, le cadre au-dessus.
        Vector2[] Coins(Vector2 taille)
        {
            var (ligne, bas) = (resolvedStyle.paddingTop, taille.y);
            if (_empile)
            {
                var fin = Mathf.Max(_partieDuScore.layout.xMax, _partieDuTemps.layout.xMax);
                return new[] { new Vector2(0f, bas), new Vector2(fin, bas), new Vector2(fin, ligne), new Vector2(taille.x, ligne) };
            }
            var (finDuScore, debutDuTemps) = (_partieDuScore.layout.xMax, _partieDuTemps.layout.xMin);
            return new[]
            {
                new Vector2(0f, bas), new Vector2(finDuScore, bas), new Vector2(finDuScore, ligne),
                new Vector2(debutDuTemps, ligne), new Vector2(debutDuTemps, bas), new Vector2(taille.x, bas),
            };
        }
    }
}
