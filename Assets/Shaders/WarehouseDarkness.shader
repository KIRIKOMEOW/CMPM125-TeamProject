Shader "NightShift/WarehouseDarkness"
{
    Properties
    {
        _DarkColor ("Darkness Color", Color) = (0.025, 0.035, 0.08, 1)
        _Darkness ("Ambient Darkness", Range(0, 1)) = 0.75
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 vertex : SV_POSITION; float2 worldPos : TEXCOORD0; };
            float4 _DarkColor, _PlayerPos, _AimDirection;
            float _Darkness, _FlashlightRange, _FlashlightAngle;
            float _FlashlightStrength, _PlayerGlowRadius, _FlashlightEnabled;
            float _ShadowSoftness;
            int _FlashlightRayCount;
            // Four distances packed into each vector, up to 256 rays.
            float4 _FlashlightDistances[64];
            int _LightCount;
            float4 _LightPositions[64], _LightData[64];

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            float RayDistance(int index)
            {
                int group = index / 4;
                int channel = index - group * 4;
                float4 distances = _FlashlightDistances[group];
                return distances[channel];
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 offset = i.worldPos - _PlayerPos.xy;
                float d = length(offset);
                float2 direction = offset / max(d, 0.0001);
                float angleDot = clamp(dot(direction, _AimDirection.xy), -1.0, 1.0);
                float playerGlow = 1.0 - smoothstep(0.0, max(_PlayerGlowRadius, 0.001), d);
                float outerAngle = cos(radians(_FlashlightAngle * 0.5));
                float innerAngle = cos(radians(_FlashlightAngle * 0.35));
                float cone = smoothstep(outerAngle, innerAngle, angleDot);
                float distanceFade = 1.0 - smoothstep(_FlashlightRange * 0.25, _FlashlightRange, d);
                float flashlight = 0.0;

                if (_FlashlightEnabled > 0.5 && cone > 0.0 && d < _FlashlightRange && _FlashlightRayCount >= 2)
                {
                    float crossValue = _AimDirection.x * direction.y - _AimDirection.y * direction.x;
                    float signedAngle = degrees(atan2(crossValue, angleDot));
                    float rayPosition = saturate(signedAngle / max(_FlashlightAngle, 0.001) + 0.5) * (_FlashlightRayCount - 1);
                    int rayA = (int)floor(rayPosition);
                    int rayB = min(rayA + 1, _FlashlightRayCount - 1);
                    float a = RayDistance(rayA);
                    float b = RayDistance(rayB);
                    // Conservative sampling at discontinuities reduces leaks around corners.
                    float blockedDistance = abs(a - b) > 0.25 ? min(a, b) : lerp(a, b, frac(rayPosition));
                    float shadowMask = 1.0 - smoothstep(blockedDistance - max(_ShadowSoftness, 0.001), blockedDistance, d);
                    flashlight = cone * distanceFade * shadowMask * _FlashlightStrength;
                }

                float illumination = max(flashlight, playerGlow * 0.8);
                for (int index = 0; index < _LightCount; index++)
                {
                    float2 lightOffset = i.worldPos - _LightPositions[index].xy;
                    float2 radius = max(_LightData[index].xy, 0.01);
                    float falloff = 1.0 - smoothstep(0.0, 1.0, length(lightOffset / radius));
                    illumination = max(illumination, falloff * _LightData[index].z);
                }
                return float4(_DarkColor.rgb, _Darkness * (1.0 - saturate(illumination)));
            }
            ENDCG
        }
    }
}
