# Roomtone

**See how sound bounces around your real room, and where to put acoustic panels.**

Roomtone is a mixed reality app for PICO headsets, built in Unity with the PICO Unity Integration SDK.
Through passthrough you line up a model of your room with your real walls, then place two speakers
and your listening seat. Roomtone traces every first reflection from each speaker to your ears,
marks the exact spot on each wall where it bounces, and tells you which reflections blur your
stereo image. Fire a burst of slow-motion sound rays to watch sound travel and bounce, add panels
with one button, and hear a clap rendered for your room before and after treatment.

It is made for people setting up a home studio, a podcast corner, a hi-fi or a home cinema, who
normally find these points with a mirror and a friend, or skip the job altogether.

## What it does

- **Room alignment in passthrough:** move, turn and resize a wireframe room until it sits on your real walls.
- **Speakers and seat:** point and pull the trigger to move them; speakers aim at the seat by themselves.
- **First reflection points:** the image-source method mirrors each speaker in every wall; where the line from
  that mirror image to your seat crosses the wall is the reflection point. Each one is labelled with its
  arrival delay and level relative to the direct sound.
- **Harmful reflections in red:** a reflection that arrives within 20 ms and less than 10 dB below the direct
  sound smears stereo imaging. Those are the spots to treat.
- **Panels on/off:** press grip to place 60 cm absorbers on the red spots and see the delays, levels and the
  room's RT60 (Sabine estimate) update.
- **Sound ray burst:** press A and each speaker sends 48 rays that bounce off your walls three times,
  shown at 1/60 of real speed and coloured by bounce count.
- **Hear it:** press Y for a clap synthesised from the real reflection delays and levels plus a reverb
  tail at your room's RT60. Toggle panels and listen again.
- **Echogram panel:** on your left wrist, every reflection sorted by arrival time, with a bar chart.
- **Remembers your room:** the room alignment, speakers, seat and panel setting are saved when you leave
  align mode and when the app closes, so next time Roomtone starts in edit mode with your layout in place.
  Press B to re-align if you have redrawn the play area.

## Controls

| Action | PICO controllers | Unity Editor (no headset) |
|---|---|---|
| Switch align room / edit mode | B | E |
| Align mode: drag room | hold right trigger, move hand | not available (room stays put) |
| Align mode: turn room, set height | right stick | arrow keys |
| Align mode: set width and depth | left stick | I J K L |
| Edit mode: move speaker or seat | point, hold right trigger | point with mouse, hold left button |
| Push or pull a held object | right stick up or down | arrow keys up or down |
| Fire sound rays | A | Space |
| Panels on or off | right grip | G |
| Seat follows your head | X | H |
| Play the room clap | Y | C |
| Look around | headset | hold right mouse button and move |

## Build and run

Requirements: Unity 2022.3 LTS with Android Build Support (OpenJDK, Android SDK and NDK).

1. Open this folder in Unity Hub (Add project from disk). Unity downloads the packages in
   `Packages/manifest.json`, including the PICO Unity Integration SDK 3.4.0 from PICO's GitHub.
   If Unity asks to enable the new Input System backends, choose Yes.
2. Menu **Roomtone > 1. Configure Android player settings for PICO** (Android, IL2CPP, ARM64, API 29+).
3. **Edit > Project Settings > XR Plug-in Management > Android tab**: tick **PICO**.
4. Menu **Roomtone > 2. Create the Roomtone scene**.
5. **File > Build Settings > Build** to make `Roomtone.apk`.
6. Install on a PICO headset or the PICO emulator, for example `adb install -r Roomtone.apk`.

Press Play in the Editor to try it with mouse and keyboard. The app also starts by itself in any scene,
through `RoomtoneBootstrap`.

## Project layout

```
Assets/Roomtone/Scripts
  RoomtoneApp.cs        main app: input modes, reflection drawing, echogram, panels
  RoomModel.cs          shoebox room: surfaces, ray/box exit, Sabine RT60
  Acoustics.cs          first-order image-source solver, sphere ray directions
  RayBurst.cs           slow-motion bouncing sound rays
  ClapSynth.cs          clap rendered from the reflection paths plus an RT60 tail
  RoomtoneXrRig.cs      head and controller tracking, Editor fallback controls
  RoomtonePlatform.cs   PICO SDK calls: passthrough (PXR_Manager) and haptics (PXR_Input)
  RoomtoneMaterials.cs  shared unlit materials, labels and lines
  RoomtoneLayout.cs     saves and restores the room layout between sessions
  RoomtoneBootstrap.cs  starts the app in any scene
  Grabbable.cs          objects you can point at and move
Assets/Roomtone/Editor
  RoomtoneSetup.cs      menu items for Android settings and the scene
```

## Limits and next steps

- The room is a shoebox model. Rooms with alcoves or slanted ceilings need PICO scene understanding,
  which is the planned next step.
- Levels use distance only; surfaces reflect equally at all frequencies.
- Second-order reflections and bass modes are not modelled yet.

## AI use

Built with AI assistance (Anthropic's Claude) for the PICO Space Program "Build with AI" competition.

## License

MIT, see LICENSE.
