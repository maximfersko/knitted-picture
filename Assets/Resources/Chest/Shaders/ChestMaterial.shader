Shader "Knitted/ChestMaterial"
{
    Properties
    {
        _MainTex ("Base", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _ORM ("ORM", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 150
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _ORM;
        struct Input { float2 uv_MainTex; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 color = tex2D(_MainTex, IN.uv_MainTex);
            fixed3 orm = tex2D(_ORM, IN.uv_MainTex).rgb;
            o.Albedo = color.rgb;
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            o.Occlusion = orm.r;
            o.Smoothness = 1 - orm.g;
            o.Metallic = orm.b;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
