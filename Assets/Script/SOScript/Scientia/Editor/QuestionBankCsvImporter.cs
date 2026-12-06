#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SchoolTheTeach.Scientia
{
    [CustomEditor(typeof(QuestionBankSO))]
    public class QuestionBankCsvImporter : Editor
    {
        private bool overwriteExisting = false;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space(12);
            EditorGUILayout.LabelField("Import Soal dari CSV", EditorStyles.boldLabel);

            overwriteExisting = EditorGUILayout.Toggle("Timpa soal lama (Overwrite)", overwriteExisting);

            if (GUILayout.Button("Import CSV ke Question Bank...", GUILayout.Height(30)))
            {
                string path = EditorUtility.OpenFilePanel("Pilih File CSV Soal", Application.dataPath, "csv");
                if (!string.IsNullOrEmpty(path))
                {
                    ImportCsv((QuestionBankSO)target, path, overwriteExisting);
                }
            }
        }

        private static void ImportCsv(QuestionBankSO bank, string filePath, bool overwrite)
        {
            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            if (lines.Length == 0)
            {
                Debug.LogWarning("File CSV kosong.");
                return;
            }

            FieldInfo questionsField = typeof(QuestionBankSO).GetField(
                "questions",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
            );
            FieldInfo textField = typeof(Question).GetField(
                "text",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
            );
            FieldInfo answersField = typeof(Question).GetField(
                "acceptedAnswers",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
            );

            if (questionsField == null || textField == null || answersField == null)
            {
                Debug.LogError("Gagal menemukan field 'questions', 'text', atau 'acceptedAnswers'. Cek nama variabel di QuestionBankSO.cs dan Question.cs.");
                return;
            }

            List<Question> currentList = questionsField.GetValue(bank) as List<Question>;
            if (currentList == null || overwrite)
            {
                currentList = new List<Question>();
            }

            int addedCount = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                string rawLine = lines[i].Trim();
                if (string.IsNullOrEmpty(rawLine)) continue;

                List<string> cols = ParseCsvLine(rawLine);
                if (cols.Count < 2) continue;

                string questionText = cols[0].Trim();
                string rawAnswers = cols[1].Trim();

                // Lewati baris header jika ada
                if (i == 0 && (questionText.Equals("question", StringComparison.OrdinalIgnoreCase) ||
                               questionText.Equals("text", StringComparison.OrdinalIgnoreCase) ||
                               questionText.Equals("pertanyaan", StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                if (string.IsNullOrEmpty(questionText) || string.IsNullOrEmpty(rawAnswers)) continue;

                // Variasi jawaban dipisah dengan tanda '|' (pipe)
                string[] splitAnswers = rawAnswers.Split('|');
                List<string> cleanedAnswers = new List<string>();
                for (int a = 0; a < splitAnswers.Length; a++)
                {
                    string ans = splitAnswers[a].Trim();
                    if (!string.IsNullOrEmpty(ans))
                        cleanedAnswers.Add(ans);
                }

                if (cleanedAnswers.Count == 0) continue;

                Question q = new Question();
                textField.SetValue(q, questionText);
                answersField.SetValue(q, cleanedAnswers.ToArray());

                currentList.Add(q);
                addedCount++;
            }

            Undo.RecordObject(bank, "Import Questions from CSV");
            questionsField.SetValue(bank, currentList);
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();

            Debug.Log($"Berhasil mengimpor {addedCount} soal ke {bank.name}!");
        }

        private static List<string> ParseCsvLine(string line)
        {
            List<string> result = new List<string>();
            StringBuilder current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }

            result.Add(current.ToString());
            return result;
        }
    }
}
#endif