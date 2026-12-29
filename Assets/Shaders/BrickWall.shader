// The tower's walls. Each brick shows one of three painted versions: dark, lit, or lit with edges (Art Bible: Lantern Heat).
// The picture holds these three for every floor of the tower. WallLight picks floor and version per brick, so light always moves in whole bricks and never blends.
Shader "EmberHook/BrickWall"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [NoScaleOffset] _Bricks ("Dark, lit and edged tiles of each floor, bottom to top", 2D) = "black" {}
        [Toggle] _Side ("Side wall, moves with the tower", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Bricks);
            TEXTURE2D(_BrickLevels);   // one texel per brick, set by WallLight
            float4 _BrickLevelsOrigin; // the brick in the texture's first texel: xy = back wall, zw = side walls
            float _BackWallShift;      // art pixels
            float _Side;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 worldPx : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionHCS = TransformWorldToHClip(world);
                output.worldPx = world.xy * 16.0;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Matches BrickLight: 20 x 10 px bricks, every other row shifted by half a brick
                float2 px = floor(input.worldPx - float2(0.0, _Side > 0.5 ? 0.0 : _BackWallShift) + 0.001);
                float row = floor(px.y / 10.0);
                float shift = 10.0 * (row - 2.0 * floor(row / 2.0));
                float2 brick = float2(floor((px.x + shift) / 20.0), row);
                float level = round(LOAD_TEXTURE2D(_BrickLevels, int2(brick - (_Side > 0.5 ? _BrickLevelsOrigin.zw : _BrickLevelsOrigin.xy))).r * 255.0);
                float2 tile = px - floor(px / float2(40.0, 20.0)) * float2(40.0, 20.0);
                return half4(LOAD_TEXTURE2D(_Bricks, int2(tile.x, tile.y + 20.0 * level)).rgb, 1);
            }
            ENDHLSL
        }
    }
}
