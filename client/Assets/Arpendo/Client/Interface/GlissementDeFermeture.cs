using System;
using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Le glissement vers le bas de la poignée d'une feuille : le panneau suit le doigt, puis revient à sa
    /// place, sur sa transition. Assez long ou assez vif, il demande la fermeture. Un geste repris par le
    /// système ne demande rien.
    /// </summary>
    sealed class GlissementDeFermeture
    {
        // La spec UX §2.5 ne fixe pas ce seuil : un tiers de la hauteur, ou un geste vif, en dp et en
        // dp par milliseconde sur tout le geste, au-delà d'un tremblement du doigt.
        const float PartDeLaHauteur = 1f / 3f;
        const float DistanceVive = 24f;
        const float VitesseVive = 0.5f;

        const string ClasseTire = "feuille__panneau--tire";

        readonly VisualElement _prise;
        readonly VisualElement _panneau;
        readonly Func<bool> _permis;
        readonly Action _demander;
        int _doigt = PointerId.invalidPointerId;
        float _depart;
        long _debutMs;

        /// <param name="prise">Où le geste commence, dans le panneau.</param>
        /// <param name="panneau">Ce qui suit le doigt.</param>
        /// <param name="permis">Vrai si le geste peut commencer.</param>
        /// <param name="demander">Le glissement ferme.</param>
        public GlissementDeFermeture(VisualElement prise, VisualElement panneau, Func<bool> permis, Action demander)
        {
            (_prise, _panneau, _permis, _demander) = (prise, panneau, permis, demander);
            prise.RegisterCallback<PointerDownEvent>(Prendre);
            prise.RegisterCallback<PointerMoveEvent>(Suivre);
            prise.RegisterCallback<PointerUpEvent>(Relacher);
            // Le système qui reprend le geste (PointerCancelEvent) reprend aussi la capture.
            prise.RegisterCallback<PointerCaptureOutEvent>(_ => Finir());
        }

        static bool Ferme(float distance, float hauteur, long dureeMs) =>
            distance >= hauteur * PartDeLaHauteur || (distance >= DistanceVive && distance >= dureeMs * VitesseVive);

        void Prendre(PointerDownEvent appui)
        {
            if (_doigt != PointerId.invalidPointerId || !_permis())
                return;
            // La place au panneau, et non à la prise, qui bouge avec le doigt.
            (_doigt, _depart, _debutMs) = (appui.pointerId, appui.position.y, appui.timestamp);
            _panneau.AddToClassList(ClasseTire);
            _prise.CapturePointer(_doigt);
        }

        void Suivre(PointerMoveEvent geste)
        {
            if (geste.pointerId == _doigt)
                _panneau.style.translate = new Translate(0f, Distance(geste));
        }

        void Relacher(PointerUpEvent geste)
        {
            if (geste.pointerId != _doigt)
                return;
            var ferme = Ferme(Distance(geste), _panneau.layout.height, geste.timestamp - _debutMs);
            Finir();
            if (ferme)
                _demander();
        }

        float Distance(IPointerEvent geste) => Math.Max(0f, geste.position.y - _depart);

        /// <summary>
        /// Lâche le doigt et rend sa place au panneau, sans rien demander ; sans effet hors d'un geste. À appeler
        /// avant de retirer la prise de son panneau : la capture s'y perd sans que le geste l'apprenne.
        /// </summary>
        public void Finir()
        {
            if (_doigt == PointerId.invalidPointerId)
                return;
            var doigt = _doigt;
            _doigt = PointerId.invalidPointerId;
            _prise.ReleasePointer(doigt);
            _panneau.RemoveFromClassList(ClasseTire);
            _panneau.style.translate = StyleKeyword.Null;
        }
    }
}
