using UnityEngine;
using Mirror;

public class Coin : NetworkBehaviour
{
    void Update()
    {
        transform.Rotate(0, 0, 100 * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isServer) return;

        MynetworkPlayer player = other.GetComponent<MynetworkPlayer>();

        if (player != null)
        {
            player.AddScore(1);
            NetworkServer.Destroy(gameObject);
        }
    }
}