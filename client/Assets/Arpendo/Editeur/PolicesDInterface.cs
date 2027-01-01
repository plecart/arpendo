using System;
using Arpendo.Client.Interface;
using Arpendo.Domaine.Partie;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using Object = UnityEngine.Object;

namespace Arpendo.Editeur
{
    /// <summary>
    /// Produit les <see cref="FontAsset"/> de l'interface, à côté de leur police
    /// (<c>Client/Interface/Polices/</c>) : un par police, qui porte son atlas, et ses variantes, qui n'en
    /// changent que l'interligne. Ils sont la conséquence de ce script, jamais écrits à la main : ils se
    /// changent ici, puis se rejouent.
    /// </summary>
    /// <remarks>
    /// <para>Statiques : l'atlas est dessiné ici, une fois. Un <see cref="FontAsset"/> dynamique se
    /// remplit dans l'asset du projet, que le premier enregistrement de l'éditeur réécrit alors avec
    /// son atlas (mesuré le 22 décembre 2026, 6000.3.30f1). Un caractère hors de l'atlas se dessine
    /// dans une police du système.</para>
    /// <para>USS n'a pas d'interligne : celui de la spec UX §1.2 est écrit dans les métriques, en part de la
    /// taille. Les deux paliers d'un jeton partagent un <see cref="FontAsset"/> quand un même rapport rend la
    /// hauteur de ligne de chacun, à 100 % et à 200 %, une fois arrondie.</para>
    /// </remarks>
    public static class PolicesDInterface
    {
        /// <summary>Le dossier des polices et de leurs <see cref="FontAsset"/>.</summary>
        public const string Dossier = "Assets/Arpendo/Client/Interface/Polices/";

        const int CorpsDEchantillonnage = 64;
        const int MargeDeGlyphe = 6;

        // Le français complet (spec UX §1.2) : capitales accentuées, ligatures, guillemets, espace
        // insécable ; et le « © » de l'attribution Mapbox (§7.0).
        const string Francais =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "ÀÂÄÆÇÈÉÊËÎÏÔŒÙÛÜŸàâäæçèéêëîïôœùûüÿ" +
            "°·×€«»“”‘’…–—©\u00A0";

        /// <summary>
        /// Chaque police ; son interligne en em, celui du jeton de la spec UX §1.2 qu'elle sert d'abord ; ce
        /// que son atlas porte, et la taille de cet atlas.
        /// </summary>
        public static readonly (string Police, float Interligne, string Caracteres, int Largeur, int Hauteur)[] Polices =
        {
            ("Lato-Regular", 24f / 17f, Francais, 512, 1024), // type-body, 17 / 24 et 19 / 27
            ("Lato-Bold", 24f / 17f, Francais, 512, 1024), // type-body
            ("Roboto-Medium", 24f / 17f, Francais, 512, 1024), // le bouton Google, à la taille de type-body, et le logotype
            ("RobotoMono-Medium", 30f / 24f, CodeDePartie.Alphabet, 512, 256), // type-mono (§1.7)
            ("Phosphor", 1f, Icone.Glyphes, 512, 256), // un dessin de 24 dp dans un carré de 24 dp (§1.8)
        };

        /// <summary>
        /// Les autres interlignes d'une police : sa police, le jeton qu'il sert, qui nomme le fichier
        /// (<c>Lato-Bold-headline.asset</c>), et l'interligne en em.
        /// </summary>
        public static readonly (string Police, string Jeton, float Interligne)[] Variantes =
        {
            ("Lato-Regular", "label", 18f / 14f),
            ("Lato-Regular", "label-grand", 20f / 16f),
            ("Lato-Regular", "caption", 17f / 13f), // 12 / 16 et 13 / 17
            ("Lato-Bold", "headline", 25f / 21f), // 21 / 25 et 24 / 29
            ("Lato-Bold", "display", 29f / 25f),
            ("Lato-Bold", "display-grand", 34f / 30f),
            ("Lato-Bold", "number", 29f / 26f), // 23 / 26 et 26 / 29
            ("Lato-Bold", "timer", 23f / 19f),
            ("Lato-Bold", "timer-grand", 27f / 23f),
            // La spec n'en dit pas l'interligne : celui du dessin validé (documents/audit-visuel/directions/g/style.css).
            ("Lato-Bold", "hero", 1.05f), // le pseudo saisi (§4.1), .grand-nom
            ("Roboto-Medium", "nom", 1.1f), // le nom en tête de l'Accueil (§5), .marque
        };

        /// <summary>
        /// Écrit les <see cref="FontAsset"/>, créés s'ils manquent ; un passage de plus garde leur GUID
        /// et l'identité de leurs sous-assets. Point d'entrée du mode batch :
        /// <c>-executeMethod Arpendo.Editeur.PolicesDInterface.Produire</c>.
        /// </summary>
        /// <exception cref="InvalidOperationException">Une police est introuvable, ou l'un de ses
        /// caractères n'entre pas dans l'atlas.</exception>
        public static void Produire()
        {
            foreach (var (police, interligne, caracteres, largeur, hauteur) in Polices)
                Ecrire(Dossier + police + ".asset", Fabriquer(police, interligne, caracteres, largeur, hauteur));
            foreach (var (police, jeton, interligne) in Variantes)
                EcrireLaVariante(police, $"{police}-{jeton}", interligne);
            DonnerSonGras("Lato-Regular", "Lato-Bold");
        }

        // Un <b> dans un texte en type-body se dessine dans la vraie graisse, sans quoi TextCore épaissit la maigre.
        static void DonnerSonGras(string police, string gras)
        {
            var asset = AssetDatabase.LoadAssetAtPath<FontAsset>(Dossier + police + ".asset");
            asset.fontWeightTable[(int)TextFontWeight.Bold / 100].regularTypeface = AssetDatabase.LoadAssetAtPath<FontAsset>(Dossier + gras + ".asset");
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        static FontAsset Fabriquer(string police, float interligne, string caracteres, int largeur, int hauteur)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(Dossier + police + ".ttf")
                ?? throw new InvalidOperationException(Dossier + police + ".ttf est introuvable.");
            var asset = FontAsset.CreateFontAsset(source, CorpsDEchantillonnage, MargeDeGlyphe, GlyphRenderMode.SDF32, largeur, hauteur, enableMultiAtlasSupport: false);
            // Sans le crénage : les 9 742 paires de Roboto auraient porté chaque asset à 5 Mio, au-delà de la garde de taille.
            if (!asset.TryAddCharacters(caracteres, out var absents))
                throw new InvalidOperationException($"{police} : « {absents} » n'entre pas dans l'atlas.");
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            asset.name = police;
            asset.atlasTexture.name = police + " Atlas";
            asset.material.name = police + " Material";
            asset.faceInfo = AvecLInterligne(asset.faceInfo, interligne);
            return asset;
        }

        // UI Toolkit arrondit la hauteur d'un texte au pixel supérieur, après y avoir ajouté un centième
        // (TextGenerator, TextUtilities, 6000.3) : un millième de moins, et 24 dp n'en deviennent pas 25.
        const float SousLArrondi = 0.999f;

        // L'écart à l'interligne se partage au-dessus et au-dessous de la ligne : une ligne seule a
        // déjà toute sa hauteur, et le texte y reste centré.
        static FaceInfo AvecLInterligne(FaceInfo metriques, float interligne)
        {
            var hauteur = interligne * metriques.pointSize * SousLArrondi;
            var ecart = hauteur - (metriques.ascentLine - metriques.descentLine);
            metriques.ascentLine += ecart / 2f;
            metriques.descentLine -= ecart / 2f;
            metriques.lineHeight = hauteur;
            return metriques;
        }

        static void Ecrire(string chemin, FontAsset neuf)
        {
            var existant = AssetDatabase.LoadAssetAtPath<FontAsset>(chemin);
            if (existant == null)
            {
                AssetDatabase.CreateAsset(neuf, chemin);
                AssetDatabase.AddObjectToAsset(neuf.atlasTexture, neuf);
                AssetDatabase.AddObjectToAsset(neuf.material, neuf);
                AssetDatabase.SaveAssetIfDirty(neuf);
                return;
            }

            var (atlas, materiau) = (existant.atlasTexture, existant.material);
            EditorUtility.CopySerialized(neuf.atlasTexture, atlas);
            EditorUtility.CopySerialized(neuf.material, materiau);
            materiau.mainTexture = atlas;
            EditorUtility.CopySerialized(neuf, existant);
            existant.atlasTextures = new[] { atlas };
            existant.material = materiau;
            EditorUtility.SetDirty(existant);
            AssetDatabase.SaveAssetIfDirty(existant);
        }

        // Une copie des tables de la police, sur son atlas et son matériau à elle : ni l'un ni l'autre n'est copié.
        static void EcrireLaVariante(string police, string nom, float interligne)
        {
            var principal = AssetDatabase.LoadAssetAtPath<FontAsset>(Dossier + police + ".asset");
            var variante = Object.Instantiate(principal);
            variante.name = nom;
            variante.faceInfo = AvecLInterligne(principal.faceInfo, interligne);
            (variante.atlasTextures, variante.material) = (principal.atlasTextures, principal.material);

            var chemin = Dossier + nom + ".asset";
            var existante = AssetDatabase.LoadAssetAtPath<FontAsset>(chemin);
            if (existante == null)
            {
                AssetDatabase.CreateAsset(variante, chemin);
                return;
            }
            EditorUtility.CopySerialized(variante, existante);
            EditorUtility.SetDirty(existante);
            AssetDatabase.SaveAssetIfDirty(existante);
        }
    }
}
