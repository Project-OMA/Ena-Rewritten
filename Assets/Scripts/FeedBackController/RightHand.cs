using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;

public class RightHand : MonoBehaviour
{

    
    public HandFeedback handFeedback;
    public ControllerDetector controllerDetector;
    [SerializeField] private bool startWithCane;
    public bool StartWithCane => startWithCane;

    //para o objectiveManager (verificando os objetos q o usuario tem interacao):
    private ObjectiveManager objectiveManager;

    public static bool rightInside = false;

    public static bool reducedRight = false;

    private Rigidbody rightBody;
    private Rigidbody leftBody;

    private XRBaseController rightXR;
    private XRBaseController leftXR;
    private bool restoreRightTracking;
    private bool restoreLeftTracking;

    void Start()
    {
        controllerDetector = FindObjectOfType<ControllerDetector>();
        objectiveManager = FindObjectOfType<ObjectiveManager>();
    }

    private void OnEnable()
    {
        if (!startWithCane)
            return;

        rightBody = GetComponent<Rigidbody>();
        var left = transform.parent.GetComponentInChildren<LeftHand>(true);
        leftBody = left != null ? left.GetComponent<Rigidbody>() : null;
        rightXR = GetComponent<XRBaseController>();
        leftXR = left != null ? left.GetComponent<XRBaseController>() : null;
        restoreRightTracking = UseDevicePose(rightXR, rightBody);
        restoreLeftTracking = UseDevicePose(leftXR, leftBody);
        Application.onBeforeRender += UpdateHandsBeforeRender;
    }

    private static bool UseDevicePose(XRBaseController xr, Rigidbody body)
    {
        if (xr == null || body == null || !xr.enableInputTracking)
            return false;

        xr.enableInputTracking = false;
        var state = xr.currentControllerState;
        if (state != null)
            state.inputTrackingState = InputTrackingState.None;
        return true;
    }

    private void OnDisable()
    {
        Application.onBeforeRender -= UpdateHandsBeforeRender;
        if (restoreRightTracking && rightXR != null)
            rightXR.enableInputTracking = true;
        if (restoreLeftTracking && leftXR != null)
            leftXR.enableInputTracking = true;
    }

    [BeforeRenderOrder(100)]
    private void UpdateHandsBeforeRender()
    {
        ApplyTrackedPose(rightBody, XRNode.RightHand, false);
        ApplyTrackedPose(leftBody, XRNode.LeftHand, false);
    }

    private void FixedUpdate()
    {
        if (!startWithCane)
            return;
        ApplyTrackedPose(rightBody, XRNode.RightHand, true);
        ApplyTrackedPose(leftBody, XRNode.LeftHand, true);
    }

    private void LateUpdate()
    {
        if (!startWithCane)
            return;
        ApplyTrackedPose(rightBody, XRNode.RightHand, false);
        ApplyTrackedPose(leftBody, XRNode.LeftHand, false);
    }

    private bool? rightTracked;
    private bool? leftTracked;

    private static bool ReadPose(XRNode node, out Vector3 position, out Quaternion rotation)
    {
        var controller = node == XRNode.RightHand
            ? UnityEngine.InputSystem.XR.XRController.rightHand
            : UnityEngine.InputSystem.XR.XRController.leftHand;
        if (controller != null && controller.isTracked.isPressed)
        {
            position = controller.devicePosition.ReadValue();
            rotation = controller.deviceRotation.ReadValue();
            if (position.sqrMagnitude > 0.000001f && Quaternion.Dot(rotation, rotation) > 0.5f)
                return true;
        }

        position = Vector3.zero;
        rotation = Quaternion.identity;
        var device = InputDevices.GetDeviceAtXRNode(node);
        return device.isValid &&
            (!device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) || tracked) &&
            device.TryGetFeatureValue(CommonUsages.devicePosition, out position) &&
            position.sqrMagnitude > 0.000001f &&
            device.TryGetFeatureValue(CommonUsages.deviceRotation, out rotation) &&
            Quaternion.Dot(rotation, rotation) > 0.5f;
    }

    private void ApplyTrackedPose(Rigidbody body, XRNode node, bool physics)
    {
        if (body == null)
            return;

        Transform hand = body.transform;
        Transform origin = hand.parent;
        bool tracked = ReadPose(node, out Vector3 position, out Quaternion rotation);
        bool right = node == XRNode.RightHand;
        if (tracked)
        {
            position = origin.TransformPoint(position);
            rotation = origin.rotation * rotation;
            tracked = position.y > 0.06f;
        }
        if (!tracked)
        {
            Transform head = handFeedback != null && handFeedback.rayPos != null
                ? handFeedback.rayPos : origin;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f)
                forward = Vector3.ProjectOnPlane(origin.forward, Vector3.up);
            Quaternion yaw = Quaternion.LookRotation(forward.normalized, Vector3.up);
            float floor = origin.parent != null ? origin.parent.position.y : origin.position.y;
            position = head.position + yaw * new Vector3(right ? 0.22f : -0.22f, 0f, 0.28f);
            position.y = floor + 0.84f;
            rotation = yaw * Quaternion.Euler(49f, 0f, 0f);
        }

        if (physics)
        {
            bool allowContacts = tracked || !XRSettings.isDeviceActive;
            if (body.detectCollisions != allowContacts)
                body.detectCollisions = allowContacts;
            body.position = position;
            body.rotation = rotation;
        }
        else
        {
            hand.SetPositionAndRotation(position, rotation);
            if ((right ? rightTracked : leftTracked) != tracked)
            {
                if (right) rightTracked = tracked;
                else leftTracked = tracked;
                string mode = tracked ? "rastreamento XR" : "apoio sem rastreamento";
                Debug.Log($"[ENA] {node}: {mode}, altura={position.y:F2} m", hand);
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        CheckGoalContact(collision.collider);

        Debug.Log("rightcolen:" + HandCheck.RightHand);

        if (handFeedback != null && !HandCheck.RightHand &&
            handFeedback.LocateCollidedObjectRoot(collision.gameObject) != null)
        {
            HandCheck.RightHand = true;
            handFeedback.HandleCollisionEnter(collision, "Right");
        }

        
    }

    private void OnCollisionStay(Collision collision)
    {

        CheckGoalContact(collision.collider);
        ControllerDetector.frameCounterRight++;
        if (handFeedback != null && controllerDetector != null && ControllerDetector.frameCounterRight % 2 == 0 && HandFeedback.innerFeedbackRight && !rightInside)
        {
            HandFeedback.outRight = false;
            handFeedback.DetectControllerRight();
            controllerDetector.HandVariationRight();

        }
        
    }


    private void OnTriggerEnter(Collider other)
    {
        CheckGoalContact(other);
    }

    private void OnTriggerStay(Collider other)
    {
        CheckGoalContact(other);
    }

    private void CheckGoalContact(Collider other)
    {
        if (other == null || other.CompareTag("Final"))
            return;
        if (objectiveManager == null)
            objectiveManager = FindObjectOfType<ObjectiveManager>();
        if (objectiveManager != null)
            objectiveManager.CheckGoalTouch(other.gameObject);
    }

    private void OnCollisionExit(Collision collision)
    {

        if (handFeedback == null)
            return;

        HandFeedback.outRight = true;
        handFeedback.DetectControllerRight();
        ControllerDetector.canAlternateRight = false;
        ControllerDetector.frameCounterRight = 0;
        Debug.Log("RIGHT");
        handFeedback.HandleCollisionExit(collision, "Right");

    }

    
}
