# PoseKart VPP Experimental

This folder is an isolated Vehicle Physics Pro test area.

## Prefab

`PoseKart VPP Experimental.prefab` is copied from the VPP Sport Coupe prefab.
It uses Vehicle Physics Pro as its only vehicle physics controller and is not connected to:

- `PoseKart_NetworkPlayer`
- `PoseKart_NetworkAI`
- PoseKart Nitro or stunt logic
- PoseKart NGO ownership, RPCs, or race state

The prefab also contains `PoseKartVppExperimentalInput`, a test-only Input System bridge. It reads WASD/arrow keys and writes directly to VPP's external throttle, brake, and steering fields so the experiment does not depend on the project's legacy axis settings.

## Test setup

1. Open `PoseKart VPP Experimental.unity` in this folder.
2. Press Play. The scene is copied from the VPP Sport Coupe getting-started scene and uses the experimental prefab instance.
3. Use the prefab's `VPStandardInput` for keyboard control.
4. Keep the original PoseKart prefabs out of this scene.
5. Test steering, acceleration, braking, wheel suspension, reset, and collision behavior.

The original VPP demo assets remain unchanged. If the scene needs to be rebuilt, drag `PoseKart VPP Experimental.prefab` into a copy of the VPP getting-started scene instead of editing the PoseKart race scenes.

## Important project precautions

- Do not import the VPP Tags and Layers package over the PoseKart project without checking the collision matrix first. VPP recommends User Layer 8 for Vehicles, while PoseKart currently uses that layer for PoseKartLand.
- Do not add `VehicleBase`, `VPVehicleController`, or `VPWheelCollider` to the PoseKart network prefabs. That would create a second physics authority on the same vehicle.
- This prefab is a physics comparison/prototype only. It does not prove that VPP is compatible with PoseKart multiplayer or stunt gameplay.
