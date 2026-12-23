Shader "LatarBelakang/VertexColorLit"
{
    // Shader untuk padi 3D hasil import ulang ENV_ModulSawah.fbx.
    // Material Blender padi memakai vertex color (atribut "Col") sebagai Base Color,
    // sedangkan shader Standard Unity mengabaikan vertex color. Shader ini meniru
    // Principled BSDF sederhana: albedo = vertex color * tint, double-sided.
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.3
        _Metallic ("Metallic", Range(0,1)) = 0
        _VertexColorGamma ("Vertex Color Gamma", Range(0.2, 3)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200
        Cull [_Cull]

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        struct Input
        {
            float4 color : COLOR;
        };

        half _Glossiness;
        half _Metallic;
        float _VertexColorGamma;
        fixed4 _Color;

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // Vertex color dari FBX/Unity tersimpan sebagai sRGB (sudah diukur),
            // jadi dikonversi dulu ke linear sebelum dipakai sebagai albedo.
            float3 c = saturate(IN.color.rgb);
            c = GammaToLinearSpace(c);
            c = pow(c, _VertexColorGamma);
            o.Albedo = c * _Color.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
