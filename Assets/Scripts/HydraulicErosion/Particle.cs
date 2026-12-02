using System;
using System.Collections;
using System.Collections.Generic;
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


        private void Start()
        {
            particleRigidBody = GetComponent<Rigidbody>();
        }

        private void OnEnable()
        {
            volume = 1.0f;
            sediment = 0.0f;
        }

        private void FixedUpdate()
        {
            if (particleRigidBody == null)
            {
                particleRigidBody = GetComponent<Rigidbody>();
            }
                
            UpdateSedimentation();
        }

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
                if (transform.position.x > chunkedMarchingCubes.WorldUpperBound.x ||
                    transform.position.y > chunkedMarchingCubes.WorldUpperBound.y ||
                    transform.position.z > chunkedMarchingCubes.WorldUpperBound.z ||
                    transform.position.x < chunkedMarchingCubes.WorldLowerBound.x ||
                    transform.position.y < chunkedMarchingCubes.WorldLowerBound.y ||
                    transform.position.z < chunkedMarchingCubes.WorldLowerBound.z )
                {
                    return;
                }
                    

                chunkedMarchingCubes.MyChunkTerrainGeneration.Humidity[
                    (int)transform.position.x, (int)transform.position.y, (int)transform.position.z]
                    += (chunkedMarchingCubes.HumidityRate * Time.deltaTime);
            }
        }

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

        private void OnCollisionEnter(Collision other)
        {
            if (other.gameObject.CompareTag("MarchingCube"))
            {
                chunkedMarchingCubes = other.gameObject.GetComponentInParent<ChunkedMarchingCubes>();
                //add humidity value from particle 
                chunkedMarchingCubes.MyChunkTerrainGeneration.Humidity[(int)transform.position.x, (int)transform.position.y, (int)transform.position.z] 
                    += chunkedMarchingCubes.InitialHumidityRelease;

                isOnGround = true;
                
                UpdateSedimentation();
            }
            else if (other.gameObject.CompareTag("BottomOfWorld"))
            {
                Evaporate();
            }
        }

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
        }
    }
}
