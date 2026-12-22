using UnityEngine.UIElements;

namespace Arpendo.Client.Interface
{
    /// <summary>
    /// Un élément de mise en page : sa classe, que sa feuille de style attend, et son contenu. Il ne capte
    /// aucun toucher par lui-même.
    /// </summary>
    sealed class Bloc : VisualElement
    {
        /// <param name="classe">La classe USS.</param>
        /// <param name="contenu">Les éléments qu'il porte, dans l'ordre.</param>
        public Bloc(string classe, params VisualElement[] contenu)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList(classe);
            foreach (var element in contenu)
                Add(element);
        }
    }
}
