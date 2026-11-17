Shader "Knitted/RewardMaterial"
{
    Properties
    {
        _MainTex ("Base", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _ORM ("ORM", 2D) = "white" {}
        _YarnA ("Yarn primary", Color) = (1,1,1,1)
        _YarnB ("Yarn secondary", Color) = (1,1,1,1)
        _Look ("Yarn style", Float) = 0
        _Opacity ("Opacity", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _ORM;
        fixed4 _YarnA, _YarnB;
        float _Look, _Opacity;
        struct Input { float2 uv_MainTex; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            clip(_Opacity - .12);
            float2 uv = IN.uv_MainTex;
            fixed4 base = tex2D(_MainTex, uv);
            fixed3 orm = tex2D(_ORM, uv).rgb;
            bool yarn = uv.x >= .625 && uv.x < .875;
            if (yarn)
            {
                fixed3 tint = uv.x < .75 ? _YarnA.rgb : _YarnB.rgb;
                if (_Look > 2.5)
                {
                    float h = frac(uv.y * 1.5);
                    tint *= saturate(abs(frac(h + float3(0, .66667, .33333)) * 6 - 3) - 1) * .45 + .55;
                }
                base.rgb = base.rgb * tint * .88;
                if (_Look > 1.5 && _Look < 2.5)
                {
                    float speck = step(.988, frac(sin(dot(floor(uv*1024),float2(12.9898,78.233))) * 43758.5453));
                    base.rgb = lerp(base.rgb, min(1,base.rgb + .22),speck);
                }
            }
            o.Albedo = base.rgb;
            o.Normal = UnpackNormal(tex2D(_BumpMap, uv));
            o.Occlusion = yarn ? orm.r * .86 : orm.r;
            o.Smoothness = yarn ? .12 : min(.44, 1 - orm.g);
            o.Metallic = yarn ? 0 : orm.b * .65;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
