Shader "VR Trajectory/Behind"
{
    // A target that stands behind something shows through as stripes, so it is plain to see where it is
    // and that the straight way there is blocked. A second material on whatever is a target.
    Properties
    {
        _Color ("Colour", Color) = (0.86, 0.06, 0.06, 1)
        _Lines ("Stripes per metre", Float) = 11
        _Thick ("How much of it is stripe", Range(0.1, 0.9)) = 0.45
    }

    SubShader
    {
        Tags { "Queue"="Geometry+400" "RenderType"="Opaque" }

        Pass
        {
            ZTest Greater
            ZWrite Off
            Stencil { Ref 1 Comp NotEqual } // not over itself, and not over bars and glass that show it anyway
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _BLOCK_WAVE
            #include "UnityCG.cginc"
            #include "BlockWave.cginc"

            half4 _Color;
            float _Lines, _Thick;

            struct Vertex
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Surface
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                #if defined(_BLOCK_WAVE)
                    half3 normal : TEXCOORD1;
                #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Surface Vert(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Surface o;
                UNITY_INITIALIZE_OUTPUT(Surface, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                #if defined(_BLOCK_WAVE)
                    o.normal = UnityObjectToWorldNormal(v.normal);
                #endif
                return o;
            }

            half4 Frag(Surface i) : SV_Target
            {
                #if defined(_BLOCK_WAVE)
                    WaveCut(i.worldPos, normalize(i.normal), _WaveLook.w);
                #endif
                clip(_Thick - frac(i.worldPos.y * _Lines)); // in the world, so both eyes see the same stripes
                return _Color;
            }
            ENDCG
        }
    }
}
