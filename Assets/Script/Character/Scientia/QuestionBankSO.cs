using System.Collections.Generic;
using UnityEngine;

namespace SchoolTheTeach.Scientia
{
    [CreateAssetMenu(menuName = "School the Teach/Question Bank")]
    public class QuestionBankSO : ScriptableObject
    {
        [SerializeField] private List<Question> questions = new List<Question>();

        public bool IsEmpty => questions.Count == 0;

        /// <summary>Soal acak yang berbeda dari soal sebelumnya, selama bank berisi lebih dari satu soal.</summary>
        public Question GetRandom(Question previous = null)
        {
            Question next;
            do
            {
                next = questions[Random.Range(0, questions.Count)];
            }
            while (next == previous && questions.Count > 1);

            return next;
        }
    }
}
