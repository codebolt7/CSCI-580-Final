To run the project, ensure you run it from the Marching Cubes scene inside the Marching Cubes folder.

## Guide
In the marching Cubes scene, there is a RainSpawner object, that can be manually enabled in the editor to simulate rain evenly across the default terrain size. 
The RainSpawner prefab can be found in the Weather (julia) folder. To switch between the unity based particle system and the compute shader particles, just switch which script is enabled (RainSpawning.cs for unity physics, ParticleComputeShader.cs for compute shader particles). Both scripts pull from the same set of variables on the rain spawning component, so you only need to adjust the variables there to see either change. To update the compute shader after changing the variables, hit "Start Compute Shader" on it, and the compute particles will restart with the updated variables. These instructions also apply to the RainSpawner object already existing in the MarchingCubes scene. 

## Works
Skye's work can be found under scripts -> HydraulicErosion.
Damon's work can be found in the marching cubes folder.
Jas's work can be found primarily under the material's folder.
Julia's work can be found under the Weather (julia) folder.
