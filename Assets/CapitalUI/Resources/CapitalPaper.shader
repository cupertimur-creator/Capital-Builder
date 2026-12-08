Shader "Capital Builder/Paper"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Ink ("Paper", Color) = (0.0431, 0.0667, 0.1255, 1)
        _Motion ("Sky motion", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct ScreenVertex { float4 position : SV_POSITION; float4 screen : TEXCOORD0; };
            float4 _Ink;
            float _Motion;

            ScreenVertex vert(float4 vertex : POSITION)
            {
                ScreenVertex o;
                o.position = UnityObjectToClipPos(vertex);
                o.screen = ComputeScreenPos(o.position);
                return o;
            }

            float lightField(float2 uv, float2 center, float2 falloff)
            {
                float2 d = (uv - center) * falloff;
                return exp2(-dot(d, d));
            }

            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1,311.7))) * 43758.54);
            }

            half4 frag(ScreenVertex i) : SV_Target
            {
                float2 uv = i.screen.xy / i.screen.w;
                float3 base = _Ink.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    base = LinearToGammaSpace(base);
                #endif
                float t = _Time.y * _Motion;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                base += float3(.045,.17,.19) * lightField(uv,float2(.72,.49),float2(2.4,2.8));
                base += float3(.10,.055,.10) * lightField(uv,float2(.32,.33),float2(2.1,5));
                // Thin curtains of northern light; the sky is painted live behind the Canvas.
                float arc = .45 + .16*sin(uv.x*4.3 + .28*sin(t*.09)) + uv.x*.23;
                float sweep = saturate((uv.y-arc)*5);
                base += float3(.024,.13,.105) * exp2(-abs(uv.y-arc)*10)
                    * (.5+.5*sin(uv.x*19+t*.12)) * (1-sweep);
                float2 sky = uv * float2(aspect,1);
                float2 cell = sky*32;
                float seed = hash(floor(cell));
                float star = length(frac(cell)-float2(.18+.64*seed,.16+.68*hash(floor(cell)+7)));
                base += float3(.59,.53,.35) * (1-smoothstep(.011,.049,star))
                    * step(.74,seed) * smoothstep(.3,.55,uv.y) * (.8+.2*sin(t+seed*22));
                float2 moon = (uv-float2(.83,.78))*float2(aspect,1);
                float disc = 1-smoothstep(.051,.052,length(moon));
                float shade = smoothstep(.039,.065,length(moon-float2(-.021,.014)));
                base += float3(.65,.50,.27)*disc*(.25+.75*shade);
                base += float3(.13,.105,.055)*exp2(-length(moon)*17);
                // Successive mountain ridges end in a dark, broken skyline.
                float ridge = .23+.077*sin(uv.x*7)+.031*sin(uv.x*18+.4)+.011*sin(uv.x*47);
                base = lerp(base,float3(.088,.17,.22),1-smoothstep(ridge,ridge+.002,uv.y));
                float nearRidge = .145+.05*sin(uv.x*9+2)+.023*sin(uv.x*21);
                base = lerp(base,float3(.061,.115,.167),1-smoothstep(nearRidge,nearRidge+.002,uv.y));
                float city = .045+.055*hash(float2(floor(sky.x*83),3));
                base = lerp(base,float3(.044,.075,.117),1-smoothstep(city,city+.001,uv.y));
                base *= .82+.18*lightField(uv,float2(.55,.45),float2(1.7,1.3));
                float grain = frac(52.9829189 * frac(dot(floor(i.position.xy), float2(.06711056,.00583715))));
                base += (grain - .5) / 255.0;
                #ifndef UNITY_COLORSPACE_GAMMA
                    base = GammaToLinearSpace(base);
                #endif
                return half4(base, 1);
            }
            ENDCG
        }
    }
}
