// Draws a 3D model (the AnimeBoy mage) with its picture, and fills it with red from the feet up as he
// loses health, the same way the Health Fill shader does for sprites.
// CharacterLooks sets Fill Level (a height in the world) every frame:
//   everything on the model below that height is drawn red, everything above looks normal.
Shader "Dragons Toll/Model Health Fill"
{
    Properties
    {
        _BaseMap ("Picture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _FillColor ("Fill Color", Color) = (0.9, 0.08, 0.08, 1)
        _FillStrength ("Fill Strength", Range(0, 1)) = 0.85
        _FillLevel ("Fill Level (world height)", Float) = -10000
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull Back
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _BaseMap;
            float4 _BaseMap_ST;
            fixed4 _BaseColor;
            fixed4 _FillColor;
            float _FillStrength;
            float _FillLevel;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float worldHeight : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.worldHeight = mul(unity_ObjectToWorld, v.vertex).y;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 picture = tex2D(_BaseMap, i.uv) * _BaseColor;
                if (i.worldHeight < _FillLevel)
                {
                    // keep a little of the picture's light and dark so he still looks like himself
                    float brightness = dot(picture.rgb, float3(0.3, 0.59, 0.11));
                    fixed3 red = _FillColor.rgb * (0.6 + 0.8 * brightness);
                    picture.rgb = lerp(picture.rgb, red, _FillStrength);
                }
                picture.a = 1;
                return picture;
            }
            ENDCG
        }
    }
}
