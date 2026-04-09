using UnityEngine;
using TMPro;

public class GameUIFix : MonoBehaviour
{
    public static GameUIFix Instance;

    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private TMP_Text scoreText; // เพิ่มช่องสำหรับใส่ Text คะแนน

    private int currentScore = 0; // ตัวแปรเก็บคะแนนปัจจุบัน

    private void Awake()
    {
        Instance = this;
        if (resultText != null) resultText.gameObject.SetActive(false);
        UpdateScoreUI(); // ให้คะแนนเริ่มที่ 0 ตอนเปิดเกม
    }

    // ฟังก์ชันจัดการเวลา (ของเดิม)
    public void UpdateTimer(float time)
    {
        if (timerText != null)
            timerText.text = "Time: " + Mathf.CeilToInt(Mathf.Max(0, time));
    }

    // --- ส่วนที่เพิ่มใหม่: จัดการคะแนน ---

    public void AddScore(int amount)
    {
        currentScore += amount;
        UpdateScoreUI();
    }

    public void DecreaseScore(int amount)
    {
        currentScore -= amount;
        if (currentScore < 0) currentScore = 0; // กันคะแนนติดลบ
        UpdateScoreUI();
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
            scoreText.text = "Score: " + currentScore;
    }

    public int GetCurrentScore() // สำหรับดึงคะแนนไปใช้ตอนจบเกม
    {
        return currentScore;
    }

    // --------------------------------

    public void ShowWinner(string name, int score)
    {
        if (resultText != null)
        {
            resultText.gameObject.SetActive(true);
            resultText.text = $" {name} Wins!\nScore: {score}";
        }
    }
}