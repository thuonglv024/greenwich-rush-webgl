using UnityEngine;

public class GroundController : MonoBehaviour
{
    [Tooltip("Optional pixel grid for pixel-art textures. Leave disabled for smooth scrolling.")]
    public bool snapToTexels;
    [Min(1f)] public float textureWidthInPixels = 256f;

    private Material ground;
    private float offset;

    private void Awake()
    {
        var mesh = GetComponent<MeshRenderer>();
        // Main Scene uses sprite segments and a collider-only ground with no material.
        if (!mesh || !mesh.sharedMaterial || !mesh.sharedMaterial.mainTexture)
        {
            enabled = false;
            return;
        }
        ground = mesh.material;
    }

    private void LateUpdate()
    {
        var game = GameManager.Instance;
        if (!game || game.FrameDistance <= 0f) return;
        offset = Mathf.Repeat(offset + game.FrameDistance / transform.lossyScale.x, 1f);
        float u = snapToTexels ? Mathf.Round(offset * textureWidthInPixels) / textureWidthInPixels : offset;
        ground.mainTextureOffset = new Vector2(u, 0f);
    }

    private void OnDestroy()
    {
        if (ground) Destroy(ground);
    }
}
