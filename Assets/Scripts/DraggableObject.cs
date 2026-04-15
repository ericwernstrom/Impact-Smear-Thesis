using UnityEngine;

public class DraggableObject : MonoBehaviour
{
    private float zCoordinate;
    private Vector3 offset;
    private Rigidbody rigidbody;
    private Vector3 prevPos;
    private Vector3 vel;

    void Start()
    {
        rigidbody = GetComponent<Rigidbody>();
    }

    void OnMouseDown()
    {
        zCoordinate = Camera.main.WorldToScreenPoint(transform.position).z;

        offset = transform.position - GetMouseWorldPos();

        //rigidbody.isKinematic = true;
    }

    void OnMouseDrag()
    {
        prevPos = transform.position;
        transform.position = GetMouseWorldPos() + offset;

        vel = (transform.position -  prevPos) / Time.deltaTime;
    }

    void OnMouseUp()
    {
        //rigidbody.isKinematic = false;
        rigidbody.velocity = vel / 5;
    }

    private Vector3 GetMouseWorldPos()
    {
        Vector3 mousePoint = Input.mousePosition;
        mousePoint.z = zCoordinate;

        return Camera.main.ScreenToWorldPoint(mousePoint);
    }
}
