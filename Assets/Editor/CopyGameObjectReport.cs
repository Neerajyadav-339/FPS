
using UnityEngine;
using UnityEditor;
using System.Text;

public class CopyGameObjectReport
{
    [MenuItem("Tools/Copy Selected GameObject Report")]
    private static void CopyReport()
    {
        GameObject selected = Selection.activeGameObject;

        if (selected == null)
        {
            Debug.LogWarning("Select a GameObject first.");
            return;
        }

        StringBuilder report = new StringBuilder();

        report.AppendLine("GAMEOBJECT: " + selected.name);
        report.AppendLine("ACTIVE: " + selected.activeSelf);
        report.AppendLine("SCENE: " + selected.scene.name);

        foreach (Component component in selected.GetComponents<Component>())
        {
            if (component == null)
                continue;

            report.AppendLine("\n========== " +
                component.GetType().Name + " ==========");

            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty property = serialized.GetIterator();

            while (property.NextVisible(true))
            {
                string value = "";

                switch (property.propertyType)
                {
                    case SerializedPropertyType.Boolean:
                        value = property.boolValue.ToString();
                        break;

                    case SerializedPropertyType.Integer:
                        value = property.intValue.ToString();
                        break;

                    case SerializedPropertyType.Float:
                        value = property.floatValue.ToString();
                        break;

                    case SerializedPropertyType.String:
                        value = property.stringValue;
                        break;

                    case SerializedPropertyType.ObjectReference:
                        value = property.objectReferenceValue != null
                            ? property.objectReferenceValue.name
                            : "None";
                        break;

                    case SerializedPropertyType.Enum:
                        if (property.enumDisplayNames != null &&
                            property.enumValueIndex >= 0 &&
                            property.enumValueIndex < property.enumDisplayNames.Length)
                        {
                            value = property.enumDisplayNames[property.enumValueIndex];
                        }
                        else
                        {
                            value = property.enumValueIndex.ToString();
                        }
                        break;

                    case SerializedPropertyType.Vector2:
                        value = property.vector2Value.ToString();
                        break;

                    case SerializedPropertyType.Vector3:
                        value = property.vector3Value.ToString();
                        break;

                    case SerializedPropertyType.Vector4:
                        value = property.vector4Value.ToString();
                        break;

                    default:
                        value = property.propertyType.ToString();
                        break;
                }

                report.AppendLine(property.propertyPath + " = " + value);
            }
        }

        EditorGUIUtility.systemCopyBuffer = report.ToString();

        Debug.Log("GameObject report copied to clipboard.");
    }
}
