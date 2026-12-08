Shader "CampusRush/RouteFlow"
{
    Properties { _MainTex ("Dash", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _InvLength;
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            Output vert(Vertex v)
            {
                Output o;
                o.pos=UnityObjectToClipPos(v.pos);
                // Tile mode supplies distance in world units.
                v.uv.x *= _InvLength;
                o.uv=TRANSFORM_TEX(v.uv,_MainTex);
                o.color=v.color;
                return o;
            }
            fixed4 frag(Output i):SV_Target { return tex2D(_MainTex,i.uv)*i.color; }
            ENDCG
        }
    }
}
