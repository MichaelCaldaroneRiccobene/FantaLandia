// Nuvole volumetriche (raymarching) in uno strato tra _Bottom e _Top metri: forma da una texture 3D di rumore
// (base a cavolfiore + dettaglio che rosicchia i bordi), spinte dal vento. Luce del sole con ombra interna
// (pochi campioni verso il sole), diffusione in avanti (bordi d'argento controsole), effetto "polvere" sui bordi,
// luce del cielo dal basso più fredda. Si disegna su una sfera grande attorno alla camera (CloudDome), vista
// dall'interno, dopo la scena: le montagne e gli oggetti davanti la coprono. Niente nebbia della scena: sfuma da sola
// verso l'orizzonte.
Shader "FantaLandia/VolumetricClouds"
{
    Properties
    {
        _Noise ("Rumore 3D (r = forma, g = dettaglio)", 3D) = "white" {}
        _Bottom ("Base delle nuvole (m)", Float) = 1500
        _Top ("Cima delle nuvole (m)", Float) = 2700
        _Scale ("Grandezza della forma (m)", Float) = 11000
        _DetailScale ("Grandezza del dettaglio (m)", Float) = 1900
        _Coverage ("Copertura", Range(0, 1)) = 0.3
        _Density ("Densità (per metro)", Float) = 0.0045
        _Wind ("Vento (m/s)", Vector) = (14, 0, 6, 0)
        _SkyColor ("Luce del cielo", Color) = (0.55, 0.67, 0.88, 1)
        _MaxDistance ("Distanza massima (m)", Float) = 45000
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-100" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Clouds"
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE3D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                float _Bottom, _Top, _Scale, _DetailScale, _Coverage, _Density, _MaxDistance;
                float4 _Wind, _SkyColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            float Density(float3 p, float3 wind, bool detailed)
            {
                float h = saturate((p.y - _Bottom) / (_Top - _Bottom));
                // base piatta, cima tonda
                float shape = smoothstep(0.0, 0.12, h) * smoothstep(1.0, 0.4, h);
                float base = SAMPLE_TEXTURE3D_LOD(_Noise, sampler_Noise, (p + wind) / _Scale, 0).r;
                // le nuvole si gonfiano salendo (più larghe a metà)
                float cov = _Coverage * lerp(0.75, 1.0, smoothstep(0.0, 0.5, h));
                float c = saturate((base - (1.0 - cov)) / max(cov, 0.01)) * shape;
                if (c <= 0.0005 || !detailed) return c;
                float detail = SAMPLE_TEXTURE3D_LOD(_Noise, sampler_Noise, (p + wind * 1.7) / _DetailScale, 0).g;
                return saturate(c - (1.0 - detail) * 0.4 * (1.0 - c));
            }

            float HG(float c, float g) { float g2 = g * g; return (1.0 - g2) / pow(max(1e-4, 1.0 + g2 - 2.0 * g * c), 1.5); }

            half4 frag(Varyings i) : SV_Target
            {
                float3 ro = GetCameraPositionWS();
                float3 rd = normalize(i.positionWS - ro);
                if (rd.y < 0.015) return 0;
                float t0 = max(0.0, (_Bottom - ro.y) / rd.y);
                if (t0 > _MaxDistance) return 0;
                float t1 = min((_Top - ro.y) / rd.y, _MaxDistance);
                const int STEPS = 56;
                float stepLen = (t1 - t0) / STEPS;
                float jitter = frac(sin(dot(i.positionCS.xy, float2(12.9898, 78.233))) * 43758.5453);

                Light sun = GetMainLight();
                float3 L = normalize(sun.direction);
                float cosA = dot(rd, L);
                float phase = lerp(HG(cosA, -0.15), HG(cosA, 0.6), 0.65);  // un po' indietro, tanto in avanti (bordi d'argento)
                float3 wind = _Wind.xyz * _Time.y;
                float lightStep = (_Top - _Bottom) * 0.1;

                float T = 1.0;
                float3 col = 0;
                float t = t0 + stepLen * jitter;
                [loop] for (int s = 0; s < STEPS; s++)
                {
                    float3 p = ro + rd * t;
                    float d = Density(p, wind, true);
                    if (d > 0.0005)
                    {
                        // quanta nuvola c'è tra qui e il sole (ombra interna)
                        float od = 0.0;
                        [unroll] for (int k = 1; k <= 5; k++) od += Density(p + L * lightStep * k * k * 0.5, wind, k < 3);
                        float lightT = exp(-od * lightStep * _Density * 0.9);
                        float powder = 1.0 - exp(-d * 6.0);                       // i bordi sottili sono più scuri controsole
                        float h = saturate((p.y - _Bottom) / (_Top - _Bottom));
                        float3 ambient = _SkyColor.rgb * lerp(0.45, 1.05, h);      // dal basso più grigio-azzurro
                        float3 lum = sun.color * lightT * phase * lerp(0.5, 1.0, powder) * 1.1 + ambient * 0.9;
                        float st = exp(-d * _Density * stepLen);
                        col += T * lum * (1.0 - st);
                        T *= st;
                        if (T < 0.015) break;
                    }
                    t += stepLen;
                }
                float fade = saturate(1.0 - t0 / _MaxDistance);
                fade *= fade * saturate((rd.y - 0.015) * 14.0);
                return half4(col * fade, (1.0 - T) * fade);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
