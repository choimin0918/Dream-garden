using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class StageArtLayer : MonoBehaviour
{
    [SerializeField] private Camera cameraOverride;
    [SerializeField] private Vector2 scrollSpeed = Vector2.one;
    [SerializeField, HideInInspector] private int layoutVersion;

    private Camera trackedCamera;
    private Vector3 cameraOrigin;
    private Vector3 layerOrigin;

    // 1 follows the gameplay plane. 0 stays fixed relative to the camera.
    public Vector2 ScrollSpeed
    {
        get => scrollSpeed;
        set => scrollSpeed = value;
    }

    public int LayoutVersion
    {
        get => layoutVersion;
        set => layoutVersion = value;
    }

    private void OnEnable()
    {
        layerOrigin = transform.localPosition;
        trackedCamera = null;
    }

    private void LateUpdate()
    {
        if (scrollSpeed == Vector2.one && trackedCamera == null) return;

        Camera camera = cameraOverride != null ? cameraOverride : trackedCamera;
        if (camera == null) camera = Camera.main;
        if (camera == null) return;

        if (camera != trackedCamera)
        {
            trackedCamera = camera;
            cameraOrigin = camera.transform.position;
        }

        // A perspective camera already produces parallax from the layer's world depth.
        if (!camera.orthographic)
        {
            if (transform.localPosition != layerOrigin) transform.localPosition = layerOrigin;
            return;
        }

        Vector3 movement = camera.transform.position - cameraOrigin;
        Vector3 offset = new Vector3(movement.x * (1f - scrollSpeed.x), movement.y * (1f - scrollSpeed.y), 0f);
        Transform parent = transform.parent;
        Vector3 localOffset = parent != null ? parent.InverseTransformVector(offset) : offset;
        transform.localPosition = layerOrigin + localOffset;
    }

    private void OnDisable()
    {
        if (trackedCamera != null)
            transform.localPosition = layerOrigin;
    }
}
