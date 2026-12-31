using UnityEngine;

/// <summary>
/// Places a world-space menu above the right forearm while keeping the panel upright.
/// The menu follows elbow/wrist position but does not inherit the arm's rotation.
/// </summary>
[ExecuteAlways]
public sealed class ArmMenuAnchor : MonoBehaviour
{
    [Header("Arm points")]
    public Transform elbow;
    public Transform wrist;
    public Camera facingCamera;

    [Header("Placement")]
    [Range(0f, 1f)] public float alongForearm = 0.72f;
    [Min(0f)] public float aboveArmMeters = 0.14f;

    [Header("Panel tilt")]
    [Tooltip("Small X or Z rotation offsets. The panel stays world-up when both are zero.")]
    public Vector3 rotationOffset;

    Canvas worldCanvas;

    void OnEnable()
    {
        worldCanvas = GetComponent<Canvas>();
        ConfigureWorldCanvas();
    }

    void LateUpdate()
    {
        ConfigureWorldCanvas();
        if (elbow == null || wrist == null)
            return;

        Vector3 panelPosition = Vector3.Lerp(elbow.position, wrist.position, alongForearm)
            + Vector3.up * aboveArmMeters;
        transform.position = panelPosition;

        Camera cameraToFace = facingCamera != null ? facingCamera : Camera.main;
        Vector3 armAxis = wrist.position - elbow.position;
        Vector3 panelNormal = Vector3.Cross(armAxis, Vector3.up);
        Vector3 towardCamera = cameraToFace != null
            ? cameraToFace.transform.position - panelPosition
            : Vector3.back;
        towardCamera.y = 0f;

        if (panelNormal.sqrMagnitude < 0.0001f)
            panelNormal = towardCamera.sqrMagnitude > 0.0001f ? towardCamera : Vector3.back;
        if (towardCamera.sqrMagnitude > 0.0001f && Vector3.Dot(panelNormal, towardCamera) < 0f)
            panelNormal = -panelNormal;

        // The vertical panel plane contains the elbow-to-wrist axis and is lifted clear of the arm.
        transform.rotation = Quaternion.LookRotation(panelNormal.normalized, Vector3.up)
            * Quaternion.Euler(rotationOffset);
    }

    void ConfigureWorldCanvas()
    {
        if (worldCanvas == null)
            worldCanvas = GetComponent<Canvas>();
        if (worldCanvas == null)
            return;

        // Older scene instances were saved as Screen Space Overlay (enum value 0).
        // Enforce world space so the menu is rendered at its tracked 3D arm position.
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.worldCamera = facingCamera != null ? facingCamera : Camera.main;
    }
}
