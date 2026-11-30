using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace HydraulicErosion
{
    public class RainSpawning : MonoBehaviour
    {
        //sample rain spawning
        //TODO: right now this uses unity default physics, might not be necessary after integrating with marching cubes
        //TODO: use object pooling? to improve performance

        public GameObject rainParticle;
        public int maxRainParticles;
        public int rainParticlesPerUpdate;
        public float maxParticleDistanceFromSpawner;
        public float maxXOrZStartingVelocity;
        
        public int numRainParticles;
        
        void Update()
        {
            if (numRainParticles <= maxRainParticles)
            {
                for (int i = 0; i < rainParticlesPerUpdate; i++)
                {
                    if (numRainParticles >= maxRainParticles) break;

                    float x = UnityEngine.Random.Range(-maxParticleDistanceFromSpawner, maxParticleDistanceFromSpawner);
                    float z = UnityEngine.Random.Range(-maxParticleDistanceFromSpawner, maxParticleDistanceFromSpawner);
                    Vector3 startingPosition = new Vector3(transform.position.x + x, transform.position.y, transform.position.z + z);
                    
                    float xVelocity = UnityEngine.Random.Range(-maxXOrZStartingVelocity, maxXOrZStartingVelocity);
                    float zVelocity = UnityEngine.Random.Range(-maxXOrZStartingVelocity, maxXOrZStartingVelocity);
                    Vector3 startingVelocity = new Vector3(xVelocity, 0, zVelocity);

                    GameObject newRainParticle = Instantiate(rainParticle, startingPosition, Quaternion.identity);
                    newRainParticle.GetComponent<Rigidbody>().linearVelocity = startingVelocity;
                    newRainParticle.GetComponent<Particle>().rainSpawner = this;
                    numRainParticles++;

                }
            }
        }
    }
}
