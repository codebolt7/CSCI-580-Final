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
        private float particleLifetime = 5.0f;
        private float erosionSpeed = 10.0f;
        private float erosionStrength = 0.0f; 
        private float depositSpeed = 2.0f;
        private float depositStrength = 0.1f;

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

        private void OnCollisionEnter(Collision other)
        {
            if (other.gameObject.CompareTag("MarchingCube"))
            {
                // lastHitCubeObject = other.gameObject;
                // lastHitMarchingCube = other.gameObject.GetComponent<SingleCube>();
                if (particleRigidBody.linearVelocity.magnitude >= erosionSpeed)
                {
                    Debug.Log("Hit marching cube and is eroding");
                    Erode(other.gameObject);
                }
                else if ((particleRigidBody.linearVelocity.magnitude <= depositSpeed) && hasSediment)
                {
                    Deposit(other.gameObject);
                }
            }
            else
            {
                //particle hit non marching cube
            }
        }

        private void Erode(GameObject gameObject)
        {
            // int closestVertex = FindClosestVertexWithinMarchingCube(gameObject);
            // float newVertexValue = Mathf.Clamp01(lastHitMarchingCube.Verticies[closestVertex] - erosionStrength);
            // lastHitMarchingCube.UpdateVertex(closestVertex, newVertexValue);
            Debug.Log("calling marching cube addToSamplePoints at: " + gameObject.transform.InverseTransformPoint(this.transform.position));
            marchingCubes.AddToSamplePoints(transform.position, erosionStrength);
            
            hasSediment = true;
        }

        private void Deposit(GameObject gameObject)
        {
            // int closestVertex = FindClosestVertexWithinMarchingCube(gameObject);
            // if (lastHitMarchingCube.Verticies[closestVertex] < 1)
            // {
            //     float newVertexValue = Mathf.Clamp01(lastHitMarchingCube.Verticies[closestVertex] + erosionStrength);
            //     lastHitMarchingCube.UpdateVertex(closestVertex, depositStrength);
            //     hasSediment = false;
            // }
            // else
            // {
            //     //create new cube on top
            //     //for now this skips so deposit could still happen on next hit cube
            // }
        }

        private void Evaporate()
        {
            if (hasSediment)
            {
                Deposit(lastHitCubeObject);
            }

            rainSpawner.numRainParticles--;
            objectPool.Release(this);
        }

        private int FindClosestVertexWithinMarchingCube(GameObject marchingCube)
        {
            Vector3 particlePositionInCube = marchingCube.transform.InverseTransformPoint(particleRigidBody.position);
            Vector3[] cubeVertexPositions = lastHitMarchingCube.GetVertexPositions();
            
            float minDistance = float.MaxValue;
            int closestVertexIndex = -1;
            
            for (int i = 0; i < cubeVertexPositions.Length; i++)
            {
                float distance =  Vector3.Distance(particlePositionInCube, cubeVertexPositions[i]);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    closestVertexIndex = i;
                }
            }
            
            return closestVertexIndex;
        }
    }
}
