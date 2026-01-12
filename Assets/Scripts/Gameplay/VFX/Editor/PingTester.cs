using UnityEditor;
using UnityEngine;

namespace Ninja.Gameplay.VFX.Editor
{
    [CustomEditor(typeof(SoundWave2DEmitter))]
    public sealed class SoundWave2DEmitterEditor : UnityEditor.Editor
    {
        [Header("Ping Settings")]
        [SerializeField] private float pingLifetime = 1f;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            GUILayout.Space(10);

            if (GUILayout.Button("Ping"))
            {
                var emitter = (SoundWave2DEmitter)target;
                emitter.Ping(pingLifetime);
            }
        }
    }
}