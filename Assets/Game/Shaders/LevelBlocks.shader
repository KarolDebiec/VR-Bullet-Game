Shader "VR Trajectory/Level Blocks"
{
    // The shell of blocks that closes around the player while the level is swapped, then flies apart and crumbles.
    // LevelChange.cs builds the mesh: uv0 is the corner of the block and a random number,
    // uv1 the way this block flies and when it leaves.
    Properties
    {
        _Dark ("Block", Color) = (0.208, 0.204, 0.255, 1)
        _Deep ("Block in shadow", Color) = (0.106, 0.102, 0.114, 1)
        _Light ("A few light blocks", Color) = (0.694, 0.545, 0.545, 1)
        _Ember ("Crumbling edge", Color) = (0.953, 0.847, 0.847, 1)
        _Ink ("Ink", Color) = (0.023, 0.022, 0.025, 1)
        _Flight ("How far they fly", Float) = 5
        _Spin ("How far they turn", Float) = 5
        _Grains ("Grains along a block", Float) = 7
        [HideInInspector] _Open ("Open", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "BlockWave.cginc"

            half4 _Dark, _Deep, _Light, _Ember, _Ink;
            float _Flight, _Spin, _Grains, _Open;

            struct Vertex
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 corner : TEXCOORD0;
                float4 path : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Surface
            {
                float4 pos : SV_POSITION;
                float3 inside : TEXCOORD0; // -1 to 1 across the block
                half3 normal : TEXCOORD1;
                half3 state : TEXCOORD2; // how far gone, random number, light
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 Turn(float3 v, float3 axis, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return v * c + cross(axis, v) * s + axis * dot(axis, v) * (1 - c);
            }

            Surface Vert(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Surface o;
                UNITY_INITIALIZE_OUTPUT(Surface, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float gone = saturate((_Open - v.path.w * 0.5) / 0.5);
                float random = v.corner.w;
                float3 centre = v.vertex.xyz - v.corner.xyz;
                float3 axis = normalize(v.path.yzx + float3(0.01, 0.02, 0.03));
                float angle = gone * gone * _Spin * (random * 2 - 1);
                float3 corner = Turn(v.corner.xyz * (1.004 - 0.7 * gone * gone), axis, angle);
                float3 place = centre + v.path.xyz * _Flight * gone * gone + corner;
                o.pos = gone < 1 ? UnityObjectToClipPos(float4(place, 1)) : float4(0, 0, 0, 1);
                o.normal = UnityObjectToWorldNormal(Turn(v.normal, axis, angle));
                o.inside = v.corner.xyz / max(abs(v.corner.x), 0.001);
                o.state = half3(gone, random, dot(o.normal, normalize(half3(0.4, 0.7, -0.55))) * 0.5 + 0.5);
                return o;
            }

            half4 Frag(Surface i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // crumble: grain by grain, once the block is on its way
                float3 grain = floor(i.inside * _Grains * 0.499 + 50);
                half left = WaveHash(grain + i.state.y * 91) - smoothstep(0.25, 1, i.state.x) * 1.05;
                clip(left + 0.0001);

                half3 paint = i.state.y > 0.93 ? _Light.rgb : lerp(_Deep.rgb, _Dark.rgb, step(0.45, i.state.y));
                float2 across = abs(i.normal.y) > 0.7 ? i.inside.xz : abs(i.normal.x) > 0.7 ? i.inside.zy : i.inside.xy;
                float2 dotted = frac(float2(across.x + across.y, across.x - across.y) * 7) - 0.5;
                half dots = step(length(dotted), 0.42 * (1 - i.state.z));
                half3 color = lerp(paint * (0.75 + 0.55 * i.state.z), _Ink.rgb, dots * 0.55);

                // ink where one block meets the next
                float3 edge = abs(i.inside);
                float middle = edge.x + edge.y + edge.z - max(edge.x, max(edge.y, edge.z)) - min(edge.x, min(edge.y, edge.z));
                color = lerp(color, _Ink.rgb, smoothstep(0.93, 0.97, middle));
                color = lerp(color, _Ember.rgb, (1 - smoothstep(0.02, 0.16, left)) * saturate(i.state.x * 6));
                return half4(color, 1);
            }
            ENDCG
        }
    }
}
