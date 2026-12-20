Shader "Cinnabar/Faceted Glass"
{
    Properties
    {
        [MainColor] _Color ("Tint", Color) = (1, 0.045, 0.065, 1)
        _Opacity ("Opacity", Range(0.1, 1)) = 0.92
        _Variation ("Facet darkness", Range(0, 1)) = 0.72
        _Glint ("Highlight", Range(0, 1)) = 0.23
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Back

        CGINCLUDE
        #include "UnityCG.cginc"

        struct Attributes
        {
            float4 vertex : POSITION;
            half3 normal : NORMAL;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Interpolators
        {
            float4 position : SV_POSITION;
            half4 tint : TEXCOORD0;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        half4 _Color;
        half _Opacity, _Variation, _Glint;

        Interpolators Vert(Attributes v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            Interpolators o;
            UNITY_INITIALIZE_OUTPUT(Interpolators, o);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.position = UnityObjectToClipPos(v.vertex);

            // Each triangle has a constant alpha baked before skinning.
            half shade = 1.0h - _Variation * v.color.a;
            half3 normal = UnityObjectToWorldNormal(v.normal);
            half3 key = half3(0.49h, 0.76h, 0.42h);
            half light = saturate(dot(normal, key));
            half shine = light * light;
            shine *= shine;
            shine *= shine;
            half3 base = _Color.rgb * shade * (0.64h + 0.89h * light);
            o.tint = half4(base + _Glint * shine * shine, _Opacity * _Color.a);
            return o;
        }
        ENDCG

        // Only blend the closest surface, including where skinned limbs overlap.
        Pass
        {
            Name "FrontDepth"
            ZWrite On
            ColorMask 0
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Depth
            #pragma multi_compile_instancing
            half4 Depth(Interpolators i) : SV_Target { return 0; }
            ENDCG
        }
        Pass
        {
            Name "Glass"
            ZWrite Off
            ZTest Equal
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            half4 Frag(Interpolators i) : SV_Target { return i.tint; }
            ENDCG
        }
    }
}
