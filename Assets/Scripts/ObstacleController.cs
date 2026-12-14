using UnityEngine;

public class ObstacleController : MonoBehaviour
{
    private float leftEdge;

    private void OnEnable()
    {
        leftEdge = Camera.main.ScreenToWorldPoint(Vector3.zero).x - 2f;
    }

    private void Update()
    {
        var game = GameManager.Instance;
        if (!game) return;
        transform.position += Vector3.left * game.FrameDistance;
        if (transform.position.x < leftEdge) gameObject.SetActive(false);
    }
}
