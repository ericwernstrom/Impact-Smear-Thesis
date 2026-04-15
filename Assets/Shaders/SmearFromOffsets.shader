Shader "Custom/SmearUnlit"
{
    Properties
    {
        _Color ("Main Color", Color) = (0.8, 0.2, 0.2, 1)
        _MainTex ("Base Texture", 2D) = "white" {}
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
            #pragma target 5.0

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                uint id : SV_VertexID;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            StructuredBuffer<float3> _DeformedVertices;

            sampler2D _MainTex; // actual image
            float4 _MainTex_ST; // tiling and offset
            float4 _Color;

            v2f vert (appdata v)
            {
                v2f o;
                
                // Read the stretched position from the Compute Shader
                float3 newPos = _DeformedVertices[v.id];
                
                // Convert to screen space
                o.pos = UnityObjectToClipPos(float4(newPos, 1.0));

                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv) * _Color;
                return col;
            }
            ENDCG
        }
    }
}