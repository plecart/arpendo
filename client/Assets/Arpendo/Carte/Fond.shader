// Le sol, l'eau et les routes de la carte : une surface unie, sans éclairage (spec UX §3.2). Les
// tuiles du SDK posent des propriétés par rendu (_MainTex, hauteurs) : aucune n'est lue.
Shader "Arpendo/Fond"
{
    Properties
    {
        // Le rang de la surface dans SurfaceDuFond.
        _SurfaceDuFond ("Surface", Integer) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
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
