// Dünya Mutfağı — taşlar ve yemekler için stilize URP shader'ı (GDD 2: hafif smoothness/specular + rim light).
// Yumuşak iki tonlu gölgelendirme, ana ışık gölgesi, küresel ambiyans, keskin parlama ve kenar ışığı.
// _BaseColor MaterialPropertyBlock ile değiştirilebilir (güçlendiricilerdeki "Tint" boyaması).
Shader "DunyaMutfagi/ToonRim"
{
    Properties
    {
        _BaseColor ("Renk", Color) = (1, 1, 1, 1)
        [Header(Golge)]
        _ShadeStrength ("Gölge koyuluğu", Range(0, 1)) = 0.32
        _ShadeColor ("Gölge tonu", Color) = (0.55, 0.45, 0.6, 1)
        _RampSmooth ("Gölge geçişi yumuşaklığı", Range(0.01, 0.5)) = 0.18
        _Ambient ("Ortam ışığı", Range(0, 1)) = 0.35
        [Header(Parlama)]
        _Gloss ("Parlaklık", Range(0, 1)) = 0.55
        _SpecStrength ("Parlama gücü", Range(0, 1)) = 0.35
        [Header(Kenar isigi)]
        _RimColor ("Kenar ışığı rengi", Color) = (1, 0.96, 0.88, 1)
        _RimPower ("Kenar ışığı inceliği", Range(0.5, 8)) = 3
        _RimStrength ("Kenar ışığı gücü", Range(0, 1)) = 0.4
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _ShadeStrength;
            half4 _ShadeColor;
            half _RampSmooth;
            half _Ambient;
            half _Gloss;
            half _SpecStrength;
            half4 _RimColor;
            half _RimPower;
            half _RimStrength;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                half   fogFactor  : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 n = normalize(input.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));

                // İki tonlu, yumuşak geçişli dağınık ışık (gölge de rampaya dahil)
                half ndl = dot(n, light.direction) * 0.5h + 0.5h;
                half lit = smoothstep(0.5h - _RampSmooth, 0.5h + _RampSmooth, ndl * light.shadowAttenuation);
                half3 shade = lerp(_BaseColor.rgb, _BaseColor.rgb * _ShadeColor.rgb, _ShadeStrength);
                half3 color = lerp(shade, _BaseColor.rgb, lit) * light.color;

                // Ortam ışığı (sahnenin gökyüzü/ışık ayarından)
                color += _BaseColor.rgb * SampleSH(n) * _Ambient;

                // Keskin, çizgi film parlaması
                float3 h = normalize(light.direction + v);
                half specPow = exp2(_Gloss * 8.0h + 2.0h);
                half spec = smoothstep(0.45h, 0.55h, pow(saturate(dot(n, h)), specPow)) * _SpecStrength * lit;
                color += spec * light.color;

                // Kenar ışığı (GDD: rim light) — aydınlık tarafta daha güçlü
                half rim = pow(1.0h - saturate(dot(n, v)), _RimPower) * _RimStrength * lerp(0.4h, 1.0h, lit);
                color += _RimColor.rgb * rim;

                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 ShadowVert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }

            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            // Derinlik dokusu (Depth of Field bu dokuyu kullanır)
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 DepthVert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half DepthFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex DNVert
            #pragma fragment DNFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
            };

            Varyings DNVert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 DNFrag(Varyings input) : SV_Target
            {
                return half4(normalize(input.normalWS), 0.0h);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
