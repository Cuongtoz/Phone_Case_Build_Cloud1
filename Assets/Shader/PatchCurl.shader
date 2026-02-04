Shader "Custom/SimpleCurl"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Curl ("Curl Amount", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Curl;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;

                // ----- vị trí local của quad (-0.5..0.5) -----
                float3 p = v.vertex.xyz;

                // mép phải (x = 0.5) sẽ là nơi bắt đầu cuộn
                float edge = 0.5;

                // t: 0 ở mép, 1 ở phía bên trái
                float t = saturate((edge - p.x) / 1.0);

                // góc xoay tối đa ~ 180 độ
                float angle = _Curl * t * 3.14159265;

                // chuyển sang local quanh mép
                float3 local;
                local.x = p.x - edge;
                local.y = p.y;
                local.z = p.z;

                float s = sin(angle);
                float c = cos(angle);

                float3 r;
                r.x = local.x * c;
                r.z = -local.x * s;   // cuộn về -Z
                r.y = local.y;

                // trả lại vị trí world-space của miếng
                p.x = r.x + edge;
                p.y = r.y;
                p.z = r.z;

                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.uv  = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return tex2D(_MainTex, i.uv);
            }
            ENDCG
        }
    }
}
