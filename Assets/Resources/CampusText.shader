// UI-only SDF shader for the dynamic atlases created by UiFontProvider.
// The shader name is the contract used by TMP_FontAsset.CreateFontAsset.
Shader "TextMeshPro/Mobile/Distance Field"
{
    Properties
    {
        _MainTex ("Glyphs", 2D) = "white" {}
        _FaceColor ("Color", Color) = (1,1,1,1)
        _FaceDilate ("Dilate", Float) = 0
        _TextureWidth ("Width", Float) = 1024
        _TextureHeight ("Height", Float) = 1024
        _GradientScale ("Padding", Float) = 10
        _WeightNormal ("Normal", Float) = 0
        _WeightBold ("Bold", Float) = .5
        _ScaleRatioA ("Ratio", Float) = 1
        _OutlineWidth ("Outline", Float) = 0
        _OutlineSoftness ("Softness", Float) = 0
        _StencilComp ("Stencil", Float) = 8
        _Stencil ("Id", Float) = 0
        _StencilOp ("Operation", Float) = 0
        _StencilWriteMask ("Write", Float) = 255
        _StencilReadMask ("Read", Float) = 255
        _ColorMask ("Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] ColorMask [_ColorMask]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _FaceColor;
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; float2 scale:TEXCOORD1; fixed4 color:COLOR; };
            struct Varying { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; fixed4 color:COLOR; };
            Varying vert(Vertex i)
            {
                Varying o;
                o.pos=UnityObjectToClipPos(i.pos);
                o.uv=float3(i.uv,i.scale.y<0?.41:.495);
                o.color=i.color*_FaceColor;
                return o;
            }
            fixed4 frag(Varying i):SV_Target
            {
                float d=tex2D(_MainTex,i.uv.xy).a;
                float edge=max(.01,.53*fwidth(d));
                return fixed4(i.color.rgb,i.color.a*smoothstep(i.uv.z-edge,i.uv.z+edge,d));
            }
            ENDCG
        }
    }
}
