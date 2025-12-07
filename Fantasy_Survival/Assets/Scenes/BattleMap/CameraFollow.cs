using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;

    private float cameraZ;

    void Start()
    {
        cameraZ = transform.position.z;
    }

    void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 desiredPosition = new Vector3(
            target.position.x,
            target.position.y,
            cameraZ
        );

        transform.position = desiredPosition;
    }
}