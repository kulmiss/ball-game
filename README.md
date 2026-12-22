# Ball game (working title: Savanna to Summit)

A 3D ball-rolling game for Android phones, made with Unity 6.7 LTS (6000.7.1f1).

- `Assets/Game/Core`: the game itself (physics, tracks, obstacles, levels, coins, 3D models). Plain C#, no Unity needed.
- `Assets/Game/App`: Unity side (drawing, input, sound, screens, saving).
- `Assets/Game/Editor`: menu **Ball Game** in Unity: set up the project and build the phone app.
- `Assets/Game/Tests`: rule and physics tests. `Assets/Game/PlayTests`: a robot plays the real game in Unity.
- `tools`: runs the tests, the robot player and a browser preview without Unity.

## First time
1. Open the folder in Unity 6000.7.1f1 with Android Build Support.
2. Choose **Ball Game > Set up project**.
3. Open `Assets/Game/Main.unity` and press Play.

## Checks without Unity (.NET 10)
    dotnet test tools/tests -c Release
    dotnet build tools/unitycheck -c Release

Signing keys and passwords must never be added to this repository.
Fonts: Lilita One and Baloo 2, under the SIL Open Font License (see `Assets/Game/Licenses`).
