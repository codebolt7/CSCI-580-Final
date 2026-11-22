Shader "Custom/Clouds"
{
    Properties
    {
        _DensityTexture ("Density Texture", 3D) = "" {}
        _CloudColor ("Cloud Color", Color) = (1, 1, 1, 1)
        _WindSpeed ("Wind Speed", Vector) = (0,0,0)
        
        _CloudThreshold ("Cloud Threshold", Float) = 0.5
        _ExtinctionCoefficient ("ExtinctionCoefficient", Float) = 2.0
        _DensityMultiplier ("Density Multiplier", Float) = 1.0
        
        _StepSize ("Step Size", Float) = 0.02
        _MaxSteps ("Max Steps", Int) = 200
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }

        Pass
        {
            Name "Clouds"

            Tags { "LightMode" = "SRPDefaultUnlit" }

            Blend One OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE3D(_DensityTexture);
            SAMPLER(sampler_DensityTexture);

            CBUFFER_START(UnityPerMaterial)
                float4 _CloudColor;
                float3 _WindSpeed;
            
                float _CloudThreshold;
                float _ExtinctionCoefficient;
                float _DensityMultiplier;
            
                float _StepSize;
                float _MaxSteps;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionOS = input.positionOS.xyz;

                return output;
            }

            bool IntersectBox(float3 rayOrigin, float3 rayDir, out float maxOfMins, out float minOfMaxs)
            {
                float3 mins = float3(-0.5, -0.5, -0.5);
                float3 maxs = float3( 0.5,  0.5,  0.5);

                // intersection points; solve for t in Point equation
                float3 t0 = (mins - rayOrigin) / rayDir;
                float3 t1 = (maxs - rayOrigin) / rayDir;

                // for range checking (order intersection points)
                float3 tMin = min(t0, t1);
                float3 tMax = max(t0, t1);

                maxOfMins = max(max(tMin.x, tMin.y), tMin.z);
                minOfMaxs = min(min(tMax.x, tMax.y), tMax.z);

                return minOfMaxs > max(maxOfMins, 0.0);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 rayOrigin = TransformWorldToObject(_WorldSpaceCameraPos);
                float3 rayDir = normalize(input.positionOS - rayOrigin);

                float t0;
                float t1;

                if (!IntersectBox(rayOrigin,rayDir,t0,t1)) discard; // don't render non-intersects

                float distance = max(t0, 0.0);  // from light to box
                // transmittance: amount of light allowed to pass through the medium
                float transmittance = 1.0;  // to start ALL light passes through; decreases along ray until opaque
                float3 cloudColor = float3(0, 0, 0);

                [loop]
                for (int i = 0; i < _MaxSteps; i++)
                {
                    if (distance >= t1 || transmittance < 0.01) break;

                    float3 position = rayOrigin + rayDir * distance;
                    float3 uv = position + 0.5; // to tex coords ([0,1] range)
                    uv += (_WindSpeed * _Time.x);   // scrolling texture
                    
                    float density = SAMPLE_TEXTURE3D(_DensityTexture,sampler_DensityTexture,uv).r;
                    density = max(0.0, density - _CloudThreshold);
                    density *= _DensityMultiplier;

                    // beer-lammie
                    float transmittance_delta = exp(-density * _ExtinctionCoefficient * _StepSize);
                    float opacity = 1.0 - transmittance_delta;

                    cloudColor += transmittance * opacity * _CloudColor.rgb;
                    transmittance *= transmittance_delta; // reduce allowable light pass-through at each step
                    distance += _StepSize;  // march
                }

                float a = 1.0 - transmittance;

                return half4(cloudColor, a);
            }

            ENDHLSL
        }
    }
}
