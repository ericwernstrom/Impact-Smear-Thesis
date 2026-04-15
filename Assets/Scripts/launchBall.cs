using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class launchBall : MonoBehaviour
{
    public GameObject ball;
    public float force = 20f;

    private GameObject currentBall;

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E)) {
            if (currentBall != null)
            {
                Destroy(currentBall);
            }

            Vector3 floatPosition = transform.position;

            currentBall = Instantiate(ball, floatPosition, Quaternion.identity);

            Rigidbody rb = currentBall.GetComponent<Rigidbody>();
            rb.velocity = transform.forward * force;
        }
    }
}
