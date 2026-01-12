using UnityEditor;
using UnityEngine;

namespace Ninja.Lighting.Editor
{
    [CustomEditor(typeof(ShadowVolumeBaker2D))]
    public sealed class ShadowVolumeBaker2DEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space(10);

            var baker = (ShadowVolumeBaker2D)target;

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Bake Shadow Volume (2D)", GUILayout.Height(28)))
                {
                    Undo.RecordObject(baker, "Bake Shadow Volume (2D)");
                    baker.Bake();
                }

                if (GUILayout.Button("Select Baked Mesh", GUILayout.Height(28)))
                {
                    var mf = baker.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                        Selection.activeObject = mf.sharedMesh;
                }
            }

            EditorGUILayout.HelpBox(
                "Быстрый старт:\n" +
                "- Floor bounds берутся из Tilemap'ов на слое Floor (или из явного списка)\n" +
                "- Препятствия для света: obstaclesMask (по умолчанию слой Obstacles)\n" +
                "- Проверка: baker.IsLit(transform.position)\n" +
                "- Если включаете colliderIsTrigger: для Unity нужен convex (см. forceConvexWhenTrigger)",
                MessageType.Info
            );
        }
    }
}

