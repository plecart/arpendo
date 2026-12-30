// Le sol, l'eau et les routes de la carte : une surface unie, sans éclairage (spec UX §3.2). Les
// tuiles du SDK posent des propriétés par rendu (_MainTex, hauteurs) : aucune n'est lue.
// Ces surfaces plates se recouvrent dans l'ordre de leur file (ProductionDeLaCarte) : sans profondeur
// écrite, elles ne se battent à aucun zoom. Un ciel les recouvrirait : la caméra s'efface sur une couleur unie
// (FondDeLaCamera).
Shader "Arpendo/Fond"
{
    Properties
    {
        // Le rang de la surface dans SurfaceDuFond.
        _SurfaceDuFond ("Surface", Integer) = 0
        // Le rang, dans AplatDeTuile, de ce qu'elle devient sur une tuile possédée : écrit au stencil.
        _Aplat ("Aplat, au stencil", Integer) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            ZWrite Off
            Stencil { Ref [_Aplat] Pass Replace }

            HLSLPROGRAM
            #pragma vertex Sommet
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                int _SurfaceDuFond;
            CBUFFER_END

            // Les couleurs du mode, au rang de chaque surface : posées par FondDeCarte.
            float4 _CouleursDuFond[5];

            float4 Sommet(float3 position : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(position);
            }

            half4 Pixel() : SV_Target
            {
                return _CouleursDuFond[_SurfaceDuFond];
            }
            ENDHLSL
        }
    }
}
