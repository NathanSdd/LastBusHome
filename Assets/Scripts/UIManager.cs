using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// shows and hides my screens (same ones I designed in Figma for CA1)
// and updates the HUD while you play
public class UIManager : MonoBehaviour
{
    [Header("Screens")]
    public GameObject menuPanel;
    public GameObject howToPanel;
    public GameObject hudPanel;
    public GameObject pausePanel;
    public GameObject levelCompletePanel;
    public GameObject winPanel;
    public GameObject gameOverPanel;

    [Header("Menu")]
    public Text menuBest;

    [Header("HUD")]
    public Text hudPints;
    public Text hudLevel;
    public Text hudTimer;
    public RectTransform progressFill;   // yellow bar, I stretch it from 0 to 1
    public GameObject levelBanner;       // "LEVEL 2 - TEMPLE BAR" at the start of each level
    public Text levelBannerText;

    [Header("Level Clear")]
    public Text levelCompleteTitle;
    public Text levelCompleteInfo;

    [Header("Win")]
    public Text winPints;
    public Text winBest;

    [Header("Game Over")]
    public Text overPints;
    public Text overInfo;

    void HideAll()
    {
        menuPanel.SetActive(false);
        howToPanel.SetActive(false);
        hudPanel.SetActive(false);
        pausePanel.SetActive(false);
        levelCompletePanel.SetActive(false);
        winPanel.SetActive(false);
        gameOverPanel.SetActive(false);
    }

    public void ShowMenu(int best)
    {
        HideAll();
        menuPanel.SetActive(true);
        menuBest.text = "BEST: " + best + " PINTS";
    }

    public void ShowHowTo()
    {
        HideAll();
        howToPanel.SetActive(true);
    }

    public void ShowHUD()
    {
        HideAll();
        hudPanel.SetActive(true);
    }

    // the level name only stays up for a few seconds
    public void ShowLevelIntro(string text)
    {
        levelBannerText.text = text;
        StopAllCoroutines();
        StartCoroutine(BannerRoutine());
    }

    IEnumerator BannerRoutine()
    {
        levelBanner.SetActive(true);
        yield return new WaitForSeconds(3f);
        levelBanner.SetActive(false);
    }

    public void UpdateHUD(int pints, float progress, float timeLeft, int level, int levelCount)
    {
        hudPints.text = "x " + pints.ToString("00");
        hudLevel.text = "LEVEL " + level + "/" + levelCount;
        progressFill.anchorMax = new Vector2(progress, 1f);

        if (timeLeft > 0f)
        {
            int t = Mathf.CeilToInt(timeLeft);
            hudTimer.text = "STOP IN " + (t / 60) + ":" + (t % 60).ToString("00");
        }
        else hudTimer.text = "BUS STOP AHEAD!";
    }

    public void ShowPause(bool show) { pausePanel.SetActive(show); }

    public void ShowLevelComplete(int level, int levelCount, int pints)
    {
        HideAll();
        levelCompletePanel.SetActive(true);
        levelCompleteTitle.text = "LEVEL " + level + " CLEAR!";
        levelCompleteInfo.text = "PINTS SO FAR: " + pints + "     NEXT: LEVEL " + (level + 1) + "/" + levelCount;
    }

    public void ShowWin(int pints, int best)
    {
        HideAll();
        winPanel.SetActive(true);
        winPints.text = "x " + pints.ToString("00");
        winBest.text = "BEST: " + best;
    }

    public void ShowGameOver(int pints, int best, int level, int levelCount, float timeRan)
    {
        HideAll();
        gameOverPanel.SetActive(true);
        overPints.text = "x " + pints.ToString("00");
        int t = Mathf.FloorToInt(timeRan);
        overInfo.text = "LEVEL " + level + "/" + levelCount + "   |   " + (t / 60) + ":" + (t % 60).ToString("00") +
                        "   |   BEST: " + best + " PINTS";
    }
}
