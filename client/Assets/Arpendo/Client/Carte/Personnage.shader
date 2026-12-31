// Le personnage (spec UX §3.4.1). Son maillage, produit par ProductionDuPersonnage, porte le disque de contact, les deux
// coques et le corps, peints dans l'ordre de leurs triangles : ni tri, ni profondeur, donc devant tout le décor.
Shader "Arpendo/Personnage"
{
    Properties
    {
        // Le rang du joueur, un color_id, ou 0 si la couleur manque : posé par instance (Personnage.Teindre).
        _Joueur ("Rang du joueur", Integer) = 0
        // Les deux se peignent sur le corps, à bord net ; les places sont en dp, dans le repère du maillage.
        _Ombre ("Ce qui assombrit le flanc, et sa part", Color) = (0, 0, 0, 0)
        _DebutDuFlanc ("Début du flanc, vers la droite", Float) = 0
        _CouleurDuReflet ("Reflet", Color) = (1, 1, 1, 1)
        _Reflet ("Reflet : axe, bas, haut, demi-largeur", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        // La file de ce qui se dessine par-dessus les surfaces opaques de la carte (ProductionDeLaCarte).
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Cull Back
            ZTest Always
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Sommet
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Ceux de Tuiles.shader : un toit a la couleur exacte de son joueur, et outline au rang 0.
            #define APLATS 4
            #define TOIT 2
            #define JOUEURS 11

            CBUFFER_START(UnityPerMaterial)
                int _Joueur;
                half4 _Ombre;
                float _DebutDuFlanc;
                half4 _CouleurDuReflet;
                float4 _Reflet;
            CBUFFER_END

            // Posé par TeintesDesTuiles.
            float4 _AplatsDesTuiles[APLATS * JOUEURS];

            struct Point
            {
                float3 position : POSITION;
                half4 couleur : COLOR;
                // 1 sur le corps, à la couleur du joueur ; 0 ailleurs, à celle du sommet.
                half corps : TEXCOORD0;
            };

            struct Trace
            {
                float4 position : SV_POSITION;
                half4 couleur : COLOR;
                half corps : TEXCOORD0;
                float2 place : TEXCOORD1;
            };

            Trace Sommet(Point entree)
            {
                Trace trace;
                trace.position = TransformObjectToHClip(entree.position);
                trace.couleur = lerp(entree.couleur, half4(_AplatsDesTuiles[TOIT * JOUEURS + _Joueur].rgb, 1), entree.corps);
                trace.corps = entree.corps;
                trace.place = entree.position.xy;
                return trace;
            }

            // La part du pixel du côté positif d'un bord.
            half Couvrir(float distance) { return saturate(distance / max(fwidth(distance), 1e-6) + 0.5); }

            half4 Pixel(Trace trace) : SV_Target
            {
                half3 couleur = lerp(trace.couleur.rgb, _Ombre.rgb, trace.corps * _Ombre.a * Couvrir(trace.place.x - _DebutDuFlanc));
                float2 ecart = float2(trace.place.x - _Reflet.x, trace.place.y - clamp(trace.place.y, _Reflet.y, _Reflet.z));
                couleur = lerp(couleur, _CouleurDuReflet.rgb, trace.corps * Couvrir(_Reflet.w - length(ecart)));
                return half4(couleur, trace.couleur.a);
            }
            ENDHLSL
        }
    }
}
