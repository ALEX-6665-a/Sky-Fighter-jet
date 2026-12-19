Shader "KongTian/FighterHull"
{
    Properties { _Flash ("Hit flash", Color) = (1,1,1,0) }
    SubShader
    {
        // Follow the sprite sorting order while retaining depth between hull panels.
        Tags { "Queue"="Transparent" "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Flash;
            struct Output { float4 pos : SV_POSITION; float3 rgb : TEXCOORD0; };
            Output vert(appdata_full v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 n = UnityObjectToWorldNormal(v.normal);
                float3 light = normalize(float3(-0.65, 0.7, -0.8));
                float diffuse = saturate(dot(n, light));
                float shine = pow(saturate(dot(n, normalize(light + float3(0,0,-1)))), 18);
                float3 lit = v.color.rgb * (0.42 + 0.78 * diffuse) + shine * 0.32;
                // Engine cores and luminous stripes use zero alpha as an emissive flag.
                o.rgb = lerp(v.color.rgb * 1.4, lit, v.color.a);
                #ifndef UNITY_COLORSPACE_GAMMA
                o.rgb = GammaToLinearSpace(o.rgb);
                #endif
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                return fixed4(lerp(i.rgb, _Flash.rgb, _Flash.a), 1);
            }
            ENDCG
        }
    }
}
