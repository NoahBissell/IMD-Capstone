using System;
using UnityEngine;

[ExecuteAlways]
public class FollowTransform : MonoBehaviour
{
    public Transform target;
    public Vector3 mask;

    private void Update()
    {
        transform.position = new Vector3(target.position.x * mask.x, target.position.y * mask.y, target.position.z * mask.z);
    }
}
