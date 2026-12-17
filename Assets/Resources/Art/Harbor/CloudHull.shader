Shader "FerryPop/Cloud Hull"
{
    Properties
    {
        [PerRendererData] _MainTex ("Airship", 2D) = "white" {}
        _Face ("Inner edge and shadow", 2D) = "black" {}
        _Hull ("Hull canvas rectangle", Vector) = (-3,169,906,1200)
        _Area ("Contour canvas rectangle", Vector) = (0,450,900,900)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Face;
            float4 _Hull, _Area;

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                fixed4 art = tex2D(_MainTex, i.uv);
                float2 p = _Hull.xy + float2(i.uv.x, 1-i.uv.y)*_Hull.zw;

                // Follow the inside arc of the existing stern. Keep the outer
                // paint and rivets intact, replacing only the old inner bevel.
                float side = min(p.x, 900-p.x);
                float2 corner = max(float2(158-side, p.y-1206), 0);
                float len = length(corner);
                float old = len - 86;
                float2 normal = corner / max(1,len);
                float blend = (1-smoothstep(8,21,old-4*normal.y))*smoothstep(476,512,p.y);

                // Borrow clean deck colour just inside the old contact shadow
                // so even very narrow or asymmetric insets have a single edge.
                float2 direction = normal*float2(p.x<450 ? 1 : -1, -1);
                float2 deck = p + direction * max(0,old+30);
                float2 uv = (deck - _Hull.xy)/_Hull.zw;
                fixed3 floorColor = tex2D(_MainTex, float2(uv.x,1-uv.y)).rgb;
                fixed4 face = tex2D(_Face, (p-_Area.xy)/_Area.zw);
                fixed3 paint = lerp(floorColor,face.rgb,face.a);
                art.rgb = lerp(art.rgb,paint,blend);
                return art * i.color;
            }
            ENDCG
        }
    }
}
