# Add a real, good-looking patient (Mixamo) — 5 minutes

The default patient is built from primitive shapes so the game runs with zero downloads.
To get a **real human model with real animation**, use **Mixamo** (free, by Adobe).

---

## 1. Download a character + a laying pose (free)

1. Go to **https://www.mixamo.com** and sign in with a free Adobe account.
2. **Characters** tab → pick any character you like (e.g. *"Remy"*, *"Sophie"*, *"Manuel"*).
3. **Animations** tab → search for a laying/collapsed pose. Good ones:
   - **"Laying"**, **"Sleeping"**, **"Dying Backwards"**, or **"Falling Back Death Pose"**
   - Pick one that ends with the person **on their back, face up**.
4. Click **Download** with these settings:
   - Format: **FBX** (`.fbx`)
   - Skin: **With Skin**
   - Frames per Second: 30, Keyframe Reduction: none

You'll get one `.fbx` file that contains the character **and** the laying animation.

> No laying animation? Just download the character **With Skin, T-pose**. The setup will
> lay it flat automatically (you can fine-tune the rotation afterwards).

---

## 2. Put it in Unity

1. Drag the downloaded `.fbx` into this folder: **`Assets/Characters/`**
2. Select the `.fbx` in the Project window.
3. Menu bar → **CPR Game → Character → 1. Prepare Selected FBX (Humanoid)**
   *(this sets the rig to Humanoid so bones can be found)*

---

## 3. Make it the patient (one click)

1. Drag the `.fbx` from the Project window **into the Scene** (Hierarchy).
2. Select it in the **Hierarchy**.
3. Menu bar → **CPR Game → Character → 2. Use Selected Model As Patient**

That's it. The script will:
- scale it to human size and lay it on the mat,
- find the chest bone and wire **compression + breathing**,
- point the **rescuer hands, camera, and feedback** at the real chest,
- hide the old blocky patient.

Press **Play** → **SPACE / Left-Click** to compress.

---

## Fixing small things

| Problem | Fix |
|---------|-----|
| Head is on the wrong side | **CPR Game → Character → Flip Patient 180°** |
| Model floats / sinks | Move it in the Scene, then run **Flip Patient 180°** again to re-drop it onto the mat |
| Character stands up instead of lying | You downloaded a standing animation — re-download a *laying* one, or it will be laid flat automatically |
| Chest doesn't move on compression | Make sure step 1 (Humanoid rig) was done for the FBX |

---

## Want to go back to the primitive patient?
**CPR Game → Rebuild Complete Scene** (only do this if there is no imported character —
it rebuilds the blocky version).
