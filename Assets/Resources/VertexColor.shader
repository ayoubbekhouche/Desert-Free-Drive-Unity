Shader "DesertDrive/VertexColor"
{
    Properties { _MainTex ("Texture", 2D) = "white" {}
        _OffsetFactor ("Offset Factor", Float) = 0
        _OffsetUnits ("Offset Units", Float) = 0
        _Color ("Tint", Color) = (1,1,1,1)
        _Specular ("Specular", Range(0,1)) = 0.08
        _Gloss ("Gloss", Range(0,1)) = 0.35 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Offset [_OffsetFactor], [_OffsetUnits]
        LOD 100
        CGPROGRAM
        #pragma surface surf BlinnPhong
        #pragma target 3.0
        sampler2D _MainTex; fixed4 _Color; half _Specular; half _Gloss;
        struct Input { float4 color : COLOR; float2 uv_MainTex; };
        void surf(Input IN, inout SurfaceOutput o)
        {
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb * IN.color.rgb * _Color.rgb;
            o.Specular = _Specular;
            o.Gloss = _Gloss;
            o.Alpha = IN.color.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
