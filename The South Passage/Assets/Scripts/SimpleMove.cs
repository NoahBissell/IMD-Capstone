using System;
using KBCore.Refs;
using UnityEngine;

// [ExecuteAlways]

public class SimpleMove : MonoBehaviour
{
    [SerializeField, Scene] public WaveStampManager waveStampManager;
    [SerializeField, Self] public Rigidbody rb;
    public float speed;
    public float turnSpeed;
    
    
    private Vector3 offset;
    private Vector3 displacement;
    
    
    
    private void FixedUpdate()
    {
        float horiz = Input.GetAxis("Horizontal") * turnSpeed * Time.fixedDeltaTime;
        float lat = Input.GetAxis("Vertical") * speed * Time.fixedDeltaTime; 
        
        rb.AddForce(lat * transform.forward);
        
        rb.AddTorque(transform.up * horiz);
        // transform.position += new Vector3(horiz, 0, lat);
        //
        // displacement = waveStampManager.SampleWater(transform.position);
        //
        // transform.position = new Vector3(transform.position.x, displacement.y, transform.position.z);
    }

    private void OnValidate()
    {
        this.ValidateRefs();
    }

    private void OnDrawGizmos()
    {
        // Gizmos.color = Color.red;
        // Vector3 displacement = waveStampManager.CalculateSamplePos(transform.position);
        // Gizmos.DrawSphere(transform.position + displacement, 1f);
    }
}