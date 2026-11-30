// See-through version of LowPoly: Devour fades buildings and trees that stand between the camera and your snake.
// Alpha comes from the (instanced) _Color tint.
Shader "Snake3D/LowPolyFade"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,0.3)
        _Emission ("Emission", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 150
        Cull Back
        ZWrite Off

        CGPROGRAM
        #pragma surface surf Lambert alpha:fade
        #pragma target 3.0
        #pragma multi_compile_instancing

        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
            UNITY_DEFINE_INSTANCED_PROP(half, _Emission)
        UNITY_INSTANCING_BUFFER_END(Props)

        struct Input
        {
            float4 color : COLOR;
        };

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
            half em = UNITY_ACCESS_INSTANCED_PROP(Props, _Emission);
            fixed3 c = IN.color.rgb * tint.rgb;
            o.Albedo = c;
            o.Emission = c * em;
            o.Alpha = tint.a;
        }
        ENDCG
    }
    Fallback "Transparent/Diffuse"
}
