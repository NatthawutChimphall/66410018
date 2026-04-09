using UnityEngine;
using Mirror;
using TMPro;
using Unity.Cinemachine;

public class MynetworkPlayer : NetworkBehaviour
{
    [Header("UI on Head")]
    [SerializeField] private TMP_Text displayNameText;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Movement Settings")]
    [SerializeField] private float normalSpeed = 5f;
    [SerializeField] private float turboSpeed = 10f;
    [SerializeField] private float normalTurnSpeed = 200f;
    [SerializeField] private float driftTurnSpeed = 450f;

    [SyncVar(hook = nameof(OnNameChanged))] private string displayName = "";
    [SyncVar(hook = nameof(OnScoreChanged))] private int score = 0;
    [SyncVar(hook = nameof(OnColorChanged))] private Color playerColor = Color.white;

    public override void OnStartClient()
    {
        base.OnStartClient();
        UpdateDisplay();
    }

    public override void OnStartLocalPlayer()
    {
        var vcam = FindFirstObjectByType<CinemachineCamera>();
        if (vcam != null)
        {
            vcam.Follow = transform;
            vcam.LookAt = transform;
        }

        CmdChangeColor();

        if (GameUIFix.Instance == null)
            GameUIFix.Instance = FindFirstObjectByType<GameUIFix>();
    }

    void Update()
    {
        if (!isLocalPlayer) return;

        // 🏎️ ระบบ Turbo (Shift)
        float currentSpeed = normalSpeed;
        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
        {
            currentSpeed = turboSpeed;
        }

        // 🏎️ ระบบ Drift (Ctrl)
        float currentTurnSpeed = normalTurnSpeed;
        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
        {
            currentTurnSpeed = driftTurnSpeed;
        }

        float move = Input.GetAxis("Vertical");
        float turn = Input.GetAxis("Horizontal");

        // คำนวณการเคลื่อนที่
        transform.Rotate(0, 0, -turn * currentTurnSpeed * Time.deltaTime);
        transform.Translate(Vector3.up * move * currentSpeed * Time.deltaTime);

        if (Input.GetKeyDown(KeyCode.Space))
            CmdChangeColor();
    }

    // ================= SERVER =================
    [Server] public void SetDisplayName(string n) => displayName = n;
    
    [Server] 
    public void AddScore(int v) => score += v;

    [Server]
    public void DecreaseScore(int v)
    {
        score -= v;
        if (score < 0) score = 0;
    }

    [Command]
    void CmdChangeColor() => playerColor = Random.ColorHSV();

    // 🔥 ระบบตรวจจับการชน (ทำงานบน Server เท่านั้น)
    [ServerCallback]
    private void OnTriggerEnter2D(Collider2D other)
    {
        // 🕵️ 1. เช็คชนกับผู้เล่นด้วยกัน (ระบบไล่จับ)
        if (other.CompareTag("Player"))
        {
            // ถ้าคนชนคือ Player 2 (คนไล่)
            if (this.displayName.Contains("2"))
            {
                Mynetwork manager = NetworkManager.singleton as Mynetwork;
                if (manager != null)
                {
                    // ส่งสัญญาณจบเกม: Player 2 จับได้แล้ว!
                    manager.OnPlayerTagged(this.displayName);
                }
            }
        }

        // 👾 2. ชนมอนสเตอร์ (ลดคะแนน)
        if (other.CompareTag("Enemy"))
        {
            DecreaseScore(5);
            Debug.Log($"[Server] {displayName} hit enemy! Score: {score}");
        }

        // 💰 3. ชนเหรียญ (เพิ่มคะแนนให้คนเก็บ)
        if (other.CompareTag("Coin"))
        {
            AddScore(10);
            NetworkServer.Destroy(other.gameObject); 
        }
    }

    // ================= RPC =================
    [ClientRpc]
    public void RpcUpdateTimer(float t)
    {
        if (GameUIFix.Instance == null)
            GameUIFix.Instance = FindFirstObjectByType<GameUIFix>();

        if (GameUIFix.Instance != null)
            GameUIFix.Instance.UpdateTimer(t);
    }

    [ClientRpc]
    public void RpcShowWinner(string n, int s)
    {
        if (GameUIFix.Instance == null)
            GameUIFix.Instance = FindFirstObjectByType<GameUIFix>();

        if (GameUIFix.Instance != null)
            GameUIFix.Instance.ShowWinner(n, s);
    }

    // ================= HOOK =================
    void OnNameChanged(string oldV, string newV) => UpdateDisplay();
    void OnScoreChanged(int oldV, int newV) => UpdateDisplay();

    void OnColorChanged(Color oldV, Color newV)
    {
        if (spriteRenderer != null)
            spriteRenderer.color = newV;
    }

    void UpdateDisplay()
    {
        if (displayNameText == null)
            displayNameText = GetComponentInChildren<TMP_Text>();

        if (displayNameText != null)
            displayNameText.text = $"{displayName} ({score})";
    }

    public int GetScore() => score;
    public string GetName() => displayName;
}