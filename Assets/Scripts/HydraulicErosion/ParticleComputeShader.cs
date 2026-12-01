using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace HydraulicErosion
{
    
    [System.Serializable]
    [StructLayout(LayoutKind.Sequential)]
    public struct WaterParticle {
        public Vector3 currentForce;
        public Vector3 velocity;
        public Vector3 position;
    }
    
    public class ParticleComputeShader : MonoBehaviour
    {
        int stride; 

        public bool ShowSpheres = true;
        public Vector3Int numToSpawn = new Vector3Int(10, 10, 10);

        private int totalParticles
        {
            get
            {
                return numToSpawn.x * numToSpawn.y * numToSpawn.z;
            }
        }

        public Vector3 spawnCenter;
        public float particleRadius = 0.1f;

        public Mesh particleMesh;
        public float particleRenderSize = 8f;
        public Material material;
        

        public ComputeShader shader;
        public WaterParticle[] particles;

        private ComputeBuffer _argsBuffer;
        private ComputeBuffer _particlesBuffer;
        private int IntegrateKernal;
        private int ComputeForceKernal;

        private static readonly int SizeProperty = Shader.PropertyToID("_size");
        private static readonly int ParticlesBufferProperty = Shader.PropertyToID("_particlesBuffer");
        
        void Awake()
        {
           stride = Marshal.SizeOf<WaterParticle>();
            
            uint[] args =
            {
                particleMesh.GetIndexCount(0),
                (uint)totalParticles,
                particleMesh.GetIndexStart(0),
                particleMesh.GetBaseVertex(0),
                0
            };

            _argsBuffer = new ComputeBuffer(1, args.Length * sizeof(uint), ComputeBufferType.IndirectArguments);
            _argsBuffer.SetData(args);
            
            SpawnParticlesInBox();

            _particlesBuffer = new ComputeBuffer(totalParticles, stride);
            _particlesBuffer.SetData(particles);
            
            SetupComputeBuffer();
        }

        private void Update()
        {
            material.SetFloat(SizeProperty, particleRenderSize);
            material.SetBuffer(ParticlesBufferProperty, _particlesBuffer);

            if (ShowSpheres)
            {
                Graphics.DrawMeshInstancedIndirect(
                    particleMesh, 
                    0,
                    material,
                    new Bounds(Vector3.zero, Vector3.one * 1000),
                    _argsBuffer,
                    castShadows: UnityEngine.Rendering.ShadowCastingMode.Off
                    );
            }
        }

        private void FixedUpdate()
        {
            shader.SetFloat("timestep", timestep);
            shader.Dispatch(ComputeForceKernal, totalParticles / 100, 1, 1);
            shader.Dispatch(IntegrateKernal, totalParticles / 100, 1, 1); //number of particles in simulation needs to be divisible by 100
        }

        private void SpawnParticlesInBox()
        {
            Vector3 spawnPoint = spawnCenter;
            List<WaterParticle> _particles = new List<WaterParticle>();

            for (int x = 0; x < numToSpawn.x; x++)
            {
                for (int y = 0; y < numToSpawn.y; y++)
                {
                    for (int z = 0; z < numToSpawn.z; z++)
                    {
                        Vector3 spawnPos = spawnPoint + new Vector3(x * particleRadius * 2, y * particleRadius * 2,
                            z * particleRadius * 2);
                        
                        WaterParticle p = new WaterParticle
                        {
                            position = spawnPos
                        };
                        
                        _particles.Add(p);
                    }
                }
            }

            particles = _particles.ToArray();
        }

        private void OnDrawGizmos()
        {
            if (!Application.isPlaying)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(spawnCenter, 0.1f);
            }
        }

        [Header("Fluid Constants")] 
        public float particleMass = 1f;
        public float timestep = 0.007f;

        private void SetupComputeBuffer()
        {
            IntegrateKernal = shader.FindKernel("Integrate");
            ComputeForceKernal = shader.FindKernel("ComputeForces");
            
            shader.SetFloat("timestep", timestep);
            shader.SetInt("particleLength", totalParticles);
            shader.SetFloat("particleMass", particleMass);
            shader.SetFloat("pi", Mathf.PI);
            shader.SetFloat("radius", particleRadius);
            shader.SetFloat("radius2", particleRadius * particleRadius);
            shader.SetFloat("radius3", particleRadius * particleRadius * particleRadius);
            shader.SetFloat("radius4", particleRadius * particleRadius * particleRadius * particleRadius);
            shader.SetFloat("radius5", particleRadius * particleRadius * particleRadius * particleRadius * particleRadius);
            
            shader.SetBuffer(IntegrateKernal, "_particles", _particlesBuffer);
            shader.SetBuffer(ComputeForceKernal, "_particles", _particlesBuffer);
        }
        

    }
}
