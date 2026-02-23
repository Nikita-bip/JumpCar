using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.15f;

    private float velY;

    private void LateUpdate()
    {
        if (!target) return;

        Vector3 pos = transform.position;
        float desiredY = target.position.y;

        desiredY = Mathf.Max(pos.y, desiredY);

        float newY = Mathf.SmoothDamp(pos.y, desiredY, ref velY, smoothTime);
        transform.position = new Vector3(pos.x, newY, pos.z);
    }
}