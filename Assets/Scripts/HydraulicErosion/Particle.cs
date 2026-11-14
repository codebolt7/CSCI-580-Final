using System;
using UnityEngine;

namespace HydraulicErosion
{
    public class Particle : MonoBehaviour
    {
        public RainSpawning rainSpawner;
        
        private bool hasSediment;
        private float particleLifetimeRemainingInSeconds = 5.0f;
        private float erosionSpeed = 10.0f;
        private float depositSpeed = 2.0f;
        
        void Update()
        {
            particleLifetimeRemainingInSeconds -= Time.deltaTime;
            if (particleLifetimeRemainingInSeconds <= 0)
            {
                Evaporate();
            }
            
            //if speed > erosionSpeed, erode

            //if speed < depositSpeed & hasSediment, deposit
            
            //if off the map, destroy/evaporate
        }

        private void Erode()
        {
            //remove height from the land
            hasSediment = true;
        }

        private void Deposit()
        {
            //add height to land
            hasSediment = false;
        }

        private void Evaporate()
        {
            if (hasSediment)
            {
                Deposit();
            }

            rainSpawner.numRainParticles--;
            Destroy(gameObject);
        }
    }
}
