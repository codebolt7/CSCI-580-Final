using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Serialization;
using Random = Unity.Mathematics.Random;

namespace HydraulicErosion
{
    public class RainSpawning : MonoBehaviour
    {
        public GameObject rainParticle;
        public int maxRainParticles;
        public float rainParticlesPerUpdate;
        public float maxParticleDistanceFromSpawner;
        public float rainXVelocity;
        public float rainZVelocity;
        public float rainXVelocityVariation;
        public float rainZVelocityVariation;

        private float untilNextRainParticle;
        
        
        public int numRainParticles;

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
            if (!obj.GetComponent<Rigidbody>().isKinematic) obj.GetComponent<Rigidbody>().linearVelocity = new Vector3(0, 0, 0);
            numRainParticles--;
        }

        private void OnGetFromPool(Particle obj)
        {
            obj.gameObject.SetActive(true);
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
            if (rainParticlesPerUpdate < 1)
            {
                untilNextRainParticle += rainParticlesPerUpdate;
            }
            else
            {
                for (int i = 0; i < rainParticlesPerUpdate; i++)
                {
                    SpawnRainParticle();
                }
            }

            if (untilNextRainParticle > 1)
            {
                SpawnRainParticle();
                untilNextRainParticle -= 1;
            }
        }


        private void SpawnRainParticle()
        {
            if (numRainParticles >= maxRainParticles) return;
                    
            Particle newRainParticle = objectPool.Get();

            newRainParticle.gameObject.transform.position = GetRainStartingPosition();
                    
                if (!newRainParticle.GetComponent<Rigidbody>().isKinematic) newRainParticle.GetComponent<Rigidbody>().linearVelocity = GetRainStartingVelocity();
            newRainParticle.GetComponent<Rigidbody>().linearVelocity = GetRainStartingVelocity();
                
            newRainParticle.StartRainTimer();
                    
            numRainParticles++;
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
            float xVelocity = UnityEngine.Random.Range(rainXVelocity - rainXVelocityVariation, rainXVelocity + rainXVelocityVariation);
            float zVelocity = UnityEngine.Random.Range(rainZVelocity - rainZVelocityVariation, rainZVelocity + rainXVelocityVariation);
            Vector3 startingVelocity = new Vector3(xVelocity, 0, zVelocity);

            return startingVelocity;
        }
    }
}
