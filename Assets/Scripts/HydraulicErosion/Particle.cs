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
        private float depositSpeed = 1.0f;
        private float depositStrength = 0.001f;

        private bool isOnGround = false;

        private void Start()
        {
            particleRigidBody = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            if (isOnGround && !hasSediment && particleRigidBody.linearVelocity.magnitude >= erosionSpeed)
            {
                Erode();
            }
            // else if (isOnGround && hasSediment && (particleRigidBody.linearVelocity.magnitude <= depositSpeed))
            // {
            //     Deposit();
            // }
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

        private void OnCollisionEnter(Collision other)
        {
            if (other.gameObject.CompareTag("MarchingCube"))
            {
                marchingCubes = other.gameObject.GetComponentInParent<MarchingCubes>();
                
                isOnGround = true;
                
                if (particleRigidBody.linearVelocity.magnitude >= erosionSpeed && !hasSediment)
                {
                    Erode();
                }
                else if (hasSediment && (particleRigidBody.linearVelocity.magnitude <= depositSpeed))
                {
                    Deposit();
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
            
            objectPool.Release(this);
        }
    }
}
