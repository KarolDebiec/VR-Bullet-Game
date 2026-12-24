Shader "VR Trajectory/Ghost"
{
    // The green double that shows what a recording is going to do.
    Properties
    {
        _Color ("Color", Color) = (0.08, 0.95, 0.35, 1)
        _Fill ("Middle", Range(0, 1)) = 0.3
        _Rim ("Edge", Range(0, 1)) = 0.95
        _Power ("Edge width", Range(0.5, 6)) = 1.8
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }

        CGINCLUDE
        #include "UnityCG.cginc"
        half4 _Color;
        half _Fill, _Rim, _Power;

        struct Vertex
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Surface
        {
            float4 pos : SV_POSITION;
            float3 normal : TEXCOORD0;
            float3 worldPos : TEXCOORD1;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Surface Vert(Vertex v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            Surface o;
            UNITY_INITIALIZE_OUTPUT(Surface, o);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.pos = UnityObjectToClipPos(v.vertex);
            o.normal = UnityObjectToWorldNormal(v.normal);
            o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
            return o;
        }
        ENDCG

        // Depth first, so only the front of the ghost is drawn and overlapping parts do not add up.
        Pass
        {
            ColorMask 0
            ZWrite On
            Offset -1, -1
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            #pragma multi_compile_instancing
            half4 Depth(Surface i) : SV_Target { return 0; }
            ENDCG
        }

        Pass
        {
            ZWrite Off
            Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            half4 Frag(Surface i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half facing = abs(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.worldPos)));
                return half4(_Color.rgb, lerp(_Fill, _Rim, pow(1 - facing, _Power)));
            }
            ENDCG
        }
    }
}
