Shader "DesertDrive/Dust"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        LOD 100
        Pass
        {
        Fog { Mode Off }
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        sampler2D _MainTex; fixed4 _Color;
        struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
        struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
        v2f vert(appdata v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.color = v.color;
            o.uv = v.uv;
            return o;
        }
        fixed4 frag(v2f i) : SV_Target
        {
            float2 d = i.uv - 0.5;
            float falloff = saturate(1.0 - dot(d, d) * 4.0);
            fixed4 c = tex2D(_MainTex, i.uv) * i.color * _Color;
            c.a *= falloff * falloff;
            return c;
        }
        ENDCG
        }
    }
    FallBack "Diffuse"
}
