using UnityEngine;

public class SceneBGMStarter : MonoBehaviour
{
    public BgmID sceneBGM = BgmID.MainMenu;

    void Start()
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayBGM(sceneBGM);
        }
    }
}