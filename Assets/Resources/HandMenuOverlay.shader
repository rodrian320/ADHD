Shader "ClassroomPrototype/HandMenuOverlay"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Shading ("Hand shading", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay+100" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Back ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Attributes
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            fixed4 _Color;
            float _Shading;
            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.vertex = UnityObjectToClipPos(input.vertex);
                float light = .65 + .35 * saturate(dot(UnityObjectToWorldNormal(input.normal), normalize(float3(.3, .8, -.5))));
                // Meshes need not supply vertex colors; only the line uses them.
                output.color = _Color * lerp(input.color, fixed4(light, light, light, 1), _Shading);
                return output;
            }
            fixed4 frag(Varyings input) : SV_Target { return input.color; }
            ENDCG
        }
    }
}
