Shader "Instanced/GridTestParticleShader" {
	//modified from https://github.com/AJTech2002/Smoothed-Particle-Hydrodynamics 
	
	Properties{
		_MainTex("Albedo (RGB)", 2D) = "white" {}
		_Glossiness("Smoothness", Range(0,1)) = 0.5
		_Metallic("Metallic", Range(0,1)) = 0.0
        _Color("Color", Color) = (0.25, 0.5, 0.5, 1)
		_DensityRange ("Density Range", Range(0,500000)) = 1.0
	}
		SubShader
		{
			Tags { "RenderType" = "Opaque" "RenderPipeline"="UniversalPipeline"}
			Pass
			{
				Tags { "LightMode" = "UniversalForward" }
				
				HLSLPROGRAM

				#pragma vertex vert
				#pragma fragment frag
				#pragma target 4.5
				#pragma multi_compile_instancing
				#pragma instancing_options procedural:setup

				#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

				float _size;
	            float4 _Color;

				struct Chunk
				{
				    float3 position;
				};

				struct Particle
				{
	                float3 currentForce;
	                float3 velocity;
					float3 position;
					Chunk closestChunk;
					int isColliding;
					float3 touchingTriangleNormal;
					float volume;
					float sediment;
					float elapsedLifetime;
					float3 closestSurfacePoint;
				};

				#ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
				StructuredBuffer<Particle> _particlesBuffer;
				#endif

				void setup()
				{
				#ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
					float3 pos = _particlesBuffer[unity_InstanceID].position;
					float size = _size;

					unity_ObjectToWorld._11_21_31_41 = float4(size, 0, 0, 0);
					unity_ObjectToWorld._12_22_32_42 = float4(0, size, 0, 0);
					unity_ObjectToWorld._13_23_33_43 = float4(0, 0, size, 0);
					unity_ObjectToWorld._14_24_34_44 = float4(pos.xyz, 1);
					unity_WorldToObject = unity_ObjectToWorld;
					unity_WorldToObject._14_24_34 *= -1;
					unity_WorldToObject._11_22_33 = 1.0f / unity_WorldToObject._11_22_33;
				#endif
				}

				struct Attributes{
					float4 positionOS: POSITION;
					UNITY_VERTEX_INPUT_INSTANCE_ID
				};

				struct Varyings{
					float4 positionCS : SV_POSITION;
				};

				Varyings vert(Attributes IN){
					UNITY_SETUP_INSTANCE_ID(IN);
					Varyings OUT;
					
					#ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
					    if (_particlesBuffer[unity_InstanceID].volume <= 0)
					    {
					        OUT.positionCS = float4(2, 2, 2, 1);   // outside clip space, and every vertex is identical
					        return OUT;
					    }
					#endif

					OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
					return OUT;
				}

				half4 frag(Varyings IN) : SV_Target{
					return _Color;
				}

				ENDHLSL
			}
}
}
			