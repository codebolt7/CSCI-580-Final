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
        
        private bool hasSediment;
        private float particleLifetime = 10.0f;
        private float erosionSpeed = 10.0f;
        private float erosionStrength = -0.001f; 
        private float depositSpeed = 2.0f;
        private float depositStrength = 0.001f;

        private void Start()
        {
            particleRigidBody = GetComponent<Rigidbody>();
            marchingCubes = FindAnyObjectByType<MarchingCubes>();
        }
        
        public IObjectPool<Particle> ObjectPool { set => objectPool = value; }

        public void StartRainTimer()
        {
            StartCoroutine(RainCoroutine());
        }

        private IEnumerator RainCoroutine()
        {
            yield return new WaitForSeconds(particleLifetime);
            
            Evaporate();
        }

        /*private void OnCollisionEnter(Collision other)
        {
            if (other.gameObject.CompareTag("MarchingCube"))
            {
                if (particleRigidBody.linearVelocity.magnitude >= erosionSpeed)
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

        private void Erode()
        {
            marchingCubes.AddToSamplePoints(transform.position, erosionStrength);
            
            hasSediment = true;
        }

        private void Deposit()
        {
            marchingCubes.AddToSamplePoints(transform.position, depositStrength);
        }

        private void Evaporate()
        {
            if (hasSediment)
            {
                Deposit();
            }

            _velocity = new Vector3(0, 0, 0);
            _acceleration = new Vector3(0, 0, 0);
            
            objectPool.Release(this);
        }
        
        
        // CUSTOM PHYSICS //
        private Vector3 _velocity = new Vector3(0, 0, 0);
        private Vector3 _acceleration = new Vector3(0, 0, 0);
        private float acceleration_gravity = -0.098f;
        private bool isColliding = false;

        private void FixedUpdate()
        {
            if (!isColliding)
            {
                _acceleration.y = acceleration_gravity; //in air
            }

            _velocity += _acceleration / 50; //FixedUpdate runs 50 times per second
            
            transform.position += _velocity;
        }
    }
}
