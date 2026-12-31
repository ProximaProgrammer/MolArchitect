using UnityEngine;

/// <summary>Keeps the placeholder body centered on the tracked viewer at floor height.</summary>
public sealed class ArmBodyFollowCamera : MonoBehaviour
{
    public Camera viewer;

    void LateUpdate()
    {
        if (viewer == null)
            viewer = Camera.main;
        if (viewer == null)
            return;

        Transform rigRoot = viewer.transform.root;
        Vector3 viewerPosition = viewer.transform.position;
        transform.position = new Vector3(viewerPosition.x, rigRoot.position.y, viewerPosition.z);

        Vector3 flatForward = Vector3.ProjectOnPlane(viewer.transform.forward, Vector3.up);
        if (flatForward.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(flatForward.normalized, Vector3.up);
    }
}
