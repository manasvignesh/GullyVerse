Shader "GullyVerse/Neem Gali Sky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (.27,.53,.76,1)
        _Horizon ("Horizon", Color) = (.77,.83,.84,1)
        _Ground ("Ground", Color) = (.57,.51,.40,1)
        _SunDirection ("Sun direction", Vector) = (-.5,.6,.4,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" }
        Pass
        {
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Horizon, _Ground, _SunDirection;
            CBUFFER_END
            struct Input { float3 vertex : POSITION; };
            struct Output { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };
            Output Vert(Input source)
            {
                Output result;
                result.position = TransformObjectToHClip(source.vertex);
                result.ray=source.vertex;
                return result;
            }
            half4 Frag(Output input) : SV_Target
            {
                float3 ray=normalize(input.ray);
                float blend=pow(saturate(ray.y*1.46),.68);
                half3 color=lerp(_Horizon.rgb,_Zenith.rgb,blend);
                color=lerp(color,_Ground.rgb,smoothstep(0.0,0.32,-ray.y));
                float glow=pow(saturate(dot(ray,normalize(_SunDirection.xyz))),28)*.13;
                return half4(color+glow*half3(1,.76,.48),1);
            }
            ENDHLSL
        }
    }
}


