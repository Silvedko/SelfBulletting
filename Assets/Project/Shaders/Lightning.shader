// Electric light: a white-hot core inside a blue glow.
// Along a line (LineRenderer, texture mode Stretch) the glow runs across the width: V = 0..1 from edge to edge.
// In radial mode (a quad) it runs out from the centre, which gives the round flashes at the ends of a bolt.
// One material serves every bolt (SRP Batcher compatible); _CoreColor, _HaloColor and _Intensity are meant for a
// MaterialPropertyBlock. Premultiplied alpha: the glow tints what is behind it blue, so it reads on a bright
// ground too, while the core adds white light on top. _Intensity = 0 draws nothing.
Shader "SelfBulletting/Lightning"
{
    Properties
    {
        _CoreColor ("Core", Color) = (1, 1, 1, 1)
        _HaloColor ("Halo (A = strength)", Color) = (0.3, 0.6, 1, 1)
        _Intensity ("Intensity", Range(0, 2)) = 1
        _CoreWidth ("Core Width", Range(0.02, 1)) = 0.25
        _HaloFalloff ("Halo Falloff", Range(0.5, 6)) = 2.2
        [MaterialToggle] _Radial ("Radial (flash)", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Pass
        {
            Name "Lightning"
            Tags { "LightMode" = "UniversalForward" }

            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _HaloColor;
                half _Intensity;
                half _CoreWidth;
                half _HaloFalloff;
                half _Radial;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // 0 in the middle of the line (or the flash), 1 at its edge.
                half across = abs(input.uv.y - 0.5h) * 2.0h;
                half radial = length(input.uv - 0.5h) * 2.0h;
                half distance = saturate(lerp(across, radial, _Radial));

                half core = 1.0h - smoothstep(_CoreWidth * 0.5h, _CoreWidth, distance);
                half halo = pow(1.0h - distance, _HaloFalloff) * _HaloColor.a;
                half3 color = _CoreColor.rgb * core + _HaloColor.rgb * halo;
                half coverage = saturate(core + halo);
                return half4(color, coverage) * (_Intensity * input.color.a);
            }
            ENDHLSL
        }
    }
}
