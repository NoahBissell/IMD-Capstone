using KBCore.Refs;
using UnityEngine;

[ExecuteAlways]
public class WaveStampAnimator : MonoBehaviour
{
    [SerializeField, Child] public WaveStamp stamp;
    public AnimationCurve heightCurve;

    public float animationDistance;
    public float animationTime;


    public bool animateInEditMode = false;

    public float maxHeight;

    public Vector3 direction;

    public float phase;

    private void OnEnable()
    {
        
    }

    private void OnValidate()
    {
        this.ValidateRefs();
    }

    private void Update()
    {
        if (animateInEditMode)
        {
            float t = (Time.time / animationTime + phase) % 1f;
            stamp.height = heightCurve.Evaluate(t) * maxHeight;

            Vector3 offset = (t * 2 - 1) * animationDistance * direction.normalized;

            stamp.transform.position = transform.position + offset;
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawSphere(transform.position - direction * animationDistance, 10f);
        Gizmos.DrawSphere(transform.position + direction * animationDistance, 10f);
    }
}