using UnityEngine;
using System.Collections.Generic;
using System.Text;

#if UNITY_EDITOR
using UnityEditor;
#endif

public enum PrologueSpeaker
{
    Student,
    Principal
}

public enum StudentExpression
{
    NoChange,
    Flat,
    Angry,
    Sad
}

public enum PrincipalExpression
{
    NoChange,
    Smile,
    Tired,
    Angry
}

[System.Serializable]
public class DialogueLine
{
    public PrologueSpeaker speaker;
    public StudentExpression studentExpression = StudentExpression.Flat;
    public PrincipalExpression principalExpression = PrincipalExpression.Smile;

    [TextArea(2, 4)]
    public string sentence;
}

[CreateAssetMenu(fileName = "NewPrologueDialogue", menuName = "Scientia/Prologue Dialogue Data")]
public class PrologueDialogueData : ScriptableObject
{
    public TextAsset csvSourceFile;
    public List<DialogueLine> lines = new List<DialogueLine>();

    public void ImportFromCsv()
    {
        if (csvSourceFile == null)
        {
            Debug.LogWarning("[PrologueDialogueData] Masukkan file .csv ke slot CSV File terlebih dahulu.");
            return;
        }

        lines.Clear();
        string cleanCsv = csvSourceFile.text.TrimStart('\uFEFF');
        List<List<string>> rows = ParseCsv(cleanCsv);

        for (int i = 0; i < rows.Count; i++)
        {
            List<string> cols = rows[i];
            if (cols.Count < 3) continue;

            string rawSpeaker = cols[0].Trim().TrimStart('\uFEFF');
            string rawExpr = cols[1].Trim();
            string rawSentence = cols[2].Trim();

            if (i == 0 && (rawSpeaker.Equals("Name", System.StringComparison.OrdinalIgnoreCase) ||
                           rawSpeaker.Equals("Speaker", System.StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            if (string.IsNullOrEmpty(rawSpeaker) && string.IsNullOrEmpty(rawSentence))
            {
                continue;
            }

            DialogueLine line = new DialogueLine();
            line.sentence = rawSentence;

            if (rawSpeaker.Equals("Principal", System.StringComparison.OrdinalIgnoreCase))
            {
                line.speaker = PrologueSpeaker.Principal;
                line.studentExpression = StudentExpression.NoChange;
                line.principalExpression = ParsePrincipalExpression(rawExpr);
            }
            else
            {
                line.speaker = PrologueSpeaker.Student;
                line.principalExpression = PrincipalExpression.NoChange;
                line.studentExpression = ParseStudentExpression(rawExpr);
            }

            lines.Add(line);
        }

        Debug.Log($"[PrologueDialogueData] Berhasil mengimpor {lines.Count} baris dialog dari CSV.");
    }

    private StudentExpression ParseStudentExpression(string value)
    {
        if (string.IsNullOrEmpty(value)) return StudentExpression.NoChange;
        if (System.Enum.TryParse(value, true, out StudentExpression result)) return result;
        return StudentExpression.Flat;
    }

    private PrincipalExpression ParsePrincipalExpression(string value)
    {
        if (string.IsNullOrEmpty(value)) return PrincipalExpression.NoChange;
        if (System.Enum.TryParse(value, true, out PrincipalExpression result)) return result;
        return PrincipalExpression.Smile;
    }

    private List<List<string>> ParseCsv(string csvText)
    {
        List<List<string>> result = new List<List<string>>();
        List<string> currentRow = new List<string>();
        StringBuilder currentCell = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < csvText.Length; i++)
        {
            char c = csvText[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < csvText.Length && csvText[i + 1] == '"')
                    {
                        currentCell.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    currentCell.Append(c);
                }
            }
            else
            {
                if (c == '"')
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    currentRow.Add(currentCell.ToString());
                    currentCell.Length = 0;
                }
                else if (c == '\r')
                {
                    continue;
                }
                else if (c == '\n')
                {
                    currentRow.Add(currentCell.ToString());
                    result.Add(currentRow);
                    currentRow = new List<string>();
                    currentCell.Length = 0;
                }
                else
                {
                    currentCell.Append(c);
                }
            }
        }

        if (currentCell.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(currentCell.ToString());
            result.Add(currentRow);
        }

        return result;
    }
}

#if UNITY_EDITOR
[CustomPropertyDrawer(typeof(DialogueLine))]
public class DialogueLineDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        SerializedProperty sentenceProp = property.FindPropertyRelative("sentence");
        float lineHeight = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;
        float sentenceHeight = EditorGUI.GetPropertyHeight(sentenceProp, true);
        return (lineHeight * 2f) + sentenceHeight + (spacing * 3f);
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        SerializedProperty speakerProp = property.FindPropertyRelative("speaker");
        SerializedProperty studentExprProp = property.FindPropertyRelative("studentExpression");
        SerializedProperty principalExprProp = property.FindPropertyRelative("principalExpression");
        SerializedProperty sentenceProp = property.FindPropertyRelative("sentence");

        float lineHeight = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;

        Rect r1 = new Rect(position.x, position.y, position.width, lineHeight);
        EditorGUI.PropertyField(r1, speakerProp, new GUIContent("Speaker"));

        Rect r2 = new Rect(position.x, r1.yMax + spacing, position.width, lineHeight);
        if ((PrologueSpeaker)speakerProp.enumValueIndex == PrologueSpeaker.Student)
        {
            EditorGUI.PropertyField(r2, studentExprProp, new GUIContent("Student Expression"));
        }
        else
        {
            EditorGUI.PropertyField(r2, principalExprProp, new GUIContent("Principal Expression"));
        }

        float sentenceHeight = EditorGUI.GetPropertyHeight(sentenceProp, true);
        Rect r3 = new Rect(position.x, r2.yMax + spacing, position.width, sentenceHeight);
        EditorGUI.PropertyField(r3, sentenceProp, new GUIContent("Sentence"));

        EditorGUI.EndProperty();
    }
}

[CustomEditor(typeof(PrologueDialogueData))]
public class PrologueDialogueDataEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        PrologueDialogueData data = (PrologueDialogueData)target;

        EditorGUILayout.LabelField("Import Otomatis dari CSV", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("csvSourceFile"), new GUIContent("CSV File"));

        if (GUILayout.Button("Import / Timpa Lines dari CSV", GUILayout.Height(28)))
        {
            Undo.RecordObject(data, "Import Dialogue CSV");
            data.ImportFromCsv();
            EditorUtility.SetDirty(data);
        }

        EditorGUILayout.Space(10);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("lines"), new GUIContent($"Dialogue Lines ({data.lines.Count})"), true);

        serializedObject.ApplyModifiedProperties();
    }
}
#endif