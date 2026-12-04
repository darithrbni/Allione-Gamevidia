using System;
using System.Linq;
using UnityEngine;

namespace SchoolTheTeach.Scientia
{
    [Serializable]
    public class Question
    {
        [SerializeField, TextArea] private string text = "";

        [Tooltip("Semua jawaban yang dianggap benar. Huruf besar/kecil dan spasi berlebih diabaikan.")]
        [SerializeField] private string[] acceptedAnswers = Array.Empty<string>();

        public string Text => text;

        public bool IsCorrect(string answer)
        {
            string normalized = Normalize(answer);
            return acceptedAnswers.Any(accepted => Normalize(accepted) == normalized);
        }

        private static string Normalize(string value)
        {
            string[] words = value.ToLowerInvariant().Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(" ", words);
        }
    }
}
