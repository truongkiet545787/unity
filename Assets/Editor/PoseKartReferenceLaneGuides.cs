using System;
using PoseKart.AI;
using PoseKart.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace PoseKart.Editor
{
    /// <summary>
    /// Adds visual-only lane and edge guides to the authored reference race.
    /// The guides follow the existing RacingLine and never add colliders.
    /// </summary>
    public static class PoseKartReferenceLaneGuides
    {
        private const string SceneName = "PoseKart_ReferenceIsland";
        private const string RootName = "Track Guide Markings";
        private const string MaterialFolder = "Assets/PoseKart/ReferenceIslandArt";
        private const float RoadEdgeOffset = 9.25f;
        private const float SurfaceOffset = 0.08f;
        private const float GuideWidth = 0.16f;
        private const float DashLength = 4.0f;
        private const float DashGap = 5.0f;

        [MenuItem("PoseKart/Reference/Add Lane Guide Markings To Current Scene")]
        public static void AddToCurrentScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                Debug.LogWarning("PoseKart: stop Play Mode and wait for compilation before adding lane guides.");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.name != SceneName)
            {
                EditorUtility.DisplayDialog(
                    "PoseKart Lane Guides",
                    "Open PoseKart_ReferenceIsland first, then run this command again.",
                    "OK");
                return;
            }

            RacingLine racingLine = UnityEngine.Object.FindFirstObjectByType<RacingLine>();
            if (racingLine == null || !racingLine.IsConfigured || racingLine.Count < 3)
            {
                EditorUtility.DisplayDialog(
                    "PoseKart Lane Guides",
                    "The scene does not contain a configured RacingLine.",
                    "OK");
                return;
            }

            GameObject oldRoot = GameObject.Find(RootName);
            if (oldRoot != null)
                Undo.DestroyObjectImmediate(oldRoot);

            GameObject root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Add track guide markings");

            Material centerMaterial = GetOrCreateMaterial(
                "TrackGuide_Center",
                new Color(0.96f, 0.91f, 0.74f, 0.92f));
            Material edgeMaterial = GetOrCreateMaterial(
                "TrackGuide_Edge",
                new Color(1.0f, 0.72f, 0.18f, 0.95f));

            CreateContinuousGuide(root.transform, racingLine, "Left Road Edge Guide", -RoadEdgeOffset, edgeMaterial);
            CreateContinuousGuide(root.transform, racingLine, "Right Road Edge Guide", RoadEdgeOffset, edgeMaterial);
            CreateDashedCenterGuide(root.transform, racingLine, centerMaterial);
            CreateSafetyBarriers(racingLine);

            EditorSceneManager.MarkSceneDirty(scene);
            if (EditorSceneManager.SaveScene(scene))
                Debug.Log("PoseKart: added visual-only center dashes and road-edge guides to the reference race.");
        }

        private static void CreateSafetyBarriers(RacingLine racingLine)
        {
            GameObject oldSafety = GameObject.Find("Reference Track Safety");
            if (oldSafety != null)
                Undo.DestroyObjectImmediate(oldSafety);

            GameObject safety = new GameObject("Reference Track Safety");
            Undo.RegisterCreatedObjectUndo(safety, "Add track safety barriers");

            for (int i = 0; i < racingLine.Count; i++)
            {
                Vector3 a = racingLine.GetPosition(i) - Vector3.up * 0.35f;
                Vector3 b = racingLine.GetPosition(i + 1) - Vector3.up * 0.35f;
                Vector3 delta = b - a;
                Vector3 flatForward = Vector3.ProjectOnPlane(delta, Vector3.up).normalized;
                if (flatForward.sqrMagnitude < 0.001f)
                    continue;

                Vector3 right = Vector3.Cross(Vector3.up, flatForward).normalized;
                float length = Vector3.ProjectOnPlane(delta, Vector3.up).magnitude;

                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 edge = (a + b) * 0.5f + right * side * 10.5f;
                    if (PoseKartReferenceIslandArt.NearShortcut(edge))
                        continue;

                    GameObject wall = new GameObject("Track Edge Guard");
                    wall.transform.SetParent(safety.transform, false);
                    wall.transform.position = edge + Vector3.up * 1.25f;
                    wall.transform.rotation = Quaternion.LookRotation(flatForward);

                    BoxCollider collider = wall.AddComponent<BoxCollider>();
                    collider.size = new Vector3(0.35f, 3f, length + 0.6f);
                    collider.isTrigger = false;

                    wall.AddComponent<TrackReturnBoundary>().Configure(right * side);
                }
            }
        }

        private static void CreateContinuousGuide(
            Transform parent,
            RacingLine racingLine,
            string name,
            float lateralOffset,
            Material material)
        {
            GameObject guide = new GameObject(name);
            guide.transform.SetParent(parent, false);
            LineRenderer line = ConfigureLine(guide, material);
            line.positionCount = racingLine.Count + 1;

            for (int i = 0; i <= racingLine.Count; i++)
                line.SetPosition(i, GuidePoint(racingLine, i, lateralOffset));
        }

        private static void CreateDashedCenterGuide(
            Transform parent,
            RacingLine racingLine,
            Material material)
        {
            GameObject root = new GameObject("Center Dashed Guide");
            root.transform.SetParent(parent, false);

            for (int i = 0; i < racingLine.Count; i++)
            {
                Vector3 start = GuidePoint(racingLine, i, 0f);
                Vector3 end = GuidePoint(racingLine, i + 1, 0f);
                Vector3 delta = end - start;
                float length = delta.magnitude;
                if (length < 0.05f)
                    continue;

                Vector3 direction = delta / length;
                for (float cursor = 0f; cursor < length; cursor += DashLength + DashGap)
                {
                    float dashEnd = Mathf.Min(cursor + DashLength, length);
                    if (dashEnd - cursor < 0.05f)
                        continue;

                    GameObject dash = new GameObject($"Center Dash {i:000}_{cursor:00.0}");
                    dash.transform.SetParent(root.transform, false);
                    LineRenderer line = ConfigureLine(dash, material);
                    line.positionCount = 2;
                    line.SetPosition(0, start + direction * cursor);
                    line.SetPosition(1, start + direction * dashEnd);
                }
            }
        }

        private static LineRenderer ConfigureLine(GameObject owner, Material material)
        {
            LineRenderer line = owner.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.sharedMaterial = material;
            line.startWidth = GuideWidth;
            line.endWidth = GuideWidth;
            line.numCornerVertices = 3;
            line.numCapVertices = 2;
            line.alignment = LineAlignment.TransformZ;
            line.textureMode = LineTextureMode.Stretch;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return line;
        }

        private static Vector3 GuidePoint(RacingLine racingLine, int index, float lateralOffset)
        {
            Vector3 point = racingLine.GetPosition(index);
            Vector3 tangent = racingLine.GetTrackTangent(index);
            Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
            point += right * lateralOffset;
            point.y -= 0.27f;
            point.y += SurfaceOffset;
            return point;
        }

        private static Material GetOrCreateMaterial(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null)
                    shader = Shader.Find("Unlit/Color");
                if (shader == null)
                    throw new InvalidOperationException("PoseKart: no unlit shader is available for lane guides.");

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);
            if (material.HasProperty("_Surface"))
                material.SetFloat("_Surface", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
