using UnityEngine;
using System.Collections.Generic;

public enum PrologueSpeaker
{
    Student,    // Nama otomatis mengambil dari GameSessionData.PlayerName (default: Arizal)
    Principal,  // Kepala Sekolah
}

public enum CharacterExpression
{
    Neutral,
    Shocked,
    Angry,
    Smug,
    Serious
}

[System.Serializable]
public class DialogueLine
{
    public PrologueSpeaker speaker;
    public CharacterExpression expression = CharacterExpression.Neutral;
    [TextArea(2, 4)]
    public string sentence; // Bisa pakai {PLAYER_NAME} di dalam kalimat
}

[CreateAssetMenu(fileName = "NewPrologueDialogue", menuName = "Scientia/Prologue Dialogue Data")]
public class PrologueDialogueData : ScriptableObject
{
    public List<DialogueLine> lines = new List<DialogueLine>();
}