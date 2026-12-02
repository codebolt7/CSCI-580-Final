using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Pool;

namespace HydraulicErosion
{
    public class Particle : MonoBehaviour
    {
        public RainSpawning rainSpawner;
        
        private IObjectPool<Particle> objectPool;

        private Rigidbody particleRigidBody;
        private GameObject lastHitCubeObject;
        private SingleCube lastHitMarchingCube;
        private MarchingCubes marchingCubes;
        private ChunkedMarchingCubes chunkedMarchingCubes;
        
        private bool hasSediment;
        private float particleLifetime = 10.0f;
        private float depositionStrength = 0.001f;
        private float depositionSpeedMultiplier = 0.05f;
        private float volume = 1.0f;
        private float sediment = 0.0f; //proportion of volume that is sediment
        
        private float sedimentEquilibrium = 0.0f; //determines if particle is picking up or putting down sediment

        private bool isOnGround = false;

        // private ChunkBasedRendering chunkBasedRenderer;
        private Chunk[] chunkList;
        private Chunk closestChunk;

        //humidity values
        [SerializeField] private float humidityRate = 0.05f;
        [SerializeField] private float initialHumidityRelease = 0.1f;
        private void Start()
        {
            particleRigidBody = GetComponent<Rigidbody>();
            chunkedMarchingCubes = FindAnyObjectByType<ChunkedMarchingCubes>(); //assuming only 1 in scene

            // chunkBasedRenderer = FindAnyObjectByType<ChunkBasedRendering>(); //assumes only 1 of these
            chunkList = chunkedMarchingCubes._chunks.Values.ToArray();
        }

        private void OnEnable()
        {
            volume = 1.0f;
            sediment = 0.0f;
        }

        // private void FixedUpdate()
        // {
        //     UpdateSedimentation();
        // }
        // private void FixedUpdate()
        // {
        //     if (particleRigidBody == null)
        //     {
        //         particleRigidBody = GetComponent<Rigidbody>();
        //     }
        //         
        //     UpdateSedimentation();
        // }

        private void UpdateSedimentation()
        {
            if (chunkedMarchingCubes == null || !isOnGround) return;

            if (particleRigidBody != null)
            {
                sedimentEquilibrium = volume * (particleRigidBody.linearVelocity.sqrMagnitude * depositionSpeedMultiplier);
            }

            if (sedimentEquilibrium < 0.0)
            {
                sedimentEquilibrium = 0.0f;
            }

            float capacityDifference = sedimentEquilibrium - sediment;

            float sedimentChange = depositionStrength * capacityDifference;
            sediment += sedimentChange;
            
            chunkedMarchingCubes.AddToCube(transform.position, -sedimentChange);
        }

        private void OnCollisionStay(Collision other)
        {
            if (chunkedMarchingCubes)
            {
                chunkedMarchingCubes.MyChunkTerrainGeneration.Humidity[
                    (int)transform.position.x, (int)transform.position.y, (int)transform.position.z]
                    += (humidityRate * Time.deltaTime);
            }
        }
        // private void FixedUpdate()
        // {
        //     if (isOnGround && !hasSediment && particleRigidBody.linearVelocity.magnitude >= erosionSpeed)
        //     {
        //         Erode();
        //     }
        //     // else if (isOnGround && hasSediment && (particleRigidBody.linearVelocity.magnitude <= depositSpeed))
        //     // {
        //     //     Deposit();
        //     // }
        // }

        public IObjectPool<Particle> ObjectPool { set => objectPool = value; }

        public void StartRainTimer()
        {
            StartCoroutine(RainCoroutine());
        }

        private IEnumerator RainCoroutine()
        {
            float elapsedTime = 0f;

            while (elapsedTime < particleLifetime)
            {
                elapsedTime += Time.deltaTime;
                volume = Mathf.Lerp(1f, 0f, elapsedTime / particleLifetime);
                yield return null;
            }

            volume = 0f;
            Evaporate();
        }

        /*private void OnCollisionEnter(Collision other)
        {
            if (other.gameObject.CompareTag("MarchingCube"))
            {
                chunkedMarchingCubes = other.gameObject.GetComponentInParent<ChunkedMarchingCubes>();
                //add humidity value from particle 
                chunkedMarchingCubes.MyChunkTerrainGeneration.Humidity[(int)transform.position.x, (int)transform.position.y, (int)transform.position.z] += initialHumidityRelease;

                isOnGround = true;
                
                UpdateSedimentation();
                if (particleRigidBody.linearVelocity.magnitude >= erosionSpeed && !hasSediment)
                {
                    Erode();
                }
                else if (hasSediment && (particleRigidBody.linearVelocity.magnitude <= depositSpeed))
                {
                    Debug.Log("Depositing due to slow speed");
                    Deposit();
                }
            }
            else if (other.gameObject.CompareTag("BottomOfWorld"))
            {
                Evaporate();
            }
        }*/

        private void OnCollisionExit(Collision other)
        {
            if (other.gameObject.CompareTag("MarchingCube"))
            {
                isOnGround = false;
            }
        }

        private void DepositOnEvaporation(Vector3 collisionPoint)
        {
            if (chunkedMarchingCubes)
            {
                chunkedMarchingCubes.AddToCube(collisionPoint, sediment);
                sediment = 0;

            }
        }

        private void Evaporate()
        {
            if (hasSediment)
            {
                DepositOnEvaporation(transform.position);
            }

            sediment = 0.0f;
            volume = 1.0f;
            
            objectPool.Release(this);

            _velocity = new Vector3(0, 0, 0);
            _force = new Vector3(0, 0, 0);
            _skipFixedUpdate = true;

            //objectPool.Release(this);
        }
        
        
        // CUSTOM PHYSICS //
        private Vector3 _velocity = new Vector3(0, 0, 0);
        private Vector3 _force = new Vector3(0, 0, 0);
        private float _accelerationGravity = -0.098f;
        private bool _isColliding = false;
        private bool _skipFixedUpdate = false;
        
        private MeshMaker meshMaker; //assuming only 1 meshmaker exists in scene

        private void FixedUpdate()
        {
            if (_skipFixedUpdate) return;

            FindClosestChunk();
            
            if (!_isColliding)
            {
                _force.y = _accelerationGravity; //in air
            }
            else if (_isColliding)
            {
                //reset verticle velocity to 0?
                //find slope of collision surface
                //use that to adjust force
            }

            _velocity += _force / 50; //FixedUpdate runs 50 times per second

            Vector3 nextPosition = transform.position += _velocity;
            Vector3 movementLine = transform.position - nextPosition;
            
            //TODO: check if it is going to collide before moving it all the way, thus stopping it at the surface
            transform.position += _velocity;

            CheckTriangleCollisions();
        }

        private void FindClosestChunk()
        {
            float size = chunkedMarchingCubes.ChunkSize.x; //assumes chunks are cubes
            
            Chunk tempClosestChunk = null;
            float closestChunkDistance = Mathf.Infinity;
            
            foreach (Chunk chunk in chunkList)
            {
                Vector3 positionInChunk = transform.position - chunk.gameObject.transform.position;

                if (closestChunkDistance > positionInChunk.magnitude)
                {
                    if (positionInChunk.x + size >= 0 && positionInChunk.x - size <= size && positionInChunk.y + size >= 0 &&
                        positionInChunk.y - size <= size && positionInChunk.z + size >= 0 && positionInChunk.z - size <= size)
                    {
                        closestChunkDistance = positionInChunk.magnitude;
                        tempClosestChunk = chunk;
                    }
                }
            }

            if (tempClosestChunk != null && !Nullable.Equals(tempClosestChunk, closestChunk))
            {
                closestChunk = tempClosestChunk;
                Debug.Log("found closest chunk, particle: " + name,this);
                Debug.Log("found closest chunk: " + closestChunk.gameObject.name, closestChunk.gameObject);
                //marchingCubes = closestChunk.gameObject.GetComponent<MarchingCubes>();
                meshMaker = closestChunk.gameObject.GetComponentInChildren<MeshMaker>();
            }
        }

        private void CheckTriangleCollisions()
        {
            if (meshMaker == null) return;
            
            //Debug.Log("checking triangle collisions against " + meshMaker.triangles.Count);
            
            foreach (MeshMaker.Triangle triangle in meshMaker.triangles)
            {
                if (CheckTriangleCollision(triangle))
                {
                    Debug.Log("particle hit triangle");
                    _isColliding = true;
                    _skipFixedUpdate = true; //temporary for testing purposes
                }
            }
        }

        private bool CheckTriangleCollision(MeshMaker.Triangle  triangle) //just using an AABB check right now
        {
            Vector3 edge1 = triangle._vertex2 - triangle._vertex1;
            Vector3 edge2 = triangle._vertex3 - triangle._vertex1; 
            
            float maxX = Mathf.Max(triangle._vertex1.x, triangle._vertex2.x, triangle._vertex3.x);
            float minX = Mathf.Min(triangle._vertex1.x, triangle._vertex2.x, triangle._vertex3.x);
            
            float maxY = Mathf.Max(triangle._vertex1.y, triangle._vertex2.y, triangle._vertex3.y);
            float minY = Mathf.Min(triangle._vertex1.y, triangle._vertex2.y, triangle._vertex3.y);
            
            float maxZ = Mathf.Max(triangle._vertex1.z, triangle._vertex2.z, triangle._vertex3.z);
            float minZ = Mathf.Min(triangle._vertex1.z, triangle._vertex2.z, triangle._vertex3.z);

            if (this.transform.position.x > minX && this.transform.position.x < maxX &&
                this.transform.position.y > minY && this.transform.position.y < maxY &&
                this.transform.position.z > minZ && this.transform.position.z < maxZ)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}
