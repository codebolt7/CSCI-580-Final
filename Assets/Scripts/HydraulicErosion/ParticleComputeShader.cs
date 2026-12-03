using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using NaughtyAttributes;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;
using UnityEngine.UIElements;

namespace HydraulicErosion
{
    
    [System.Serializable]
    [StructLayout(LayoutKind.Sequential)]
    public struct WaterParticle {
        public Vector3 currentForce;
        public Vector3 velocity;
        public Vector3 position;
        public GPUChunk closestChunk;
        public int isColliding; //0 = false, 1 = true
        public Vector3 touchingTriangleNormal;
        public float volume;
        public float sediment;
        public float elapsedLifetime;
        public Vector3 closestSurfacePoint;
    }

    [System.Serializable]
    [StructLayout(LayoutKind.Sequential)]
    public struct GPUChunk
    {
        public Vector3 position;
    }
    
    public struct ErosionEvent
    {
        public Vector3 position;
        public float change;
    };
    
    public class ParticleComputeShader : MonoBehaviour
    {
        int particleStride; 

        public bool ShowSpheres = true;
        public Vector3Int numToSpawn = new Vector3Int(10, 10, 10);
        
        //public Vector3 spawnCenter;
        public float particleRadius = 0.1f;

        public Mesh particleMesh;
        public float particleRenderSize = 8f;
        public Material material;
        

        public ComputeShader shader;
        public WaterParticle[] particles;
        public GPUChunk[] chunks;
        public ErosionEvent[] erosionEvents;
        public float[] samples;
        public int[] triangleTable;

        private ComputeBuffer _argsBuffer;
        private ComputeBuffer _particlesBuffer;
        private ComputeBuffer _chunksBuffer;
        private ComputeBuffer _samplesBuffer;
        private ComputeBuffer _TriangleTableBuffer;
        
        private ComputeBuffer[] _ErosionEventsBuffers = new ComputeBuffer[2]; //swaps between them to avoid loss
        private ComputeBuffer countBuffer;
        
        private int IntegrateKernel;
        private int ComputeForceKernel;
        private int findClosestChunkKernel;
        private int DetectCollisionsKernel;
        
        private const int ErosionEventStride = 16;
        private int activeErosionBuffer = 0;
        private bool isEmptyingErosionBuffer = false;
        private int maxErosionEvents;

        private static readonly int SizeProperty = Shader.PropertyToID("_size");
        private static readonly int ParticlesBufferProperty = Shader.PropertyToID("_particlesBuffer");
        private static readonly int ChunksBufferProperty = Shader.PropertyToID("_chunksBuffer");
        private static readonly int SamplesBufferProperty = Shader.PropertyToID("_samplesBuffer");
        private static readonly int TriangleTableBufferProperty = Shader.PropertyToID("_triangleTableBuffer");
        private static readonly int ErosionEventBufferProperty = Shader.PropertyToID("_erosionEventsBuffer");
        
        [Header("Fluid Constants")] 
        public float particleMass = 1f;
        public float timestep = 0.007f;

        private Vector3Int minWorldCoord;
        private int chunkSize;

        private ChunkedMarchingCubes chunkedMarchingCubes;
        private ChunkTerrainGeneration chunkTerrainGeneration;
        private bool shaderHasStarted = false;

        [Header("Spawning")] 
        public int maxParticles = 10000;
        public float particleLifetime = 10f;
        public int particlesPerUpdate = 100; //in hundreds
        public float maxParticleDistanceFromSpawner;
        public float particleSpawningHeightVariability = 0.5f;
        public float rainXVelocity;
        public float rainZVelocity;
        public float rainXVelocityVariation;
        public float rainZVelocityVariation;
        
        private int nextBufferSlot;
        private float spawnParticlesRemainder;
        private int maxParticlesPerUpdate; //caps the particles per update so particles can properly despawn and deposit

        private void Start()
        {
            GetVariablesFromRainSpawner();
            StartComputeShader();
        }

        private void GetVariablesFromRainSpawner()
        {
            RainSpawning rainSpawner = GetComponent<RainSpawning>();
            maxParticles = rainSpawner.maxRainParticles;
            //particle lifetime?
            particlesPerUpdate = (int)rainSpawner.rainParticlesPerUpdate;
            maxParticleDistanceFromSpawner = rainSpawner.maxParticleDistanceFromSpawner;
            rainXVelocity = rainSpawner.rainXVelocity;
            rainZVelocity = rainSpawner.rainZVelocity;
            rainXVelocityVariation = rainSpawner.rainXVelocityVariation;
            rainZVelocityVariation = rainSpawner.rainZVelocityVariation;
        }

        [Button]
        private void StartComputeShader()
        {
            particleStride = Marshal.SizeOf<WaterParticle>();
            
            uint[] args =
            {
                particleMesh.GetIndexCount(0),
                (uint)maxParticles,
                particleMesh.GetIndexStart(0),
                particleMesh.GetBaseVertex(0),
                0
            };

            _argsBuffer = new ComputeBuffer(1, args.Length * sizeof(uint), ComputeBufferType.IndirectArguments);
            _argsBuffer.SetData(args);
            
            StartSpawning();

            chunkedMarchingCubes = FindAnyObjectByType<ChunkedMarchingCubes>(); //assume only 1 in scene
            chunkTerrainGeneration = FindAnyObjectByType<ChunkTerrainGeneration>();

            Chunk[] chunkObjects = chunkedMarchingCubes._chunks.Values.ToArray();
            chunks = new GPUChunk[chunkObjects.Length];

            for(int i = 0; i < chunkObjects.Length; i++)
            {
                chunks[i].position = chunkObjects[i].gameObject.transform.position;
            }

            SetupSamples();
            SetupTriangleTable();

            _particlesBuffer = new ComputeBuffer(maxParticles, particleStride);
            _chunksBuffer = new ComputeBuffer(chunkObjects.Length, Marshal.SizeOf<GPUChunk>());
            _samplesBuffer = new ComputeBuffer(samples.Length, sizeof(float));
            _TriangleTableBuffer = new ComputeBuffer(triangleTable.Length, sizeof(int));
            _particlesBuffer.SetData(particles);
            _chunksBuffer.SetData(chunks);
            _samplesBuffer.SetData(samples);
            _TriangleTableBuffer.SetData(triangleTable);
            
            maxErosionEvents = maxParticles * 8;
            for (int i = 0; i < 2; i++)
            {
                _ErosionEventsBuffers[i] = new ComputeBuffer(maxErosionEvents, ErosionEventStride, ComputeBufferType.Append);
                _ErosionEventsBuffers[i].SetCounterValue(0);
            }
            countBuffer = new ComputeBuffer(1, sizeof(int), ComputeBufferType.IndirectArguments);
            
            SetupComputeBuffer();

            shaderHasStarted = true;
        }

        private void Update()
        {
            if (!shaderHasStarted) return;
            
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
            if (!shaderHasStarted) return; 
            
            SpawnParticles();
            
            shader.SetFloat("timestep", timestep);
            shader.Dispatch(DetectCollisionsKernel, maxParticles / 100, 1, 1);
            shader.Dispatch(findClosestChunkKernel, maxParticles / 100, 1, 1);
            shader.Dispatch(ComputeForceKernel, maxParticles / 100, 1, 1);
            shader.Dispatch(IntegrateKernel, maxParticles / 100, 1, 1); //number of particles in simulation needs to be divisible by 100

            EmptyErosionBuffer();
        }

        private void EmptyErosionBuffer()
        {
            //TODO: account for the remaining sediment in a particle
            
            if (isEmptyingErosionBuffer) return;
            isEmptyingErosionBuffer = true;
            
            ComputeBuffer emptiedBuffer = _ErosionEventsBuffers[activeErosionBuffer];
            activeErosionBuffer = 1 - activeErosionBuffer;
            _ErosionEventsBuffers[activeErosionBuffer].SetCounterValue(0);
            shader.SetBuffer(DetectCollisionsKernel, "_erosionEvents", _ErosionEventsBuffers[activeErosionBuffer]);
            shader.SetBuffer(IntegrateKernel, "_erosionEvents", _ErosionEventsBuffers[activeErosionBuffer]);
            
            ComputeBuffer.CopyCount(emptiedBuffer, countBuffer, 0);
            AsyncGPUReadback.Request(countBuffer, sizeof(int), 0, countRequest =>
            {
                int count = countRequest.hasError ? 0 : countRequest.GetData<int>()[0];
                count = Mathf.Min(count, maxErosionEvents);

                if (count == 0)
                {
                    isEmptyingErosionBuffer = false;
                    return;
                }

                AsyncGPUReadback.Request(emptiedBuffer, count * ErosionEventStride, 0, eventsRequest =>
                {
                    if (!eventsRequest.hasError)
                    {
                        NativeArray<ErosionEvent> events = eventsRequest.GetData<ErosionEvent>();
                        for (int i = 0; i < events.Length; i++)
                        {
                            chunkedMarchingCubes.AddToCube(events[i].position, -events[i].change);
                        }
                    }

                    isEmptyingErosionBuffer = false;
                });
            });
            
            SetupSamples();
            _samplesBuffer.SetData(samples); //TODO: make this chunk based for improved performance
        }

        private void StartSpawning()
        {
            particles = new WaterParticle[maxParticles];
            maxParticlesPerUpdate = (int)((maxParticles / particleLifetime) / Time.fixedDeltaTime) - 1; //-1 ensures extra room in case of any issues
        }

        private void SpawnParticles()
        {
            WaterParticle[] _particles = new WaterParticle[particlesPerUpdate];

            int particlesToSpawn = particlesPerUpdate;

            if (particlesToSpawn > maxParticlesPerUpdate)
            {
                particlesToSpawn = maxParticlesPerUpdate;
            }
            
            for (int i = 0; i < particlesToSpawn; i++)
            {
                Vector3 spawnPosition = GetRainStartingPosition();
                Vector3 spawnVelocity = GetRainStartingVelocity();
                
                _particles[i] = new WaterParticle
                {
                    position = spawnPosition,
                    velocity = spawnVelocity,
                    volume = 1.0f,
                    sediment = 0.0f,
                    elapsedLifetime = particleLifetime,
                    closestSurfacePoint = spawnPosition
                };
            }
            
            //TODO: deposit sediment from particles getting removed
            //TODO: particles should contribute to humidity
            
            //buffer wraps so it can be continously used
            int bufferCountBeforeWrap = Mathf.Min(particlesToSpawn, maxParticles - nextBufferSlot);
            _particlesBuffer.SetData(_particles, 0, nextBufferSlot, bufferCountBeforeWrap);
            int bufferCountAfterWrap = particlesToSpawn - bufferCountBeforeWrap;
            if (bufferCountAfterWrap > 0)
            {
                _particlesBuffer.SetData(_particles, bufferCountBeforeWrap, 0, bufferCountAfterWrap);
            }
            nextBufferSlot = (nextBufferSlot + particlesToSpawn) % maxParticles;
        }
        
        private Vector3 GetRainStartingPosition()
        {
            float x = UnityEngine.Random.Range(-maxParticleDistanceFromSpawner, maxParticleDistanceFromSpawner);
            float y = UnityEngine.Random.Range(-particleSpawningHeightVariability, particleSpawningHeightVariability);
            float z = UnityEngine.Random.Range(-maxParticleDistanceFromSpawner, maxParticleDistanceFromSpawner);
            Vector3 startingPosition = new Vector3(transform.position.x + x, transform.position.y + y, transform.position.z + z);

            return startingPosition;
        }
        
        private Vector3 GetRainStartingVelocity()
        {
            float xVelocity = UnityEngine.Random.Range(rainXVelocity - rainXVelocityVariation, rainXVelocity + rainXVelocityVariation);
            float zVelocity = UnityEngine.Random.Range(rainZVelocity - rainZVelocityVariation, rainZVelocity + rainZVelocityVariation);
            Vector3 startingVelocity = new Vector3(xVelocity, 0, zVelocity);

            return startingVelocity;
        }

        private void SpawnParticlesInBox()
        {
            Vector3 spawnPoint = transform.position;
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
                            position = spawnPos,
                            volume = 1.0f,
                            sediment = 0.0f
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
                Gizmos.DrawWireSphere(transform.position, 0.1f);
            }
        }

        private void SetupComputeBuffer()
        {
            IntegrateKernel = shader.FindKernel("Integrate");
            ComputeForceKernel = shader.FindKernel("ComputeForces");
            findClosestChunkKernel = shader.FindKernel("FindClosestChunk");
            DetectCollisionsKernel = shader.FindKernel("DetectCollisions");
            
            shader.SetFloat("chunkSize", chunkedMarchingCubes.ChunkSize.x); //assuming size is cube
            shader.SetInt("chunkLength", chunks.Length);
            
            shader.SetFloat("timestep", timestep);
            shader.SetInt("particleLength", maxParticles);
            shader.SetFloat("particleMass", particleMass);
            shader.SetFloat("pi", Mathf.PI);
            shader.SetFloat("radius", particleRadius);
            shader.SetFloat("radius2", particleRadius * particleRadius);
            shader.SetFloat("radius3", particleRadius * particleRadius * particleRadius);
            shader.SetFloat("radius4", particleRadius * particleRadius * particleRadius * particleRadius);
            shader.SetFloat("radius5", particleRadius * particleRadius * particleRadius * particleRadius * particleRadius);
            shader.SetFloat("particleLifetime", particleLifetime);
            shader.SetFloat("fixedUpdateTimestep", Time.fixedDeltaTime);
            
            shader.SetInts("gridSamples", chunkTerrainGeneration.WorldSize.x + 1, chunkTerrainGeneration.WorldSize.y + 1, chunkTerrainGeneration.WorldSize.z + 1);
            shader.SetVector("worldMin", new Vector3((chunkedMarchingCubes.gameObject.transform.position.x +(minWorldCoord.x * chunkSize)), (chunkedMarchingCubes.gameObject.transform.position.y +(minWorldCoord.y * chunkSize)), (chunkedMarchingCubes.gameObject.transform.position.z +(minWorldCoord.z * chunkSize))) );
            shader.SetFloat("visibilityThreshold", chunkedMarchingCubes.VisibilityThreshold);
            shader.SetBuffer(IntegrateKernel, "_particles", _particlesBuffer);
            shader.SetBuffer(IntegrateKernel, "_erosionEvents", _ErosionEventsBuffers[activeErosionBuffer]);
            shader.SetBuffer(ComputeForceKernel, "_particles", _particlesBuffer);
            shader.SetBuffer(findClosestChunkKernel, "_particles", _particlesBuffer);
            shader.SetBuffer(findClosestChunkKernel, "_chunks", _chunksBuffer);
            shader.SetBuffer(DetectCollisionsKernel, "_particles", _particlesBuffer);
            shader.SetBuffer(DetectCollisionsKernel, "_samples", _samplesBuffer);
            shader.SetBuffer(DetectCollisionsKernel, "_triangleTable", _TriangleTableBuffer);
            shader.SetBuffer(DetectCollisionsKernel, "_erosionEvents", _ErosionEventsBuffers[activeErosionBuffer]);
        }
        
        private void SetupSamples()
        {
            chunkSize = chunkedMarchingCubes.ChunkSize.x;

            int worldSizeX = chunkTerrainGeneration.WorldSize.x + 1;
            int worldSizeY = chunkTerrainGeneration.WorldSize.y + 1;
            int worldSizeZ = chunkTerrainGeneration.WorldSize.z + 1;
            
            samples = new float[(worldSizeX) * (worldSizeY) * (worldSizeZ)];

            minWorldCoord = new Vector3Int(int.MaxValue, int.MaxValue, int.MaxValue); //needed to offset for negative coordinates

            foreach (Vector3Int chunkKey in chunkedMarchingCubes._samples.Keys)
            {
                minWorldCoord = Vector3Int.Min(minWorldCoord, chunkKey);
            }

            foreach (KeyValuePair<Vector3Int, float[,,]> samplePair in chunkedMarchingCubes._samples)
            {
                Vector3Int offset = (samplePair.Key - minWorldCoord) * chunkSize;

                float[,,] chunkSamples = samplePair.Value;

                for (int x = 0; x < chunkSize; x++)
                {
                    for (int y = 0; y < chunkSize; y++)
                    {
                        for (int z = 0; z < chunkSize; z++)
                        {
                            samples[
                                (offset.x + x) + ((offset.y + y) * worldSizeX) +
                                ((offset.z + z) * worldSizeX * worldSizeY)] = chunkSamples[x, y, z]; //multiplying by worldSize accounts for wrapping
                        }
                    }
                }
            }
        }
        
        private void SetupTriangleTable()
        {
            List<int>[] originalTable = Chunk.TriangleTable;

            triangleTable = new int[256 * 16];
            for (int i = 0; i < 256; i++)
            {
                List<int> row = originalTable[i];

                for (int j = 0; j < 16; j++)
                {
                    triangleTable[i * 16 + j] = j < row.Count ? row[j] : -1;
                }
            }
        }
    }
}
