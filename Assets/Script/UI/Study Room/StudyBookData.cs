using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BookSpread
{
    [TextArea(8, 25)]
    public string leftPage;

    [TextArea(8, 25)]
    public string rightPage;
}

[CreateAssetMenu(fileName = "NewStudyBook", menuName = "Study Room/Study Book Data")]
public class StudyBookData : ScriptableObject
{
    public string bookTitle;
    public Sprite closedSprite;
    public Sprite hoverSprite;
    public Sprite openSprite;
    public List<BookSpread> spreads = new List<BookSpread>();
}