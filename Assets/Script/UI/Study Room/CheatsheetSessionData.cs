using UnityEngine;

public static class CheatsheetSessionData
{
    public const int TotalPapers = 5;
    private static readonly string[] paperNotes = new string[TotalPapers];

    public static string GetNote(int index)
    {
        if (index < 0 || index >= TotalPapers) return string.Empty;
        return paperNotes[index] ?? string.Empty;
    }

    public static void SetNote(int index, string content)
    {
        if (index < 0 || index >= TotalPapers) return;
        paperNotes[index] = content ?? string.Empty;
    }

    public static bool HasNote(int index)
    {
        return !string.IsNullOrEmpty(GetNote(index));
    }

    public static string[] GetAllNotes()
    {
        string[] copy = new string[TotalPapers];
        for (int i = 0; i < TotalPapers; i++)
        {
            copy[i] = GetNote(i);
        }
        return copy;
    }

    public static void ClearAll()
    {
        for (int i = 0; i < TotalPapers; i++)
        {
            paperNotes[i] = string.Empty;
        }
    }
}