using System;
using KBCore.Refs;
using Unity.Mathematics;
using UnityEngine;

[ExecuteAlways]
public class BouyTest : MonoBehaviour
{
    [Serializable]
    public class Buoy
    {
        public Transform transform;
        public float weight;

        [HideInInspector] public Vector3 waterVelocity;
        [HideInInspector] public Vector3 displacement;
        [HideInInspector] public Vector3 accel;
        [HideInInspector] public Vector3 force;
        [HideInInspector] public float submergence;
    }
    
    [SerializeField, Scene] private WaveStampManager ocean;
    [SerializeField, Self] private Rigidbody rb;
    // private Vector3 accel;
    // private Vector3 waterVelocity;
    public float bouyancy;
    public float waterForceStrength;
    public float velSmoothTime = 0.1f;
    // private Vector3 displacement;
    private Vector3 startPos;

    [SerializeField, Child(filter: typeof(BuoyRefFilter))] public Transform[] buoyTransforms;
    public Buoy[] buoys;
    
    private class BuoyRefFilter : SceneRefFilter<Transform>
    {
        public override bool IncludeSceneRef(Transform transform)
            => transform.CompareTag("Buoy");
    }

    public float submergenceRange;
    private void OnValidate()
    {
        this.ValidateRefs();

        buoys = new Buoy[buoyTransforms.Length];
        for (int i = 0; i < buoys.Length; i++)
        {
            buoys[i] = new Buoy()
            {
                transform = buoyTransforms[i],
                weight = 1f / buoyTransforms.Length,
            };
        }
    }

    private void Start()
    {
        // startPos = transform.position;
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            transform.position = new Vector3(transform.position.x, ocean.SampleWater(transform.position).y,
                transform.position.z);
            
            foreach (var buoy in buoys)
            {
                Vector3 force = GetBuoyForce(buoy);
            }
        }
#endif
        
    }

    private void FixedUpdate()
    {
        foreach (var buoy in buoys)
        {
            Vector3 force = GetBuoyForce(buoy);
            
            rb.AddForceAtPosition(force, buoy.transform.position);
        }
        
        
    }

    private Vector3 GetBuoyForce(Buoy buoy)
    {
        Transform trans = buoy.transform;
        Vector3 disp = ocean.SampleWater(trans.position);
        
        float verticalDisplacement = trans.position.y - disp.y;
        float t = Mathf.InverseLerp(-submergenceRange, submergenceRange, verticalDisplacement);
        float submergence = 1 - t;
        Vector3 bouyancyForce = bouyancy * submergence * Vector3.up;
        
        // print(submergence);
        Vector3 vel = (disp - buoy.displacement) / Time.fixedDeltaTime;
        //print(vel);
        buoy.waterVelocity = Vector3.SmoothDamp(buoy.waterVelocity, vel, ref buoy.accel, velSmoothTime);
        Vector3 horizontalDeltaV = new Vector3(buoy.waterVelocity.x - rb.linearVelocity.x, 0, buoy.waterVelocity.z - rb.linearVelocity.z);
        // Vector3 horizontalDeltaV = buoy.waterVelocity - rb.linearVelocity;
        //rb.linearVelocity = waterVelocity;
        buoy.displacement = disp; //Vector3.SmoothDamp(displacement, disp, ref accel, velSmoothTime);
        buoy.force = horizontalDeltaV * waterForceStrength * submergence / Time.fixedDeltaTime + bouyancyForce * buoy.weight * Time.fixedDeltaTime;
        buoy.submergence = submergence;
        return buoy.force;
        //rb.AddForce(bouyancyForce * Mathf.Clamp01(submergence * 2));
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawSphere(rb.worldCenterOfMass, 1f);

        foreach (var buoy in buoys)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(new Vector3(buoy.transform.position.x, buoy.displacement.y, buoy.transform.position.z), .5f);
            Gizmos.DrawRay(buoy.transform.position, buoy.force);

            
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(buoy.transform.position, .5f);
        }
    }
}
