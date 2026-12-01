using UnityEngine;
[RequireComponent(typeof(Renderer))]
public class MirrorSetup : MonoBehaviour
{
    [SerializeField] private Camera mirrorCamera;
    [SerializeField] private int width = 512;
    [SerializeField] Transform player;
    [SerializeField] float activeDistance = 12f;

    private RenderTexture renderTexture;

    private void Start()
    {
        Vector3 s = transform.lossyScale;
        int height = Mathf.RoundToInt(width * (s.y / s.x));
        renderTexture = new RenderTexture(width, height, 24);
        renderTexture.name = "MirrorRT";

        mirrorCamera.targetTexture = renderTexture;

        // .material crea una copia del material solo para este objeto
        Material mat = GetComponent<Renderer>().material;
        mat.SetTexture("_BaseMap", renderTexture);              // URP/Unlit
        mat.SetTextureScale("_BaseMap", new Vector2(-1f, 1f));  // voltea horizontal
        mat.SetTextureOffset("_BaseMap", new Vector2(1f, 0f));
    }

    void Update()
    {
        mirrorCamera.enabled = Vector3.Distance(player.position, transform.position) < activeDistance;
    }

    private void OnDestroy()
    {
        if (renderTexture != null)
        {
            mirrorCamera.targetTexture = null;
            renderTexture.Release();
        }
    }
}
