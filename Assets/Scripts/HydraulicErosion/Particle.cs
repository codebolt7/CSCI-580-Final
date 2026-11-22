using System;
using UnityEngine;

namespace HydraulicErosion
{
    public class Particle : MonoBehaviour
    {
        public RainSpawning rainSpawner;

        private Rigidbody particleRigidBody;
        private GameObject lastHitCube;
        
        private bool hasSediment;
        private float particleLifetimeRemainingInSeconds = 5.0f;
        private float erosionSpeed = 10.0f;
        private float depositSpeed = 2.0f;

        private void Start()
        {
            particleRigidBody = GetComponent<Rigidbody>();
        }

        void Update()
        {
            particleLifetimeRemainingInSeconds -= Time.deltaTime;
            if (particleLifetimeRemainingInSeconds <= 0)
            {
                Evaporate();
            }
            
            //if off the map, destroy/evaporate
        }

        private void OnCollisionEnter(Collision other)
        {
            if (other.gameObject.CompareTag("MarchingCube"))
            {
                lastHitCube = other.gameObject;
                if (particleRigidBody.linearVelocity.magnitude >= erosionSpeed)
                {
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
            FindPositionWithinMarchingCube(gameObject);
            //remove height from land
            hasSediment = true;
        }

        private void Deposit(GameObject gameObject)
        {
            FindPositionWithinMarchingCube(gameObject);
            //add height to land
            hasSediment = false;
        }

        private void Evaporate()
        {
            if (hasSediment)
            {
                Deposit(lastHitCube);
            }

            rainSpawner.numRainParticles--;
            Destroy(gameObject);
        }

        private void FindPositionWithinMarchingCube(GameObject marchingCube)
        {
            //find position to marching cube relative to vertices
            //determine relevant vertices to subtract from/add to
            //when adding to, need to account for the fact that may need to make a new marching cube if the vertex values are already at 1
        }
    }
}
