Shader "VR Trajectory/Bullet Track"
{
    // The tube a recording leaves in the air. BulletTrack.cs builds it around a centre line:
    // uv.x is how thick this ring is, uv.y how far along the line it sits, uv.z is 1 on a bead.
    Properties
    {
        // Alpha is how solid each part looks.
        _Plan ("Plan", Color) = (0.94, 0.07, 0.07, 0.72)
        _Gap ("Plan, darker stripes", Color) = (0.62, 0.03, 0.04, 0.55)
        _Real ("Flown for real", Color) = (1, 0.1, 0.08, 0.92)
        _Blocked ("Never reached", Color) = (0.1, 0.09, 0.1, 0.4)
        _Bead ("Bead", Color) = (1, 0.95, 0.95, 0.95)
        _Ink ("Edge", Color) = (0.12, 0.01, 0.02, 0.8)
        _Radius ("Radius", Float) = 0.005
        _RealWidth ("Flown part, times as thick", Float) = 1.8
        _MinPixels ("Thinnest, in pixels", Float) = 3
        _Stripes ("Stripes per metre", Float) = 4
        _Speed ("Stripe speed", Float) = 1
        [HideInInspector] _Flown ("Flown up to", Float) = 0
        [HideInInspector] _Stopped ("Stopped there", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }

        CGINCLUDE
            #include "UnityCG.cginc"

            half4 _Plan, _Gap, _Real, _Blocked, _Bead, _Ink;
            float _Radius, _RealWidth, _MinPixels, _Stripes, _Speed, _Flown, _Stopped;

            struct Vertex
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float3 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Surface
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float3 along : TEXCOORD2; // z: how wide it looks, in pixels
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Surface Vert(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Surface o;
                UNITY_INITIALIZE_OUTPUT(Surface, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 centre = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                float pixel = 2 * distance(centre, _WorldSpaceCameraPos) / (_ScreenParams.y * abs(UNITY_MATRIX_P._m11));
                float size = max(_Radius, pixel * _MinPixels * 0.5);
                size *= v.uv.y < _Flown ? _RealWidth : 1;
                o.worldPos = centre + v.normal * size * v.uv.x;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.worldPos, 1));
                o.normal = v.normal;
                o.along = float3(v.uv.yz, 2 * size / pixel);
                return o;
            }

        ENDCG

        // Depth first, so where the line crosses itself the colours do not add up.
        Pass
        {
            ColorMask 0
            ZWrite On
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Depth
            #pragma multi_compile_instancing
            half4 Depth(Surface i) : SV_Target { return 0; }
            ENDCG
        }

        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            half4 Frag(Surface i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half stripe = step(0.5, frac(i.along.x * _Stripes - _Time.y * _Speed * _Stripes));
                half4 ahead = _Stopped > 0.5 ? _Blocked : lerp(_Gap, _Plan, stripe);
                half4 color = i.along.x < _Flown ? _Real : ahead;
                color = lerp(color, _Bead, step(0.5, i.along.y));
                half facing = abs(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.worldPos)));
                half ink = saturate((i.along.z - 4) / 6); // a thin line keeps its colour, only a thick one gets an edge
                return lerp(color, _Ink, ink * (1 - smoothstep(0.2, 0.42, facing)));
            }
            ENDCG
        }
    }
}
