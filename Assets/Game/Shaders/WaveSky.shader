Shader "VR Trajectory/Wave Sky"
{
    // A dome that swaps one sky colour for another while a block wave runs. Only switched on for that moment.
    Properties
    {
        _From ("Old sky", Color) = (1, 1, 1, 1)
        _To ("New sky", Color) = (0, 0, 0, 1)
        _Size ("Block size", Float) = 1.1
    }

    SubShader
    {
        Tags { "Queue"="Geometry+450" "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "BlockWave.cginc"

            half4 _From, _To;
            float _Size;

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
                float3 normal : TEXCOORD1;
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
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            half4 Frag(Surface i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 block = WaveBlock(i.worldPos, normalize(i.normal), _Size);
                half busy = saturate(block.x * (1 - block.x) * 5);
                half rim = 1 - smoothstep(0.06, 0.3, abs(block.x - block.y));
                half4 color = block.x * 1.001 - 0.0005 > block.y ? _To : _From;
                return lerp(color, _WaveColor, busy * rim * 0.8);
            }
            ENDCG
        }
    }
}
