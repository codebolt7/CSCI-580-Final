using System;
using System.Collections;
using System.Collections.Generic;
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

        /*private void OnCollisionEnter(Collision other)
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
            _skipFixedUpdate = true;

            //objectPool.Release(this);
        }
        
        
        // CUSTOM PHYSICS //
        private Vector3 _velocity = new Vector3(0, 0, 0);
        private Vector3 _acceleration = new Vector3(0, 0, 0);
        private float _accelerationGravity = -0.098f;
        private bool _isColliding = false;
        private bool _skipFixedUpdate = false;
        
        private MeshMaker meshMaker; //assuming only 1 meshmaker exists in scene

        private void FixedUpdate()
        {
            if (_skipFixedUpdate) return;
            
            if (!_isColliding)
            {
                _acceleration.y = _accelerationGravity; //in air
            }

            _velocity += _acceleration / 50; //FixedUpdate runs 50 times per second
            
            //TODO: check if it is going to collide before moving it all the way, thus stopping it at the surface
            transform.position += _velocity;

            CheckTriangleCollisions();
        }

        private void CheckTriangleCollisions()
        {
            Debug.Log("Iterating through _triangles: " +  meshMaker.triangles.Count);
            //TODO: use grid to reduce checks
            foreach (MeshMaker.Triangle triangle in meshMaker.triangles)
            {
                if (CheckTriangleCollision(triangle))
                {
                    _isColliding = true;
                    _skipFixedUpdate = true; //temporary for testing purposes
                }
            }
        }

        private bool CheckTriangleCollision(MeshMaker.Triangle  triangle) //just using an AABB check right now
        {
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
