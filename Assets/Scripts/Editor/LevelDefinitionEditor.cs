using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(LevelDefinition))]
public class LevelDefinitionEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawPropertiesExcluding(
            serializedObject,
            "m_Script",
            "configurePlayerInput",
            "moveLeftInputLimit",
            "moveRightInputLimit",
            "jumpInputLimit",
            "dashInputLimit");

        EditorGUILayout.Space(8f);
        LevelInputRestrictionUI.DrawRestrictionSection(serializedObject, (LevelDefinition)target);

        serializedObject.ApplyModifiedProperties();
    }
}
