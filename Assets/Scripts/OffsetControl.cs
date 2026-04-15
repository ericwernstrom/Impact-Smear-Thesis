using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OffsetControl : MonoBehaviour
{
    public ComputeShader computeShader;

    [Header("Trail")]
    [Range(0f, 0.05f)]
    public float stretchFactor = 0.03f;
    [Range(0.05f, 1.0f)]
    public float trailTaper = 0.2f;

    [Header("Pre collision")]
    [Range(0.05f, 0.3f)]
    public float lookAheadTime = 0.08f;
    [Range(0.05f, 0.5f)]
    public float impactStrength = 2.0f;
    public LayerMask collisionLayer;

    [Header("Bounce")]
    [Range(1.0f, 0.0f)]
    public float maxSquish = 0.5f;
    [Range(0f, 0.2f)]
    public float squishDuration = 0.15f;

    private float retentionTimer = 0f;
    private Vector3 storedImpactPoint;
    private Vector3 storedImpactNormal;

    private Mesh mesh;
    private ComputeBuffer vertexBuffer;
    private ComputeBuffer defVertexBuffer;
    private int kernelID;
    private Rigidbody rb;
    private Vector3 lastValidVel = Vector3.up;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        mesh = GetComponent<MeshFilter>().mesh;

        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 50f); //invisibility hack

        Vector3[] vertices = mesh.vertices;

        // initial buffer setup
        vertexBuffer = new ComputeBuffer(vertices.Length, 12); //3 float * 4 bytes
        vertexBuffer.SetData(vertices); //read-only and is only set once

        //deformed vertex buffer setup
        defVertexBuffer = new ComputeBuffer(vertices.Length, 12); //filled by compute shader

        // set the buffers in the compute shader
        kernelID = computeShader.FindKernel("CalculateMotionOffsets");

        computeShader.SetBuffer(kernelID, "_InitVertices", vertexBuffer);
        computeShader.SetBuffer(kernelID, "_DeformedVertices", defVertexBuffer);
        computeShader.SetInt("_VertexCount", vertices.Length);
        computeShader.SetFloat("_MaxSquish", maxSquish);
        computeShader.SetFloat("_TrailTaper", trailTaper);

        // the material uses the colorbuffer from the compute shader
        Material mat = GetComponent<MeshRenderer>().material;
        mat.SetBuffer("_DeformedVertices", defVertexBuffer);
    }
    
    void OnCollisionEnter(Collision collision)
    {
        retentionTimer = squishDuration;
        storedImpactPoint = collision.GetContact(0).point;
        storedImpactNormal = collision.GetContact(0).normal;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            if (Time.timeScale == 1.0f)
                Time.timeScale = 0.05f; 
            else
                Time.timeScale = 1.0f; 
        }

        Vector3 currentVelocity = rb.velocity;
        float currentSpeed = currentVelocity.magnitude;

        if (currentSpeed > 0.1f)
        {
            lastValidVel = currentVelocity;
        }

        Vector3 localVelocity = transform.InverseTransformDirection(currentVelocity);

        // send to compute shader
        computeShader.SetVector("_Velocity", localVelocity);
        computeShader.SetVector("_Centroid", mesh.bounds.center);
        computeShader.SetFloat("_Smear", stretchFactor);

        if (retentionTimer > 0)
        {
            retentionTimer -= Time.deltaTime;
            float intensity = retentionTimer / squishDuration;

            computeShader.SetFloat("_PostImpactIntensity", intensity);
            computeShader.SetVector("_ImpactPoint", transform.InverseTransformPoint(storedImpactPoint));
            computeShader.SetVector("_ImpactNormal", transform.InverseTransformDirection(storedImpactNormal));

            computeShader.SetFloat("_PreImpactIntensity", 0.0f); // no more pre collision after bounce
        }
        else
        {
            computeShader.SetFloat("_PostImpactIntensity", 0.0f); // no post impact before bounce

            float lookAheadDistance = currentSpeed * lookAheadTime;
            Vector3 dir = lastValidVel.normalized;

            RaycastHit hit;
            // in order these are: the origin, radius, direction, hit info, max cast distnace, and a layer mask
            if (Physics.SphereCast(transform.position, 0.4f, dir, out hit, lookAheadDistance, collisionLayer))
            {
                float rawProximity = 1.0f - (hit.distance / lookAheadDistance); //intensity of the stretch
                float proximity = Mathf.Clamp(rawProximity * impactStrength, 0f, 1f);
                Vector3 impactPoint = transform.InverseTransformPoint(hit.point); // convert to world space
                Vector3 impactNormal = transform.InverseTransformDirection(hit.normal);

                computeShader.SetVector("_ImpactNormal", impactNormal);
                computeShader.SetFloat("_PreImpactIntensity", proximity);
                computeShader.SetVector("_ImpactPoint", impactPoint);
            }
            else
            {
                computeShader.SetFloat("_PreImpactIntensity", 0.0f);
            }
        }

        int threadGroups = Mathf.CeilToInt(mesh.vertexCount / 64f);
        computeShader.Dispatch(kernelID, threadGroups, 1, 1); //dispatch compute kernel
    }

    void OnDestroy()
    {
        if (vertexBuffer != null) vertexBuffer.Release();
        if (defVertexBuffer != null) defVertexBuffer.Release();
    }

    //debug for the impact
    void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;

        Rigidbody r = GetComponent<Rigidbody>();
        if (r == null) return;

        Vector3 currentVelocity = r.velocity;
        float speed = currentVelocity.magnitude;
        Vector3 direction = currentVelocity.normalized;
        float lookAheadDistance = speed * lookAheadTime;

        // view the raycast ray
        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(transform.position, direction * lookAheadDistance);

        // view the impact point
        RaycastHit hit;
        if (Physics.SphereCast(transform.position, 0.4f, direction, out hit, lookAheadDistance, collisionLayer))
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(hit.point, 0.2f);

            // view the normal
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(hit.point, hit.normal * 2f);
        }
    }
}

