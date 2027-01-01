<h1 align="center">VR Bullet Game</h1>

<p align="center">
  <strong>Hold the trigger to draw a shot. Release it to see if your plan works.</strong><br>
  Unity 6000.7.1f1 · C# · OpenXR · Meta Quest 2
</p>

<p align="center">
  <a href="#how-to-play">How to play</a> ·
  <a href="#run-in-unity">Run in Unity</a> ·
  <a href="#explore-the-code">Explore the code</a>
</p>

A target is behind cover. You can steer the bullet around the obstacle, but can you open a gate with your other hand at just the right moment? **VR Bullet Game** turns each shot into a two-handed timing puzzle across **110 contracts in 11 chapters**.

## How to play

1. **Pick a contract.** Grab a stack at the desk and use the trigger to flip through the jobs. Put a contract in the machine and pull the lever.
2. **Plan the shot.** Hold the right trigger to record the bullet’s path. Watch the red trail and use your left hand to operate the room’s tools. Green previews show how objects will move.
3. **Release the trigger.** The bullet follows your recorded route as the room replays your actions. Hit the targets and spare anything marked **Keep Safe**.

Try the mechanics in the **shooting range** or pull a completed job from the **archive drawer** to replay it.

### Three twists on the same shot

| Mechanic | What changes |
| --- | --- |
| Dual Shots | Record a separate bullet with each hand. |
| Laser Trail | Charge sections of the path with the left trigger, then fire them all at once. |
| Time Theft | Stop one moving object and give its stolen time to another. |

The final chapter, **The Blacklist**, combines mechanics from earlier rooms.

## Run in Unity

1. Clone the repository.

   ```sh
   git clone https://github.com/KarolDebiec/VR-Bullet-Game.git
   ```

2. Open the cloned folder in Unity Hub with **Unity 6000.7.1f1** and Android Build Support, including the SDK, NDK, and OpenJDK.
3. Open [SampleScene.unity](./Assets/Game/Scenes/SampleScene.unity). In **File → Build Profiles**, switch to Android.
4. Connect a developer-enabled Quest headset, authorize USB debugging, and select **Build and Run**.

The project configures OpenXR for Android. The standalone XR provider list is empty, so use the headset build to test controller input.

## Explore the code

| Script | What it does |
| --- | --- |
| [RangeTake.cs](./Assets/Game/Scripts/Range/RangeTake.cs) | Records and replays one pistol’s shot and checks what it hit. |
| [RangeRoom.cs](./Assets/Game/Scripts/Range/RangeRoom.cs) | Coordinates controller input and playback in the range and contract rooms. |
| [ContractDesk.cs](./Assets/Game/Scripts/Environment/ContractDesk.cs) | Organizes chapter stacks and completed jobs. |
