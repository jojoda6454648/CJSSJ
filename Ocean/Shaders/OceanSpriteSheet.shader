// TinySwod / Ocean Sprite Sheet
// Plays the EXISTING unpacked sprite sheets directly on a quad (no manual slicing):
//   Foam.png 8 frames, Rocks_01..04.png 8 frames, Water_FlatGround_#1..4 12 frames.
// Set _FPS <= 0 to show a static crop from an atlas (used for the sample island tile).
// Per-instance phase can be set with MaterialPropertyBlock via _FrameOffset.
Shader "TinySwod/Ocean Sprite Sheet"
{
    Properties
    {
        _MainTex ("Sprite Sheet", 2D) = "white" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Columns ("Columns", Float) = 8
        _Rows ("Rows", Float) = 1
        _FrameCount ("Frame Count", Float) = 8
        _FPS ("FPS (<=0 = static crop)", Float) = 8
        _StaticFrame ("Static Frame", Float) = 0
        _FrameOffset ("Frame Offset", Float) = 0
        _CropU ("Crop U (left,right)", Vector) = (0, 1, 0, 0)
        _CropV ("Crop V (top,bottom)", Vector) = (0, 1, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Tint;
            float _Columns;
            float _Rows;
            float _FrameCount;
            float _FPS;
            float _StaticFrame;
            float _FrameOffset;
            float4 _CropU;
            float4 _CropV;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float frame = (_FPS <= 0.0)
                    ? _StaticFrame
                    : floor(fmod(floor(_Time.y * _FPS + _FrameOffset), max(_FrameCount, 1.0)));
                float col = fmod(frame, max(_Columns, 1.0));
                float row = floor(frame / max(_Columns, 1.0));
                float cu = lerp(_CropU.x, _CropU.y, i.uv.x);
                float cvTopDown = lerp(_CropV.y, _CropV.x, i.uv.y);
                float2 uv = float2(
                    (col + cu) / max(_Columns, 1.0),
                    1.0 - (row + cvTopDown) / max(_Rows, 1.0));
                return tex2D(_MainTex, uv) * _Tint;
            }
            ENDCG
        }
    }
}
