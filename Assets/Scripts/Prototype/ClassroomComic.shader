Shader "Classroom/Comic Look"
{
    Properties
    {
        _Strength ("Effect strength", Range(0,1)) = .75
        _InkStrength ("Ink strength", Range(0,1)) = .55
        _LineWidth ("Line width", Range(.5,2)) = 1
        _ShadingBands ("Shading bands", Range(0,1)) = .35
        _Saturation ("Color saturation", Range(1,1.3)) = 1.08
        _Warmth ("Warmth", Range(0,1)) = .5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Comic"
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Strength, _InkStrength, _LineWidth, _ShadingBands, _Saturation;
                float _Warmth;
            CBUFFER_END
            float Lightness(float3 c) { return dot(c, float3(.2126,.7152,.0722)); }
            float DepthAt(float2 uv) { return LinearEyeDepth(SampleSceneDepth(saturate(uv)), _ZBufferParams); }
            float LightAt(float2 uv) { float y=Lightness(SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv).rgb); return y/(1+y); }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv=input.texcoord;
                half4 source=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv);
                float depth=DepthAt(uv);
                if(depth > _ProjectionParams.z*.99) return source;
                float3 baseColor=source.rgb;
                // Warm grading is part of the single Comic preset.
                {
                    float luminance=max(.0001,Lightness(source.rgb));
                    float tone=luminance/(1+luminance);
                    float highlights=smoothstep(.18,.65,tone);
                    // Keep blue/teal accents distinct; warm neutral surfaces more strongly.
                    float cool=saturate((source.b-source.r)*2.5);
                    float3 shadowTint=float3(1.025,.985,.95);
                    float3 lightTint=float3(1.10,1.035,.87);
                    float3 tint=lerp(shadowTint,lightTint,highlights);
                    float3 graded=source.rgb*lerp(float3(1,1,1),tint,_Warmth*(1-cool*.7));
                    // A restrained contrast curve keeps contact shadows and protects whites.
                    float contrast=lerp(.94,1.035,smoothstep(.06,.42,tone));
                    graded*=contrast;
                    graded=lerp(Lightness(graded).xxx,graded,1.025);
                    baseColor=graded;

                }
                float2 px=_BlitTexture_TexelSize.xy*_LineWidth;
                float d0=DepthAt(uv+float2(px.x,0)), d1=DepthAt(uv-float2(px.x,0));
                float d2=DepthAt(uv+float2(0,px.y)), d3=DepthAt(uv-float2(0,px.y));
                float edge=max(max(abs(d0-depth),abs(d1-depth)),max(abs(d2-depth),abs(d3-depth)))/max(depth,.1);
                float outlines=smoothstep(.008,.03,edge);
                float details=abs(LightAt(uv+float2(px.x,0))-LightAt(uv-float2(px.x,0)))
                    +abs(LightAt(uv+float2(0,px.y))-LightAt(uv-float2(0,px.y)));
                float ink=max(outlines,smoothstep(.12,.30,details)*.42);
                // Distant landscape keeps atmospheric depth instead of dense ink noise.
                float distanceFade=smoothstep(25,85,depth);
                ink*=lerp(1,.12,distanceFade);
                float y=max(.0001,Lightness(baseColor));
                // Soft luminance bands retain hue, skin texture and HDR highlights.
                float perceptual=sqrt(y/(1+y));
                float steps=perceptual*9;
                // Broader, pixel-aware transitions reduce shimmer at moving shadow boundaries.
                float transition=max(.38,min(.5,fwidth(steps)));
                float band=(floor(steps)+smoothstep(.5-transition,.5+transition,frac(steps)))/9;
                float q=lerp(perceptual,band,_ShadingBands*lerp(1,.15,distanceFade));
                q=min(q,.97);float targetY=q*q/max(.01,1-q*q);
                float3 color=baseColor*clamp(targetY/y,.72,1.25);
                color=lerp(Lightness(color).xxx,color,_Saturation);
                float3 inkColor=float3(.025,.019,.017);
                color=lerp(color,inkColor,ink*_InkStrength);
                return half4(lerp(source.rgb,max(0,color),_Strength),source.a);
            }
            ENDHLSL
        }
    }
}



