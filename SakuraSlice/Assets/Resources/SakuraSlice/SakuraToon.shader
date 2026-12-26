Shader "Sakura Slice/Soft Toon"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 0.85, 0.82, 1)
        _Emission ("Warm glow", Range(0, 2)) = 0
        _Softness ("Band softness", Range(0.05, 0.6)) = 0.36
        _Rim ("Soft rim", Range(0, 0.5)) = 0.16
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "SoftColor"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Emission;
            half _Softness;
            half _Rim;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }
            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 n = normalize(input.normalWS);
                Light key = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half lightDot = dot(n, key.direction);
                half band = smoothstep(0.04h - _Softness, 0.28h + _Softness, lightDot);
                half up = saturate(n.y * 0.4h + 0.6h);
                half3 shade = lerp(half3(0.70h, 0.63h, 0.76h), half3(1.10h, 1.07h, 1.01h), band);
                half shadow = lerp(0.72h, 1.0h, key.shadowAttenuation);
                half3 viewDir = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                half rim = pow(1.0h - saturate(dot(n, viewDir)), 3.0h) * _Rim * (0.4h + 0.6h * up);
                half3 warmKey = lerp(half3(1,1,1), saturate(key.color + 0.30h), 0.32h);
                half3 color = _BaseColor.rgb * (shade * shadow * warmKey + rim + _Emission);
                return half4(color, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            float4 vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 lightDirection = _LightDirection;
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    lightDirection = normalize(_LightPosition - positionWS);
                #endif
                float4 hclip = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
                #if UNITY_REVERSED_Z
                    hclip.z = min(hclip.z, hclip.w * UNITY_NEAR_CLIP_VALUE);
                #else
                    hclip.z = max(hclip.z, hclip.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                return hclip;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            fixed4 _BaseColor;
            float _Softness, _Emission, _Rim;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                half3 n : TEXCOORD0;
                float3 world : TEXCOORD1;
                SHADOW_COORDS(2)
            };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                TRANSFER_SHADOW(o)
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                half3 n = normalize(i.n);
                half t = smoothstep(0.04 - _Softness, 0.28 + _Softness, dot(n, normalize(_WorldSpaceLightPos0.xyz)));
                half sh = lerp(.72, 1, SHADOW_ATTENUATION(i));
                half rim = pow(1-saturate(dot(n, normalize(_WorldSpaceCameraPos.xyz-i.world))),3)*_Rim;
                return fixed4(_BaseColor.rgb*(lerp(half3(.70,.63,.76),half3(1.10,1.07,1.01),t)*sh+rim+_Emission),1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    Fallback "Diffuse"
}
