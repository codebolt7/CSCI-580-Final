using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Pool;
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
        
        //public int numRainParticles;

        private bool collectionCheck = true;
        private IObjectPool<Particle> objectPool;

        void Awake()
        {
            objectPool = new ObjectPool<Particle>(CreateParticle, OnGetFromPool, OnReleaseToPool, OnDestroyPooledObject, collectionCheck,
                maxRainParticles, maxRainParticles);
        }

        private void OnDestroyPooledObject(Particle obj)
        {
            Destroy(obj.gameObject);
        }

        private void OnReleaseToPool(Particle obj)
        {
            obj.gameObject.SetActive(false);
        }

        private void OnGetFromPool(Particle obj)
        {
            obj.gameObject.SetActive(true);
            
            //reset position, velocity
        }

        private Particle CreateParticle()
        {
            GameObject newRainObject = Instantiate(rainParticle, this.transform);
            Particle newRainParticle = newRainObject.GetComponent<Particle>();
            newRainParticle.rainSpawner = this;
            newRainParticle.ObjectPool = objectPool;

            return newRainParticle;
        }

        void FixedUpdate()
        {
            for (int i = 0; i < rainParticlesPerUpdate; i++)
            {
                if (numRainParticles >= maxRainParticles) break;
                    
                Particle newRainParticle = objectPool.Get();

                newRainParticle.gameObject.transform.position = GetRainStartingPosition();
                    
                newRainParticle.GetComponent<Rigidbody>().linearVelocity = GetRainStartingVelocity();
                
                newRainParticle.StartRainTimer();
                    
                numRainParticles++;

            }
        }

        private Vector3 GetRainStartingPosition()
        {
            float x = UnityEngine.Random.Range(-maxParticleDistanceFromSpawner, maxParticleDistanceFromSpawner);
            float z = UnityEngine.Random.Range(-maxParticleDistanceFromSpawner, maxParticleDistanceFromSpawner);
            Vector3 startingPosition = new Vector3(transform.position.x + x, transform.position.y, transform.position.z + z);

            return startingPosition;
        }

        private Vector3 GetRainStartingVelocity()
        {
            float xVelocity = UnityEngine.Random.Range(-maxXOrZStartingVelocity, maxXOrZStartingVelocity);
            float zVelocity = UnityEngine.Random.Range(-maxXOrZStartingVelocity, maxXOrZStartingVelocity);
            Vector3 startingVelocity = new Vector3(xVelocity, 0, zVelocity);

            return startingVelocity;
        }
    }
}
