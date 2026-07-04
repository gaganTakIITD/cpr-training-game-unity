# CPR Game — Unity 6000.5 (Complete Project)

**Target version:** Unity **6000.5.x** (Unity 6.5)

## What was wrong before

The scene looked **empty** because only a camera + light were saved. Everything else was supposed to appear only when you pressed Play — and that failed silently on Unity 6.

**Now:** The project **auto-builds the full scene when Unity opens**. You will see Patient, UI, GameManager, Floor in the Hierarchy **before** pressing Play.

---

## Step-by-step (from nothing)

### 1. Open in Unity Hub
- **Add** → select folder `d:\game_Design`
- Open with **Unity 6000.5**

### If you see red errors about `TreeViewItem` / Input System

That was an **old Input System package** incompatible with Unity 6000.5. It has been **removed** from this project — the game uses normal keyboard/mouse only.

1. **Close Unity** completely  
2. **Reopen** the project  
3. Wait for packages to refresh — errors should disappear  

If errors persist: delete the `Library` folder in `d:\game_Design`, then reopen Unity (full reimport, takes ~5 min).

---
- Unity downloads **URP (Universal Render Pipeline)** — required on Unity 6, Built-in is deprecated
- Wait until the bottom progress bar finishes
- URP is configured automatically (`Assets/Settings/CPR_URP_Pipeline.asset`)
- If materials are pink: **CPR Game → Setup URP Pipeline**, then **Rebuild Complete Scene**

### 3. Check Hierarchy (left panel)
You should see ALL of these **without pressing Play**:

```
Directional Light
Main Camera            (has cinematic CPRCameraController)
Patient
  ├── Pelvis / Torso / Chest (+Sternum)
  ├── Neck / Head (face: eyes, nose, mouth, ears, hair)
  ├── Arms (upper + forearm + hands)
  ├── Legs (thigh + shin + feet)
  ├── RescuerHands       (animated, press the chest)
  └── CPRFeedback        (flash + floating PERFECT/PUSH HARDER popups)
GameManager             (+ CPRAudioManager + Metronome)
CompressionSystem
StepSequence
EventSystem
UI                      (Title, live BPM, feedback, meters, buttons)
Floor / BackWall / WallLeft / WallRight / Ceiling / CeilingLight
PatientMat / AEDStation / MedicalCart / RoomLabel
```

> This build bumps the content version, so Unity **rebuilds the scene once automatically** the first time you open it with these scripts. You will get the new 3D character, not the old blocky one.

### 4. Press Play
- Click the **Play** triangle
- Press **SPACE** or **left click** on the patient for compressions
- Use buttons: **Tutorial**, **Practice**, **Assessment**

---

## Want a REAL human character (not the blocky one)?

The built-in patient is made of primitive shapes so it runs with zero downloads.
For a proper rigged, animated human, follow **`Assets/Characters/HOW_TO_ADD_A_REAL_CHARACTER.md`**
— download one free Mixamo character, then two menu clicks
(**CPR Game → Character → 1. Prepare…**, then **2. Use Selected Model As Patient**)
wire it up automatically (compression, breathing, camera, hands).

---

## If Hierarchy is still empty

Menu bar → **CPR Game → Rebuild Complete Scene**

Wait a few seconds, then check Hierarchy again.

---

## Controls

| Input | Action |
|-------|--------|
| **Space** | Chest compression |
| **Left mouse** | Chest compression |
| **Hold** key/click | Deeper compression |
| **E** | Next tutorial step |
| UI buttons | Change mode / restart |

---

## What's included (complete)

| Feature | Status |
|---------|--------|
| 3D patient (body, face, gown, limbs, hands, feet) | Built in scene |
| Animated rescuer hands pressing the chest | Yes |
| Chest compression + idle breathing animation | Yes |
| Cinematic camera with per-compression "kick" | Yes |
| Procedural audio (thump, click, success, fail, metronome) | Generated in code |
| Visual feedback (chest flash + floating popups) | Yes |
| Live BPM readout + PERFECT/PUSH HARDER/FASTER ratings | Yes |
| Clinical room (walls, ceiling light, mat, AED, cart) | Yes |
| Full UI + scoring + best streak | Yes |
| Tutorial / Practice / Assessment modes | Yes |
| Materials saved in Assets/Materials | Yes |
| Legacy keyboard/mouse input (no Input System dependency) | Yes |
| URP shader support (Unity 6) | Yes |

---

## Manual rebuild

**CPR Game → Rebuild Complete Scene** — use if anything breaks.

---

## Still need help?

Send a screenshot of:
1. **Hierarchy** panel
2. **Console** panel (any red errors)
