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
        private float depositionSpeedMultiplier = 0.001f;
        private float erosionSpeed = 10.0f;
        private float erosionStrength = -0.001f; 
        private float depositSpeed = 1.0f;
        private float depositStrength = 0.001f;
        private float volume = 1.0f;
        private float sediment = 0.0f; //proportion of volume that is sediment
        
        private float sedimentEquilibrium = 0.0f; //determines if particle is picking up or putting down sediment

        private bool isOnGround = false;

        private float erosionSpeedSqr;
        private float depositSpeedSqr;

        //humidity values
        [SerializeField] private float humidityRate = 0.05f;
        [SerializeField] private float initialHumidityRelease = 0.1f;
        private void Start()
        {
            particleRigidBody = GetComponent<Rigidbody>();
            erosionSpeedSqr = erosionSpeed * erosionSpeed;
            depositSpeedSqr = depositSpeed * depositSpeed;
        }

        private void FixedUpdate()
        {
            sedimentEquilibrium = volume * (particleRigidBody.linearVelocity.sqrMagnitude * depositionSpeedMultiplier);

            if (sedimentEquilibrium < 0.0)
            {
                sedimentEquilibrium = 0.0f;
            }

            float capacityDifference = sedimentEquilibrium - sediment;

            float sedimentChange = depositionStrength * capacityDifference;
            sediment += sedimentChange;

            if (chunkedMarchingCubes != null)
            {
                chunkedMarchingCubes.AddToCube(transform.position, -sedimentChange);
            }
        }

        private void OnCollisionStay(Collision other)
        {
            if (chunkedMarchingCubes)
            {
                chunkedMarchingCubes.MyChunkTerrainGeneration.Humidity[
                    (int)transform.position.x, (int)transform.position.y, (int)transform.position.z]
                    += (humidityRate * Time.deltaTime);
            }

            // if (isOnGround)
            // {
            //     float sqrMagnitude = particleRigidBody.linearVelocity.sqrMagnitude;
            //     
            //     if (!hasSediment && sqrMagnitude >= erosionSpeedSqr)
            //     {
            //         Erode(other.GetContact(0).point);
            //     }
            //     else if (hasSediment && sqrMagnitude >= depositSpeedSqr)
            //     {
            //         Deposit(other.GetContact(0).point);
            //     }
            // }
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
                //marchingCubes = other.gameObject.GetComponentInParent<MarchingCubes>();
                chunkedMarchingCubes = other.gameObject.GetComponentInParent<ChunkedMarchingCubes>();
                //add humidity value from particle 
                chunkedMarchingCubes.MyChunkTerrainGeneration.Humidity[(int)transform.position.x, (int)transform.position.y, (int)transform.position.z] += initialHumidityRelease;

                isOnGround = true;
                
                if (particleRigidBody.linearVelocity.magnitude >= erosionSpeed && !hasSediment)
                {
                    Erode(other.GetContact(0).point);
                }
                else if (hasSediment && (particleRigidBody.linearVelocity.magnitude <= depositSpeed))
                {
                    Deposit(other.GetContact(0).point);
                }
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

        private void Erode(Vector3 collisionPoint)
        {
            if (marchingCubes)
            {
                marchingCubes.AddToSamplePoints(collisionPoint, erosionStrength);
            }

            if (chunkedMarchingCubes)
            {
                chunkedMarchingCubes.AddToCube(collisionPoint, erosionStrength);
            }
            
            hasSediment = true;
        }

        private void Deposit(Vector3 collisionPoint)
        {
            if (chunkedMarchingCubes)
            {
                chunkedMarchingCubes.AddToCube(collisionPoint, depositStrength);
            }
        }

        private void Evaporate()
        {
            if (hasSediment)
            {
                Deposit(transform.position);
            }
            
            objectPool.Release(this);
        }
    }
}
