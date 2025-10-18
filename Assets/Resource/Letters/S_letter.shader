Shader "Custom/S_letter"
{
    Properties
    {
        [Enum(Opaque,0,Cutout,1,Fade,2,Transparent,3)] 
        _RenderingMode ("Rendering Mode", Float) = 0
        _Color ("Color", Color) = (1,1,1,1)
        [HDR]_OutlineColor ("OutlineColor", Color) = (1,1,1,1)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _DissolveTex ("DissovleNoise (RGB)", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.0
        _dissolve ("dissolve", Range(-1,1)) = 1.0

        _Cutoff ("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        _OutlineThickness ("OutlineThickness", Range(0.0, 1.0)) = 0.4
    }
    SubShader
    {
        Tags {             "RenderType"="Opaque" 
            "Queue"="Geometry" }
        LOD 200

        CGPROGRAM
        // Physically based Standard lighting model, and enable shadows on all light types
        #pragma surface surf Standard alpha:fade

        // Use shader model 3.0 target, to get nicer looking lighting
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _DissolveTex;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_DissolveTex;
        };

        half _Glossiness;
        half _Metallic;
        half _dissolve;
        fixed4 _Color;
        fixed4 _OutlineColor;
        float _RenderingMode;
        fixed _Cutoff;
        fixed _OutlineThickness;

        // Add instancing support for this shader. You need to check 'Enable Instancing' on materials that use the shader.
        // See https://docs.unity3d.com/Manual/GPUInstancing.html for more information about instancing.
        // #pragma instancing_options assumeuniformscaling
        UNITY_INSTANCING_BUFFER_START(Props)
            // put more per-instance properties here
        UNITY_INSTANCING_BUFFER_END(Props)

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // Albedo comes from a texture tinted by color
            fixed4 c = tex2D (_MainTex, IN.uv_MainTex) * _Color;
            fixed4 d = tex2D (_DissolveTex, IN.uv_DissolveTex);
            float diss = step( .5f,d.r + _dissolve);
            float diss2 = step(  _OutlineThickness,d.r + _dissolve);
            float4 Outline = (diss2-diss) * _OutlineColor;
            o.Albedo = c.rgb + Outline;
            // Metallic and smoothness come from slider variables
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = saturate( c.a*diss2);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
