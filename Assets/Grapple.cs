using UnityEngine;
using UnityEngine.InputSystem;

public class GrapplingGun : MonoBehaviour
{
    private LineRenderer lr;
    private Vector3 currentGrapplePosition;

    public LayerMask whatIsGrappleable;
    public Transform gunTip, camera;
    public float maxDistance = 100f;

    public bool IsGrappling { get; private set; }
    public Vector3 GrapplePoint { get; private set; }
    public float RopeLength { get; private set; }

    void Awake()
    {
        lr = GetComponent<LineRenderer>();
        if (lr != null)
        {
            lr.positionCount = 0;
            lr.enabled = false;
        }
    }

    void LateUpdate()
    {
        DrawRope();
    }

    public void StartGrapple()
    {
        if (camera == null || gunTip == null) return;

        RaycastHit hit;
        if (Physics.Raycast(camera.position, camera.forward, out hit, maxDistance, whatIsGrappleable))
        {
            GrapplePoint = hit.point;
            IsGrappling = true;

            RopeLength = Vector3.Distance(transform.position, GrapplePoint);

            if (lr != null)
            {
                lr.enabled = true;
                lr.positionCount = 2;
                lr.useWorldSpace = true;
                currentGrapplePosition = gunTip.position;
                lr.SetPosition(0, gunTip.position);
                lr.SetPosition(1, currentGrapplePosition);
            }
        }
    }

    public void StopGrapple()
    {
        IsGrappling = false;

        if (lr != null)
        {
            lr.enabled = false;
            lr.positionCount = 0;
        }
    }

    private void DrawRope()
    {
        if (!IsGrappling || lr == null) return;

        currentGrapplePosition = Vector3.Lerp(currentGrapplePosition, GrapplePoint, Time.deltaTime * 8f);
        lr.SetPosition(0, gunTip.position);
        lr.SetPosition(1, currentGrapplePosition);
    }

    public void OnGrapple()
    {
        if (!IsGrappling)
            StartGrapple();
        else
            StopGrapple();
    }
}
