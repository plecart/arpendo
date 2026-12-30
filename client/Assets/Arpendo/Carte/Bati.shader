// Le bâti de la carte : un toit et des murs unis, sans éclairage (spec UX §3.2). Une passe pour les toits, une pour
// les murs : chacune écrit au stencil ce qu'elle a dessiné, et une même passe n'y écrit qu'une valeur.
Shader "Arpendo/Bati"
{
    Properties
    {
        // Leurs rangs dans AplatDeTuile.
        _AplatDuToit ("Aplat d'un toit, au stencil", Integer) = 0
        _AplatDuMur ("Aplat d'un mur, au stencil", Integer) = 0
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    // Leur rang dans SurfaceDuFond.
    #define TOIT_LIBRE 2
    #define MUR 3

    // Les couleurs du mode, au rang de chaque surface : posées par FondDeCarte.
    float4 _CouleursDuFond[5];

    // Le SDK extrude à la verticale : un toit regarde droit vers le haut, un mur à l'horizontale, et aucun sommet
    // n'est commun aux deux. Les trois sommets d'un triangle de l'autre passe se confondent donc : il ne se dessine pas.
    float4 Placer(float3 position, float3 normale, bool toit)
    {
        return (normale.y > 0.5) == toit ? TransformObjectToHClip(position) : float4(2, 2, 2, 1);
    }

    float4 SommetDeToit(float3 position : POSITION, float3 normale : NORMAL) : SV_POSITION
    {
        return Placer(position, normale, true);
    }

    float4 SommetDeMur(float3 position : POSITION, float3 normale : NORMAL) : SV_POSITION
    {
        return Placer(position, normale, false);
    }

    half4 PixelDeToit() : SV_Target
    {
        return _CouleursDuFond[TOIT_LIBRE];
    }

    half4 PixelDeMur() : SV_Target
    {
        return _CouleursDuFond[MUR];
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        // Deux LightMode que l'URP dessine tous les deux (DrawObjectsPass) : d'un même, il ne prendrait qu'une passe.
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Stencil { Ref [_AplatDuToit] Pass Replace }

            HLSLPROGRAM
            #pragma vertex SommetDeToit
            #pragma fragment PixelDeToit
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Stencil { Ref [_AplatDuMur] Pass Replace }

            HLSLPROGRAM
            #pragma vertex SommetDeMur
            #pragma fragment PixelDeMur
            ENDHLSL
        }
    }
}
