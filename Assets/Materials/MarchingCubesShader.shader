// This shader fills the mesh shape with a color predefined in the code.
Shader "Custom/MarchingCubes"
{
    // The properties block of the Unity shader. In this example this block is empty
    // because the output color is predefined in the fragment shader code.
    Properties
    { 
        HumidityValue ("Humidity Value", Float) = 0.0
        _HumidityTexture ("Humidity Texture", 3D) = "" {}
        _CloudShadowTexture ("Cloud Shadow Texture", 2D) = "" {}
        [HideInInspector] _Cull ("Cull", Float) = 2
    }

    // The SubShader block containing the Shader code. 
    SubShader
    {
        // SubShader Tags define when and under which conditions a SubShader block or
        // a pass is executed.
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            // The HLSL code block. Unity SRP uses the HLSL language.
            HLSLPROGRAM
            // This line defines the name of the vertex shader. 
            #pragma vertex vert
            // This line defines the name of the fragment shader. 
            #pragma fragment frag

            float HumidityValue;

            // The Core.hlsl file contains definitions of frequently used HLSL
            // macros and functions, and also contains #include references to other
            // HLSL files (for example, Common.hlsl, SpaceTransforms.hlsl, etc.).
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"            
            #define _SPECULAR_COLOR 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE3D(_HumidityTexture);
            SAMPLER(sampler_HumidityTexture);
            float4 _HumidityTextureSize;
            TEXTURE2D(_CloudShadowTexture);
            SAMPLER(sampler_CloudShadowTexture);
            float4x4 _CloudWorldToLocal;

            CBUFFER_START(UnityPerMaterial)
                float4 _CloudShadowOffset;            
                float _CloudThreshold;
            CBUFFER_END

            // The structure definition defines which variables it contains.
            // This example uses the Attributes structure as an input structure in
            // the vertex shader.
            struct Attributes
            {
                // The positionOS variable contains the vertex positions in object
                // space.
                float4 positionOS   : POSITION;   
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                // The positions in this struct must have the SV_POSITION semantic.
                float4 positionHCS  : SV_POSITION;
                float3 positionWorld : TEXCOORD1;
                float3 normalWorld : TEXCOORD2;
            };            

            // The vertex shader definition with properties defined in the Varyings 
            // structure. The type of the vert function must match the type (struct)
            // that it returns.
            Varyings vert(Attributes IN)
            {
                // Declaring the output object (OUT) with the Varyings struct.
                Varyings OUT;
                // The TransformObjectToHClip function transforms vertex positions
                // from object space to homogenous space
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.positionWorld = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.normalWorld = TransformObjectToWorldNormal(IN.normalOS);
                // Returning the output.
                return OUT;
            }

            // The fragment shader definition.            
            half4 frag(Varyings IN) : SV_Target
            {
                half4 color;

                // Defining the color variable and returning it.
                float3 pos = IN.positionWorld;

             
                             
                half4 water = float4(0.004, 0.11, 0.122,1);
                //half4 water = float4(0.918, 1, 0.188, 1);
                half4 sand = float4(0.812, 0.745, 0.502, 1);
                half4 grass = float4(0.447, 0.549, 0.165, 1); 
                half4 mountain = float4(0.302, 0.282, 0.247, 1);
                half4 mountainTop = float4(0.906, 0.859, 1, 1);

                float currHeight = saturate(pos.y / _HumidityTextureSize.y);
                float height1 = 0.15; //sand
                float height2 = 0.25; //sand - grass
                float height3 = 0.3; //grass
                float height4 = 0.4; // grass - mountain
                float height5 = 0.5; //mountain
                float height6 = 0.75; // mountain - mountaintop
                float height7 = 0.8; //mountaintop

                half4 landColor= sand;

                if (currHeight < height1) // sand
                {
                    landColor= sand;
                }
                if(currHeight < height2 ) //sand - grass
                {
                    float t = saturate((currHeight - height1) / (height2 - height1));
                    landColor= lerp(sand, grass, t);
                }
                else if (currHeight < height3) // grass
                {
                    landColor= grass;
                }
                else if (currHeight < height4) // grass - mountain
                {
                    float t = saturate((currHeight   - height3) / (height4 - height3));
                    landColor= lerp(grass, mountain, t);
                }
                else if (currHeight < height5) //  mountain
                {
                    landColor= mountain;
                }
                else if (currHeight < height6) // mountain - mountaintop
                {
                    float t = saturate((currHeight   - height5) / (height6 - height5));
                    landColor= lerp(mountain, mountainTop, t);
                }
                else  // mountaintop
                {
                    landColor= mountainTop;
                }

                 float3 textureIndex = (pos + 1.0) / _HumidityTextureSize.xyz;
                float humidityVal = SAMPLE_TEXTURE3D(_HumidityTexture, sampler_HumidityTexture, textureIndex).xyz;
                humidityVal /= 2.0f;        

                //transform to cloud local space
                float3 cloudLocal = mul(_CloudWorldToLocal, float4(IN.positionWorld, 1.0)).xyz;
                float2 cloudUV = cloudLocal.xz + _CloudShadowOffset.xz;
                float cloudShadowVal = SAMPLE_TEXTURE2D(_CloudShadowTexture, 
                    sampler_CloudShadowTexture, cloudUV).r;       
                half4 shadowColor = half4(0.09, 0.149, 0.188,1);
                float maskStrength = 1.0;
                float mask = smoothstep(0.5, 0.7, cloudShadowVal);
                shadowColor = lerp(landColor, shadowColor, mask);
                //landColor = lerp(landColor, shadowColor, mask);

                landColor = lerp(landColor, shadowColor, mask);
               
                //blend land + water colors
                half4 lightWater = half4(0.545, 0.694, 0.71, 1);
                half4 darkWater = half4(0.012, 0.165, 0.18, 1);
                half4 darkestWater = half4(0.02, 0.22, 0.231,1);
                //half4 darkestWater = half4(0.008, 0.098, 0.11, 1);
                
                float waterOpacity = lerp(0.0, 0.8, humidityVal);
                float normalizedHumidity = saturate(humidityVal);
                //find color of water
                half4 waterColorBlend;
                if(humidityVal>= 10.0)
                {
                    humidityVal = saturate(humidityVal- 10.0);
                    waterColorBlend = lerp(darkWater, darkestWater, humidityVal);
                    
                }
                else if (humidityVal>= 1.0)
                {
                    humidityVal = saturate(humidityVal);
                    waterColorBlend = lerp(lightWater, darkWater, humidityVal);
                }
                else
                {
                    
                    waterColorBlend = lerp(landColor, lerp(lightWater, darkWater, humidityVal), humidityVal);

                }
                //blend it with land (opacity)
                half4 finalColor = lerp(landColor, waterColorBlend, waterOpacity);
                //half4 finalColor = landColor;

                //PHONG + shadows
                InputData lightingInput = (InputData)0;
                lightingInput.positionWS = IN.positionWorld;
                lightingInput.normalWS = IN.normalWorld; 
                lightingInput.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.positionWorld);
                lightingInput.bakedGI = SampleSH(lightingInput.normalWS);
                lightingInput.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionHCS);
                lightingInput.shadowMask = half4(1, 1, 1, 1);
                lightingInput.shadowCoord =TransformWorldToShadowCoord(IN.positionWorld);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = finalColor.rgb;
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                surface.occlusion = 1;
                surface.specular = half3(0.2, 0.2, 0.2);
                surface.smoothness = 0.5;

                finalColor = UniversalFragmentBlinnPhong(lightingInput, surface);
                return finalColor;
                              
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}