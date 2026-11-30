using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PlaneGenerator))]
public class PlaneGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        PlaneGenerator generator = (PlaneGenerator)target;

        if (GUI.changed)
        {
            generator.GenerateMesh();
        }

        if (GUILayout.Button("Regenerate"))
        {
            generator.GenerateMesh();
        }
    }
}