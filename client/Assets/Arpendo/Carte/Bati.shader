// Le bâti de la carte : un toit et des murs unis, sans éclairage (spec UX §3.2).
Shader "Arpendo/Bati"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Sommet
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Leur rang dans SurfaceDuFond.
            #define TOIT_LIBRE 2
            #define MUR 3

            // Les couleurs du mode, au rang de chaque surface : posées par FondDeCarte.
            float4 _CouleursDuFond[5];

            struct Bord
            {
                float4 position : SV_POSITION;
                nointerpolation half4 couleur : COLOR;
            };

            // Le SDK extrude à la verticale : un toit regarde droit vers le haut, un mur à
            // l'horizontale, et aucun sommet n'est commun aux deux.
            Bord Sommet(float3 position : POSITION, float3 normale : NORMAL)
            {
                Bord bord;
                bord.position = TransformObjectToHClip(position);
                bord.couleur = _CouleursDuFond[normale.y > 0.5 ? TOIT_LIBRE : MUR];
                return bord;
            }

            half4 Pixel(Bord bord) : SV_Target
            {
                return bord.couleur;
            }
            ENDHLSL
        }
    }
}
