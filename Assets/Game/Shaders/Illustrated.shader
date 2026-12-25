Shader "VR Trajectory/Illustrated"
{
    Properties
    {
        [Enum(Thick Graphic Ink,0,Outline Free Cel,1,Edge Ink,2,Painted Cel,3,Comic Halftone,4,Cutout Noir,5)]
        _Style ("Style", Float) = 2
        [MainTexture] _MainTex ("Albedo", 2D) = "white" {}
        [MainColor] _Color ("Base color", Color) = (0.78, 0.39, 0.23, 1)
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _Ink ("Ink", Color) = (0.055, 0.039, 0.047, 1)
        _LineWidth ("Line width (pixels)", Range(0, 6)) = 1.6
        _CornerJoin ("Radial outline (box shapes)", Range(0, 1)) = 0.55
        _PanelEdges ("UV border width multiplier", Range(0, 2)) = 0.56
        _Shadow ("Shadow brightness", Range(0.05, 0.85)) = 0.32
        _Threshold ("Light threshold", Range(0, 1)) = 0.34
        _Fill ("Directional fill in shadows", Range(0, 1)) = 0.47
        _PatternScale ("Pattern density", Range(0.1, 5)) = 1
        _Strength ("Paper, brush and dot strength", Range(0, 1)) = 0.82
        [ToggleUI] _Facets ("Flat facets (smooth-normal meshes)", Float) = 0
        [ToggleUI] _InkDepth ("Keep outline over later geometry", Float) = 0
        [Enum(With the level,0,Always there,2)] _WaveSide ("In a block wave", Float) = 0
        [Toggle(_NOIR)] _Noir ("Nothing but Cutout Noir (cheaper)", Float) = 0
        _Lamp ("Lamp in the room (position, strength), needs the box above", Vector) = (0, 0, 0, 0)
        [Enum(No,0,Yes,1)] _Mark ("Keeps the stripes of hidden targets off itself", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True" }
        Stencil { Ref [_Mark] Pass Replace } // Behind.shader draws targets only where this is 0

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "BlockWave.cginc"

        half _WaveSide;

        half WaveSide()
        {
            return _WaveSide > 1.5h ? 0 : _WaveSide == 0 ? _WaveLook.w : _WaveSide;
        }

        half _Style, _LineWidth, _CornerJoin;
        half4 _Ink;
        // Zero lets materials choose independently. 1..6 switch the entire set.
        float _TrajectoryStyleOverride;

        int CurrentStyle()
        {
            #if defined(_NOIR)
                return 5;
            #endif
            return (int)clamp(round(_TrajectoryStyleOverride > 0
                ? _TrajectoryStyleOverride - 1 : _Style), 0, 5);
        }

        half LineWidth(int style)
        {
            if (style == 1) return 0;
            if (style == 0) return _LineWidth * 2.45h;
            if (style == 3) return _LineWidth * 0.8h;
            if (style == 4 || style == 5) return _LineWidth * 1.6h;
            return _LineWidth;
        }

        struct Vertex
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            float2 uv : TEXCOORD0;
            float2 lightmapUV : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        ENDCG

        Pass
        {
            Name "Illustration"
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fwdbase nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_instancing
            #pragma multi_compile _ _BLOCK_WAVE
            #pragma shader_feature_local _NOIR
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            half4 _Color, _EmissionColor;
            half _Shadow, _Threshold, _Strength, _PanelEdges, _Fill, _Facets;
            float _PatternScale;
            float4 _Lamp;

            struct Surface
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                #if !defined(_NOIR)
                    float3 pattern : TEXCOORD2;
                #endif
                float3 worldPos : TEXCOORD3;
                UNITY_SHADOW_COORDS(4)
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
                o.uv.xy = v.uv;
                o.uv.zw = v.lightmapUV * unity_LightmapST.xy + unity_LightmapST.zw;
                #if !defined(_NOIR)
                    // Preserve world density while keeping the pattern on moving props.
                    float3 scale = float3(length(unity_ObjectToWorld._m00_m10_m20),
                                          length(unity_ObjectToWorld._m01_m11_m21),
                                          length(unity_ObjectToWorld._m02_m12_m22));
                    o.pattern = v.vertex.xyz * scale * _PatternScale;
                #endif
                UNITY_TRANSFER_SHADOW(o, v.lightmapUV);
                return o;
            }

            float Grain(float2 cell)
            {
                float3 p = frac(cell.xyx * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            // Return to the average as a cell shrinks below a few pixels.
            half Paper(float2 p)
            {
                float2 footprint = fwidth(p);
                half visible = 1 - smoothstep(0.3, 0.92, max(footprint.x, footprint.y));
                float2 edge = 0.5 - abs(frac(p) - 0.5);
                float2 weight = saturate(edge / max(0.035, footprint * 0.45));
                return (Grain(floor(p)) - 0.5) * visible * weight.x * weight.y;
            }

            half Dots(float2 p, half shade)
            {
                float2 footprint = fwidth(p);
                float width = max(max(footprint.x, footprint.y), 0.001);
                float radius = 0.36 * shade;
                float distanceToDot = length(frac(p) - 0.5);
                half coverage = 1 - smoothstep(radius - width * 0.5, radius + width * 0.5, distanceToDot);
                return lerp(coverage, 3.14159 * radius * radius, smoothstep(0.2, 0.52, width));
            }

            half4 Frag(Surface i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                #if defined(_BLOCK_WAVE)
                    half glow = WaveCut(i.worldPos, normalize(i.normal), WaveSide());
                #endif
                int style = CurrentStyle();
                half3 albedo = tex2D(_MainTex, TRANSFORM_TEX(i.uv, _MainTex)).rgb * _Color.rgb;
                half3 normal = normalize(i.normal);
                // Light each triangle flat while smooth vertex normals keep the outline closed.
                float3 face = cross(ddx(i.worldPos), ddy(i.worldPos));
                face *= rsqrt(max(dot(face, face), 1e-24));
                face *= dot(face, _WorldSpaceCameraPos - i.worldPos) < 0 ? -1 : 1;
                normal = _Facets > 0.5h ? half3(face) : normal;
                half fill = saturate(dot(normal, half3(0.42h, 0.59h, -0.69h)));
                #if defined(_NOIR)
                    // The sun only reaches what faces the player. In a room this lamp takes care of the walls around.
                    float3 toLamp = _Lamp.xyz - i.worldPos;
                    half lamp = saturate(dot(normal, toLamp) * rsqrt(max(dot(toLamp, toLamp), 1e-4))) * _Lamp.w;
                    fill = _Lamp.w > 0 ? lamp : fill;
                #endif
                half3 lightTint = 1;
                #if defined(LIGHTMAP_ON)
                    half3 baked = DecodeLightmap(UNITY_SAMPLE_TEX2D(unity_Lightmap, i.uv.zw));
                    half brightness = Luminance(baked);
                    lightTint = lerp(1, baked / max(brightness, 0.05h), 0.5h);
                    half light = saturate(brightness);
                #else
                    half direct = saturate(dot(normal, _WorldSpaceLightPos0.xyz));
                    half light = saturate(direct * Luminance(_LightColor0.rgb)
                        * UNITY_SHADOW_ATTENUATION(i, i.worldPos));
                    lightTint = lerp(1, _LightColor0.rgb, 0.36h);
                    if (Luminance(_LightColor0.rgb) < 0.001h)
                    {
                        light = fill;
                        lightTint = 1;
                    }
                #endif

                half indirect = fill * _Fill;
                light = max(light, indirect);
                #if defined(_NOIR)
                    half aa = clamp(fwidth(light) * 0.7h, 0.0015h, 0.06h); // light from a lamp fades slowly, its edge is still cut
                #else
                    half aa = clamp(fwidth(light) * 0.5h, 0.008h, 0.06h);
                #endif
                half lit = smoothstep(_Threshold - aa, _Threshold + aa, light);
                half hot = smoothstep(0.83h - aa, 0.83h + aa, light);
                half3 color = albedo * lightTint * (lerp(_Shadow, 0.88h, lit) + 0.34h * hot + indirect * 0.38h);

                #if !defined(_NOIR)
                // A fixed oblique projection works on UV-less floors and walls too.
                float2 p = float2(i.pattern.x + 0.63 * i.pattern.z, i.pattern.y - 0.79 * i.pattern.z);
                UNITY_BRANCH if (style == 0)
                {
                    color *= 1 + _Strength * (1.05 * Paper(p * 113) + 0.35 * Paper(p * 47));
                }
                else if (style == 1)
                {
                    color += albedo * 0.1h * (1 - lit);
                }
                else if (style == 3)
                {
                    float2 stroke = float2(p.x + p.y * 0.63, p.y - p.x * 0.63);
                    stroke.y += 0.016 * sin(13 * stroke.x + 4 * stroke.y);
                    half brush = Paper(stroke * float2(5, 49)) + 0.6 * Paper(stroke * float2(12, 114));
                    color *= 1 + _Strength * (brush * 0.72 + 0.17 * Paper(p * 8));
                    color = lerp(color, albedo * (0.3h + light), 0.19h);
                }
                else if (style == 4)
                {
                    float2 diagonal = float2(p.x + p.y, p.x - p.y) * 15;
                    half dots = Dots(diagonal, 1 - lit * 0.74h);
                    color = lerp(color, _Ink.rgb, dots * _Strength * (1 - lit * 0.87h));
                }
                else
                #endif
                if (style == 5)
                {
                    half3 highlight = albedo * half3(1.38h, 1.13h, 0.87h);
                    highlight += half3(0.33h, 0.2h, 0.08h) * hot;
                    half mid = smoothstep(_Threshold * 0.72h - aa, _Threshold * 0.72h + aa, indirect);
                    color = lerp(lerp(_Ink.rgb, albedo * 0.47h, mid), highlight, lit);
                }

                // Trace the edges of 0..1 panels, skipping collapsed/missing UVs.
                half border = LineWidth(style) * _PanelEdges;
                UNITY_BRANCH if (border > 0)
                {
                    float2 span = fwidth(i.uv.xy);
                    float2 edge = abs(min(i.uv.xy, 1 - i.uv.xy)) / max(span, 1e-7);
                    edge += step(span, 1e-7) * 100;
                    half coverage = saturate(border + 0.5 - min(edge.x, edge.y));
                    color = lerp(color, _Ink.rgb, coverage * (style == 3 ? 0.64h : 1.0h));
                }
                #if defined(_BLOCK_WAVE)
                    color = lerp(color, _WaveColor.rgb, glow);
                #endif
                return half4(color + _EmissionColor.rgb, 1);
            }
            ENDCG
        }

        Pass
        {
            Name "Ink"
            Tags { "LightMode"="Always" }
            Cull Front
            ZWrite [_InkDepth]
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Outline
            #pragma fragment Ink
            #pragma multi_compile_instancing
            #pragma multi_compile _ _BLOCK_WAVE
            #pragma shader_feature_local _NOIR

            struct Stroke
            {
                float4 pos : SV_POSITION;
                half4 color : COLOR0;
                #if defined(_BLOCK_WAVE)
                    half3 normal : TEXCOORD0;
                    float3 worldPos : TEXCOORD1;
                #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Stroke Outline(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Stroke o;
                UNITY_INITIALIZE_OUTPUT(Stroke, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int style = CurrentStyle();
                float width = LineWidth(style);
                if (width <= 0)
                {
                    o.pos = float4(0, 0, 0, 1);
                    return o;
                }
                float2 n = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(v.normal)).xy;
                float2 radial = mul((float3x3)UNITY_MATRIX_MV, v.vertex.xyz).xy;
                radial *= rsqrt(max(dot(radial, radial), 1e-8));
                float2 direction = lerp(n, radial, _CornerJoin);
                direction *= rsqrt(max(dot(direction, direction), 1e-5));
                o.pos = UnityObjectToClipPos(v.vertex);
                direction.y *= _ProjectionParams.x;
                o.pos.xy += direction * (2 * width / _ScreenParams.xy) * o.pos.w;
                o.color = _Ink;
                if (style == 3) o.color.rgb += half3(0.035h, 0.018h, 0.013h);
                #if defined(_BLOCK_WAVE)
                    o.normal = UnityObjectToWorldNormal(v.normal);
                    o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                #endif
                return o;
            }

            half4 Ink(Stroke i) : SV_Target
            {
                #if defined(_BLOCK_WAVE)
                    WaveCut(i.worldPos, normalize(i.normal), WaveSide());
                #endif
                return i.color;
            }
            ENDCG
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Cast
            #pragma fragment Shadow
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing

            struct ShadowData
            {
                V2F_SHADOW_CASTER;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            ShadowData Cast(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                ShadowData o;
                UNITY_INITIALIZE_OUTPUT(ShadowData, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            half4 Shadow(ShadowData i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
