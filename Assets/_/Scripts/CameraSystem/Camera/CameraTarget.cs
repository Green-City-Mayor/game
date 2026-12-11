using UnityEngine;
using UnityEngine.Windows;

public class CameraTarget : MonoBehaviour
{
    public float forwardSpeed = 50f;
    public float sideSpeed = 50f;

    public Vector2 xBounds; // X: -x value, Y: x value
    public Vector2 zBounds; // X: -z value, Y: z value

    private Controls inputs = null;
    private Vector2 moveInput; //x z axis
    private float boundsZoom; // the bounds are tuned for the zoom the level starts at
    private void Awake()
    {
        if (Camera.main != null) boundsZoom = Camera.main.orthographicSize;
        inputs = new Controls();
        inputs.Camera.Movement.performed += ctx => moveInput = ctx.ReadValue<Vector2>();
        inputs.Camera.Movement.canceled += ctx => moveInput = Vector2.zero;
        inputs.Camera.Movement.Enable();
    }

    private void OnDestroy()
    {
        inputs.Disable();
        inputs.Dispose();
    }

    // Update is called once per frame
    void Update()
    {
        Move();
        //if(rotateInput != 0f)
        //{
        //    transform.Rotate(new Vector3(0, rotateInput, 0) * Time.deltaTime * rotateSpeed);
        //}
        
    }

    private void Move()
    {
        if (moveInput == Vector2.zero) { return; }
        transform.Translate(new Vector3(moveInput.x * sideSpeed, 0, moveInput.y * forwardSpeed) * Time.deltaTime);
        // Zoomed in, less of the map is visible around the target, so it may travel further to reach the edges.
        var cam = Camera.main;
        float slack = cam == null ? 0 : Mathf.Max(0, boundsZoom - cam.orthographicSize) * cam.aspect;
        var p = transform.position;
        p.x = Mathf.Clamp(p.x, xBounds.x - slack, xBounds.y + slack);
        p.z = Mathf.Clamp(p.z, zBounds.x - slack, zBounds.y + slack);
        transform.position = p;
    }
}
