// La couche des tuiles (spec UX §3.3), au plan du sol : l'appartenance s'y lit, comme sur un calque. Elle se dessine
// après le fond et le bâti (ProductionDeLaCarte), sans profondeur, donc jamais cachée et sans se battre avec le sol.
Shader "Arpendo/Tuiles"
{
    Properties
    {
        // L'aplat que peint ce matériau, un rang d'AplatDeTuile : là où le fond ou le bâti l'a écrit au stencil.
        _Aplat ("Aplat, au stencil", Integer) = 0
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    // Les rangs d'AplatDeTuile, et ceux d'un joueur : son color_id, ou 0 si la couleur manque.
    #define APLATS 4
    #define TOIT 2
    #define JOUEURS 11

    CBUFFER_START(UnityPerMaterial)
        int _Aplat;
    CBUFFER_END

    // Les couleurs du mode et les largeurs, en dp : posées par TeintesDesTuiles.
    float4 _AplatsDesTuiles[APLATS * JOUEURS];
    float4 _AplatsSousLeTraitInterne[APLATS * JOUEURS];
    float4 _BordsDesTuiles[JOUEURS];
    float4 _PaleursDesTuiles[JOUEURS];
    float4 _TiretesDesTuiles[JOUEURS];
    float4 _CheveuDesTuiles;
    float _LargeurDeMonBord;
    float _LargeurDuBordDUnAutre;
    float _LargeurDuCheveu;
    float _LargeurDuTraitInterne;
    float _LargeurDuTirete;
    float _LargeurDeLaPulsation;

    // Mon rang, ou -1, et les pixels d'un dp de trait, estompage compris : posés par CoucheDesTuiles.
    int _Moi;
    float _PixelsParDp;

    // Où en est la capture en cours (AnimationDeCapture) : la part de la nouvelle couleur, et celle de l'épaisseur que
    // prend le bord. Posées par CoucheDesTuiles, elles aussi.
    float _CouleurDeLaCapture;
    float _PulsationDeLaCapture;

    // Un sommet d'un des triangles d'une tuile, du centre à un côté (MaillageDeTuiles).
    struct Tuile
    {
        float3 position : POSITION;
        // Les distances aux côtés d'avant, du triangle et d'après ; puis la place le long de ce côté, de -0,5 à 0,5.
        float4 places : TEXCOORD0;
        // Le rang du joueur, sur 255 ; puis, pour ces trois côtés, 1 si un bord ou un tireté s'y trace.
        float4 genre : COLOR;
    };

    // Ce dont la valeur change d'un pixel au suivant.
    float ParPixel(float valeur)
    {
        return max(length(float2(ddx(valeur), ddy(valeur))), 1e-9);
    }

    // La part d'un trait dans ce que la tuile couvre du pixel, exacte même plus fin que lui. La distance va du côté au
    // centre du pixel, en pixels : négative, ce centre tombe hors de la tuile.
    half Couverture(float distance, float dp)
    {
        float large = dp * _PixelsParDp;
        return saturate((min(large, distance + 0.5) - max(0, distance - 0.5)) / clamp(distance + 0.5, 1e-3, 1));
    }

    struct Possedee
    {
        float4 position : SV_POSITION;
        float3 distances : TEXCOORD0;
        nointerpolation float3 bords : TEXCOORD1;
        nointerpolation half4 aplat : TEXCOORD2;
        nointerpolation half4 interne : TEXCOORD3;
        // Sa couleur, puis sa largeur, en dp.
        nointerpolation float4 bord : TEXCOORD4;
    };

    Possedee SommetPossede(Tuile tuile)
    {
        int joueur = (int)round(tuile.genre.x * 255);
        Possedee trace;
        trace.position = TransformObjectToHClip(tuile.position);
        trace.distances = tuile.places.xyz;
        trace.bords = tuile.genre.yzw;
        trace.aplat = _AplatsDesTuiles[_Aplat * JOUEURS + joueur];
        trace.interne = _AplatsSousLeTraitInterne[_Aplat * JOUEURS + joueur];
        trace.bord = float4(_BordsDesTuiles[joueur].rgb, joueur == _Moi ? _LargeurDeMonBord : _LargeurDuBordDUnAutre);
        return trace;
    }

    float PlusProche(float3 distances, bool3 lesquelles)
    {
        float3 retenues = lesquelles ? distances : 1e6;
        return min(retenues.x, min(retenues.y, retenues.z));
    }

    // La pulsation épaissit tous les côtés : un bord depuis sa largeur, un trait interne depuis rien.
    half3 Peindre(Possedee trace, float pulsation)
    {
        // Les traits passent sous les immeubles : on marche sur les tuiles, elles ne filtrent pas la ville.
        if (_Aplat >= TOIT)
            return trace.aplat.rgb;

        float3 d = trace.distances;
        d /= float3(ParPixel(d.x), ParPixel(d.y), ParPixel(d.z));
        bool3 bords = trace.bords > 0.5;
        float bord = PlusProche(d, bords);
        float interne = PlusProche(d, !bords);

        // Les deux tuiles tracent chacune leur moitié du trait interne.
        half3 couleur = lerp(trace.aplat.rgb, trace.interne.rgb, Couverture(interne, _LargeurDuTraitInterne / 2));
        couleur = lerp(couleur, trace.bord.rgb, Couverture(interne, _LargeurDeLaPulsation * pulsation));
        couleur = lerp(couleur, trace.bord.rgb, Couverture(bord, lerp(trace.bord.w, _LargeurDeLaPulsation, pulsation)));
        return lerp(couleur, _CheveuDesTuiles.rgb, Couverture(bord, _LargeurDuCheveu));
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZTest Always
        ZWrite Off

        // Un matériau ne garde qu'une des trois passes (ProductionDeLaCarte).
        Pass
        {
            Name "Possedees"
            Tags { "LightMode" = "UniversalForward" }
            Stencil { Ref [_Aplat] Comp Equal }

            HLSLPROGRAM
            #pragma vertex SommetPossede
            #pragma fragment Pixel

            half4 Pixel(Possedee trace) : SV_Target
            {
                return half4(Peindre(trace, 0), 1);
            }
            ENDHLSL
        }

        // La tuile capturée, telle qu'elle devient, fondue sur ce qu'elle était.
        Pass
        {
            Name "Capturee"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Stencil { Ref [_Aplat] Comp Equal }
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex SommetPossede
            #pragma fragment Pixel

            half4 Pixel(Possedee trace) : SV_Target
            {
                return half4(Peindre(trace, _PulsationDeLaCapture), 1) * _CouleurDeLaCapture;
            }
            ENDHLSL
        }

        Pass
        {
            Name "APrendre"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Sommet
            #pragma fragment Pixel

            // En longueurs de côté : cinq tirets par côté, dont un à cheval sur chaque sommet, comme sur la maquette
            // (documents/audit-visuel/directions/g/carte_g.py).
            #define PERIODE_DU_TIRETE 0.2
            #define DEMI_TIRET 0.055

            struct Trace
            {
                float4 position : SV_POSITION;
                // La distance au côté, et la place le long de lui.
                float2 places : TEXCOORD0;
                nointerpolation float tirete : TEXCOORD1;
            };

            Trace Sommet(Tuile tuile)
            {
                Trace trace;
                trace.position = TransformObjectToHClip(tuile.position);
                trace.places = tuile.places.yw;
                trace.tirete = tuile.genre.z;
                return trace;
            }

            half4 Pixel(Trace trace) : SV_Target
            {
                float distance = trace.places.x / ParPixel(trace.places.x);
                float place = trace.places.y;
                float auMilieuDuTiret = abs(frac(place / PERIODE_DU_TIRETE) - 0.5) * PERIODE_DU_TIRETE;
                half dansLeTiret = saturate((DEMI_TIRET - auMilieuDuTiret) / ParPixel(place) + 0.5);
                half tirete = trace.tirete * dansLeTiret * Couverture(distance, _LargeurDuTirete);

                half4 voile = _PaleursDesTuiles[_Moi];
                voile.rgb *= voile.a;
                return lerp(voile, half4(_TiretesDesTuiles[_Moi].rgb, 1), tirete);
            }
            ENDHLSL
        }
    }
}
