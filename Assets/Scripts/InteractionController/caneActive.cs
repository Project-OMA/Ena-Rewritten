using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public class caneActive : MonoBehaviour
{
    public GameObject bengala;
    public GameObject leftHand;
    public GameObject rightHand;
    public new GameObject camera;
    public InputActionProperty caneButton;
    public AudioSource m_MyAudioSource;
    public bool transfered;
    public InputActionProperty caneTransferRight;
    public InputActionProperty caneTransferLeft;

    private Vector3 baseScale;
    private Vector3 basePosition;
    private int caneExpansion;
    private bool startWithCane;

    void Start()
    {
        if (bengala == null)
        {
            Debug.LogWarning("[ENA] Controlador sem referencia de bengala.", this);
            enabled = false;
            return;
        }

        RightHand hand = GetComponentInParent<RightHand>();
        startWithCane = hand != null && hand.StartWithCane;
        rightHand = bengala.transform.parent.gameObject;
        if (camera == null)
            camera = GameObject.Find("Camera Offset");
        if (m_MyAudioSource == null)
            m_MyAudioSource = GetComponent<AudioSource>();

        baseScale = bengala.transform.localScale;
        basePosition = bengala.transform.localPosition;
        if (camera != null && camera.transform.localPosition.y > 0.1f)
        {
            float halfLength = camera.transform.localPosition.y / 3f;
            basePosition.z += baseScale.y - halfLength;
            baseScale.y = halfLength;
        }
        ApplyLength();
        if (startWithCane)
        {
            bengala.SetActive(true);
        }
    }

    private void ApplyLength()
    {
        float extra = caneExpansion * 0.025f;
        bengala.transform.localScale = baseScale + Vector3.up * extra;
        bengala.transform.localPosition = basePosition + Vector3.back * extra;
    }

    private void OnEnable() => Application.onBeforeRender += AdjustBeforeRender;
    private void OnDisable() => Application.onBeforeRender -= AdjustBeforeRender;

    private float nextPoseLog;
    [BeforeRenderOrder(110)]
    private void AdjustBeforeRender()
    {
        if (!startWithCane || bengala == null || !bengala.activeInHierarchy)
            return;
        LimitTipToFloor();
        if (Time.unscaledTime < nextPoseLog)
            return;
        nextPoseLog = Time.unscaledTime + 2f;
        Transform shaft = bengala.transform;
        float grip = shaft.TransformPoint(Vector3.down).y;
        float tip = shaft.TransformPoint(Vector3.up * 1.0052f).y;
        Debug.Log($"[ENA] Render: mao={shaft.parent.position.y:F3}, cabo={grip:F3}, ponta={tip:F3} m", bengala);
    }

    private void FixedUpdate() => LimitTipToFloor();
    private void LateUpdate() => LimitTipToFloor();

    private void LimitTipToFloor()
    {
        if (!startWithCane || !bengala.activeInHierarchy)
            return;

        Transform shaft = bengala.transform;
        Transform holder = shaft.parent;
        float extra = caneExpansion * 0.025f;
        Vector3 size = baseScale + Vector3.up * extra;
        Vector3 center = basePosition + Vector3.back * extra;
        Vector3 axis = shaft.localRotation * Vector3.up;
        Vector3 grip = center - axis * size.y;
        Vector3 worldAxis = holder.TransformVector(axis);

        if (worldAxis.y < -0.0001f)
        {
            float gripHeight = holder.TransformPoint(grip).y;
            float maxHalfLength = (gripHeight - 0.005f) / (-worldAxis.y * 2.0052f);
            size.y = Mathf.Min(size.y, Mathf.Max(0.001f, maxHalfLength));
            center = grip + axis * size.y;
        }
        if (shaft.localScale != size)
            shaft.localScale = size;
        if (shaft.localPosition != center)
            shaft.localPosition = center;
    }

    void Update()
    {
        if (!startWithCane && (HandCheck.LeftHand || HandCheck.RightHand))
            return;

        var keyboard = Keyboard.current;
        if ((startWithCane || !MapLoader.HasOneMap) &&
            (caneButton.action?.WasPressedThisFrame() == true || keyboard?.bKey.wasPressedThisFrame == true))
        {
            bool extend = bengala.activeSelf && caneExpansion < 3;
            if (extend)
            {
                caneExpansion++;
                TutorialCheckpoints.caneActive = true;
            }
            else
            {
                caneExpansion = 0;
                bengala.SetActive(!bengala.activeSelf);
            }
            ApplyLength();
            if (m_MyAudioSource != null)
            {
                m_MyAudioSource.pitch = extend ? 1f : 0.5f;
                m_MyAudioSource.Play();
            }
        }

        if (!bengala.activeSelf)
            return;

        if (!transfered && (caneTransferLeft.action?.WasPressedThisFrame() == true || keyboard?.lKey.wasPressedThisFrame == true))
        {
            if (leftHand == null)
            {
                var left = GetComponentInParent<RightHand>()?.transform.parent.GetComponentInChildren<LeftHand>();
                var xr = left != null ? left.GetComponent<UnityEngine.XR.Interaction.Toolkit.XRBaseController>() : null;
                leftHand = xr != null && xr.model != null ? xr.model.gameObject : GameObject.Find("XR Controller Left(Clone)");
            }
            if (leftHand != null)
            {
                bengala.tag = "Left";
                bengala.transform.SetParent(leftHand.transform, false);
                transfered = true;
            }
        }
        else if (transfered && (caneTransferRight.action?.WasPressedThisFrame() == true || keyboard?.rKey.wasPressedThisFrame == true))
        {
            bengala.tag = "Cane";
            bengala.transform.SetParent(rightHand.transform, false);
            transfered = false;
        }
    }
}
