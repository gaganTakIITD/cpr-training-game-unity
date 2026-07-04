using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// Builds a stylised low-poly human patient lying supine (face up) entirely from primitives.
    /// No external model or animation files required. Body lies along +Z (head) to -Z (feet).
    /// </summary>
    public static class ProceduralPatientFactory
    {
        public struct PatientRig
        {
            public GameObject Root;
            public Transform ChestBone;
            public Transform HeadBone;
            public Vector3 ChestTopWorld;
            public bool IsHumanoid;
        }

        private static readonly Color Skin = new Color(0.95f, 0.80f, 0.69f);
        private static readonly Color SkinShadow = new Color(0.85f, 0.66f, 0.55f);
        private static readonly Color Gown = new Color(0.34f, 0.60f, 0.82f);
        private static readonly Color GownDark = new Color(0.26f, 0.48f, 0.70f);
        private static readonly Color Pants = new Color(0.30f, 0.34f, 0.42f);
        private static readonly Color Hair = new Color(0.18f, 0.13f, 0.10f);
        private static readonly Color Dark = new Color(0.10f, 0.09f, 0.09f);

        private const float BodyY = 0.16f;

        public static PatientRig Create(Vector3 worldPosition)
        {
            var root = new GameObject("Patient");
            root.transform.position = worldPosition;

            // --- Torso / pelvis ---
            AddBox("Pelvis", root.transform, new Vector3(0f, BodyY, -0.30f), new Vector3(0.42f, 0.22f, 0.36f), Pants);
            AddBox("Torso", root.transform, new Vector3(0f, BodyY + 0.02f, 0.04f), new Vector3(0.46f, 0.24f, 0.66f), Gown);
            AddBox("Collar", root.transform, new Vector3(0f, BodyY + 0.05f, 0.34f), new Vector3(0.40f, 0.16f, 0.14f), GownDark);

            AddSphere("ShoulderL", root.transform, new Vector3(-0.27f, BodyY + 0.02f, 0.30f), new Vector3(0.22f, 0.20f, 0.22f), Gown);
            AddSphere("ShoulderR", root.transform, new Vector3(0.27f, BodyY + 0.02f, 0.30f), new Vector3(0.22f, 0.20f, 0.22f), Gown);

            // --- Chest compression pad (the interactive target) ---
            var chest = AddBox("Chest", root.transform, new Vector3(0f, BodyY + 0.15f, 0.16f), new Vector3(0.34f, 0.11f, 0.32f), Skin);
            AddBox("Sternum", chest.transform, new Vector3(0f, 0.35f, 0f), new Vector3(0.28f, 0.4f, 0.55f), SkinShadow);

            // --- Neck + head on an unscaled pivot so face features stay clean ---
            AddCapsule("Neck", root.transform, new Vector3(0f, BodyY + 0.06f, 0.46f), 0.075f, 0.14f, Skin,
                Quaternion.Euler(90f, 0f, 0f));

            var headPivot = new GameObject("Head");
            headPivot.transform.SetParent(root.transform, false);
            headPivot.transform.localPosition = new Vector3(0f, BodyY + 0.10f, 0.62f);

            AddSphere("HeadMesh", headPivot.transform, new Vector3(0f, 0f, 0.02f), new Vector3(0.27f, 0.30f, 0.32f), Skin);
            AddSphere("Hair", headPivot.transform, new Vector3(0f, -0.01f, -0.05f), new Vector3(0.30f, 0.31f, 0.30f), Hair);
            AddBox("EyeL", headPivot.transform, new Vector3(-0.07f, 0.11f, 0.06f), new Vector3(0.06f, 0.018f, 0.03f), Dark);
            AddBox("EyeR", headPivot.transform, new Vector3(0.07f, 0.11f, 0.06f), new Vector3(0.06f, 0.018f, 0.03f), Dark);
            AddBox("BrowL", headPivot.transform, new Vector3(-0.07f, 0.14f, 0.04f), new Vector3(0.07f, 0.015f, 0.02f), Hair);
            AddBox("BrowR", headPivot.transform, new Vector3(0.07f, 0.14f, 0.04f), new Vector3(0.07f, 0.015f, 0.02f), Hair);
            AddSphere("Nose", headPivot.transform, new Vector3(0f, 0.08f, 0.12f), new Vector3(0.05f, 0.05f, 0.06f), Skin);
            AddBox("Mouth", headPivot.transform, new Vector3(0f, 0.04f, 0.13f), new Vector3(0.09f, 0.02f, 0.04f), SkinShadow);
            AddSphere("EarL", headPivot.transform, new Vector3(-0.14f, 0.0f, 0f), new Vector3(0.05f, 0.09f, 0.07f), Skin);
            AddSphere("EarR", headPivot.transform, new Vector3(0.14f, 0.0f, 0f), new Vector3(0.05f, 0.09f, 0.07f), Skin);

            // --- Arms at the sides ---
            BuildArm(root.transform, -1f);
            BuildArm(root.transform, +1f);

            // --- Legs ---
            BuildLeg(root.transform, -1f);
            BuildLeg(root.transform, +1f);

            var visual = root.AddComponent<PatientVisualController>();
            visual.SetChestBone(chest.transform);
            visual.SetHeadBone(headPivot.transform);

            Vector3 chestTop = chest.transform.position + Vector3.up * 0.06f;

            return new PatientRig
            {
                Root = root,
                ChestBone = chest.transform,
                HeadBone = headPivot.transform,
                ChestTopWorld = chestTop
            };
        }

        private static void BuildArm(Transform root, float side)
        {
            string s = side < 0 ? "L" : "R";
            float x = 0.30f * side;

            var upper = AddCapsule("UpperArm" + s, root, new Vector3(x, BodyY + 0.02f, 0.18f), 0.065f, 0.24f, Gown,
                Quaternion.Euler(90f, 0f, 12f * side));
            var fore = AddCapsule("ForeArm" + s, root, new Vector3(x + 0.02f * side, BodyY + 0.02f, -0.12f), 0.06f, 0.22f, Skin,
                Quaternion.Euler(90f, 0f, 8f * side));
            AddSphere("Hand" + s, root, new Vector3(x + 0.03f * side, BodyY + 0.02f, -0.34f), new Vector3(0.13f, 0.09f, 0.16f), Skin);
        }

        private static void BuildLeg(Transform root, float side)
        {
            string s = side < 0 ? "L" : "R";
            float x = 0.12f * side;

            AddCapsule((side < 0 ? "LeftLeg" : "RightLeg"), root, new Vector3(x, BodyY, -0.58f), 0.10f, 0.24f, Pants,
                Quaternion.Euler(90f, 0f, 0f));
            AddCapsule("Shin" + s, root, new Vector3(x, BodyY - 0.01f, -0.92f), 0.085f, 0.20f, Pants,
                Quaternion.Euler(90f, 0f, 0f));
            AddBox("Foot" + s, root, new Vector3(x, BodyY + 0.03f, -1.14f), new Vector3(0.15f, 0.16f, 0.20f), Skin);
        }

        private static GameObject AddBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Color color)
            => AddPrimitive(name, PrimitiveType.Cube, parent, localPos, scale, color, Quaternion.identity);

        private static GameObject AddSphere(string name, Transform parent, Vector3 localPos, Vector3 scale, Color color)
            => AddPrimitive(name, PrimitiveType.Sphere, parent, localPos, scale, color, Quaternion.identity);

        private static GameObject AddCapsule(string name, Transform parent, Vector3 localPos, float radius, float halfHeight,
            Color color, Quaternion localRot)
        {
            var scale = new Vector3(radius * 2f, halfHeight, radius * 2f);
            return AddPrimitive(name, PrimitiveType.Capsule, parent, localPos, scale, color, localRot);
        }

        private static GameObject AddPrimitive(string name, PrimitiveType type, Transform parent,
            Vector3 localPos, Vector3 scale, Color color, Quaternion localRot)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = CPRMaterialLibrary.GetColor(color);

            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(col);
                else
                    Object.DestroyImmediate(col);
            }
            return go;
        }
    }

    public static class CPRMaterialLibrary
    {
        private static Material _floor;
        private static Material _wall;

        public static Material GetColor(Color c)
        {
            return CPRShaderUtility.CreateColorMaterial(c);
        }

        public static Material Floor
        {
            get
            {
                if (_floor == null)
                {
                    _floor = GetColor(new Color(0.88f, 0.9f, 0.92f));
                    if (_floor.HasProperty("_Smoothness"))
                        _floor.SetFloat("_Smoothness", 0.35f);
                }
                return _floor;
            }
        }

        public static Material Wall
        {
            get
            {
                if (_wall == null)
                {
                    _wall = GetColor(new Color(0.75f, 0.82f, 0.88f));
                    if (_wall.HasProperty("_Smoothness"))
                        _wall.SetFloat("_Smoothness", 0.1f);
                }
                return _wall;
            }
        }
    }
}
