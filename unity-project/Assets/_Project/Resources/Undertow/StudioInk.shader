Shader "Undertow/StudioInk"
{
    Properties { [PerRendererData] _MainTex ("Studio", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input {float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR;};
            struct Varying {float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR;};
            sampler2D _MainTex;
            Varying vert(Input v)
            {
                Varying o;
                o.clip=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.color=v.color;
                return o;
            }
            float4 frag(Varying i) : SV_Target
            {
                float3 ink=tex2D(_MainTex,i.uv).rgb;
                float light=dot(ink,float3(.2126,.7152,.0722));
                return float4(ink*i.color.rgb,i.color.a*smoothstep(.018,.135,light));
            }
            ENDHLSL
        }
    }
}
