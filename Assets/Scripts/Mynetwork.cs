using UnityEngine;
using Mirror;
using System.Collections.Generic;

public class Mynetwork : NetworkManager
{
    [Header("Game Settings")]
    [SerializeField] private GameObject coinPrefab;
    [SerializeField] private float gameTime = 90f; 

    private float timer;
    private bool gameEnded = false;
    
    // ใช้รวบรวม Player ที่ออนไลน์อยู่
    private List<MynetworkPlayer> players = new List<MynetworkPlayer>();

    public override void OnStartServer()
    {
        base.OnStartServer();
        players.Clear();
        gameEnded = false;
    }

    public override void OnServerAddPlayer(NetworkConnectionToClient conn)
    {
        base.OnServerAddPlayer(conn);

        MynetworkPlayer p = conn.identity.GetComponent<MynetworkPlayer>();
        if (p != null)
        {
            players.Add(p);
            // Player 1 คือคนแรกที่เข้า (คนหนี), Player 2 คือคนที่สอง (คนไล่)
            p.SetDisplayName("Player " + players.Count);
        }

        // เริ่มเกมอัตโนมัติเมื่อผู้เล่นครบ 2 คน
        if (players.Count >= 2 && !gameEnded)
        {
            StartGame();
        }
    }

    void StartGame()
    {
        timer = gameTime;
        gameEnded = false;

        CancelInvoke(nameof(SpawnCoin));
        InvokeRepeating(nameof(SpawnCoin), 2f, 2f);
        Debug.Log("Game Started! Timer set to: " + gameTime);
    }

    void Update()
    {
        // ตรวจสอบว่า Server รันอยู่ และเกมยังไม่จบ
        if (!NetworkServer.active || gameEnded || players.Count < 2) return;

        timer -= Time.deltaTime;

        // อัปเดตเวลาให้ผู้เล่นทุกคนเห็นผ่าน RPC
        foreach (var p in players)
        {
            if (p != null)
                p.RpcUpdateTimer(timer);
        }

        // กรณีเวลาหมด (Player 1 ชนะ)
        if (timer <= 0)
        {
            timer = 0;
            gameEnded = true;
            DetermineWinner(forcePlayer1: true);
        }
    }

    // ฟังก์ชันนี้จะถูกเรียกจากไฟล์ MynetworkPlayer เมื่อเกิดการชน
    [Server]
    public void OnPlayerTagged(string catcherName)
    {
        if (gameEnded) return;
        gameEnded = true;

        Debug.Log($"[SERVER] {catcherName} caught the target!");
        DetermineWinner(forcePlayer2WinnerName: catcherName);
    }

    void DetermineWinner(bool forcePlayer1 = false, string forcePlayer2WinnerName = "")
    {
        CancelInvoke(nameof(SpawnCoin));

        string winnerName = "I am Number 1!"; // ข้อความหลักที่คุณต้องการ
        int winnerScore = 0;

        if (forcePlayer1 && players.Count > 0 && players[0] != null)
        {
            // Player 1 ชนะ (หนีรอด)
            winnerScore = players[0].GetScore();
        }
        else if (!string.IsNullOrEmpty(forcePlayer2WinnerName))
        {
            // Player 2 ชนะ (จับได้)
            foreach(var p in players) 
            {
                if (p != null && p.GetName() == forcePlayer2WinnerName) 
                    winnerScore = p.GetScore();
            }
        }

        // ส่งคำสั่ง RPC ให้ Client ทุกเครื่องโชว์หน้าจอผู้ชนะ
        foreach (var p in players)
        {
            if (p != null)
                p.RpcShowWinner(winnerName, winnerScore);
        }
    }

    void SpawnCoin()
    {
        if (!NetworkServer.active || gameEnded) return;
        
        // สุ่มตำแหน่งไอเทม
        Vector2 pos = new Vector2(Random.Range(-8f, 8f), Random.Range(-5f, 5f));
        GameObject coin = Instantiate(coinPrefab, pos, Quaternion.identity);
        NetworkServer.Spawn(coin);
    }

    public override void OnServerDisconnect(NetworkConnectionToClient conn)
    {
        if (conn.identity != null)
        {
            MynetworkPlayer p = conn.identity.GetComponent<MynetworkPlayer>();
            if (p != null) players.Remove(p);
        }
        
        if (players.Count < 2) gameEnded = false;

        base.OnServerDisconnect(conn);
    }
}