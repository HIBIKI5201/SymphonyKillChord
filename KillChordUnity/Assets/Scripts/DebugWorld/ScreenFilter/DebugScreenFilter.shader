// 確認用に、描き終わった画面全体の明るさと彩度を変えるシェーダー。開発ビルドとエディタだけで使う。
Shader "Hidden/KillChord/DebugScreenFilter"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Brightness ("Brightness", Float) = 1
        _Saturation ("Saturation", Float) = 1
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Brightness;
            float _Saturation;

            v2f_img Vert(appdata_img input)
            {
                v2f_img output;
                output.pos = UnityObjectToClipPos(input.vertex);
                output.uv = TRANSFORM_TEX(input.texcoord, _MainTex);
                return output;
            }

            fixed4 Frag(v2f_img input) : SV_Target
            {
                float3 color = tex2D(_MainTex, input.uv).rgb;
                float luminance = Luminance(color);
                color = lerp(luminance.xxx, color, _Saturation) * _Brightness;
                return fixed4(color, 1);
            }
            ENDHLSL
        }
    }
}
