using UnityEngine;
using UnityEngine.EventSystems;

public class FrogInteraction : MonoBehaviour
{
    [Header("Rotation Sensitivity")]
    public float rotationSpeed = 0.5f;

    [Header("Pan Sensitivity (Two‑finger move)")]
    public float panSpeedHorizontal = 0.01f;   // Increase this to move sideways faster
    public float panSpeedVertical = 0.01f;     // Up/down movement speed

    [Header("Scale Limits")]
    public float minScale = 0.2f;
    public float maxScale = 5f;

    [Header("Tap Settings")]
    public float tapThreshold = 20f;

    [Header("Double Tap Settings")]
    public float doubleTapTime = 0.3f;

    [Header("UI References")]
    public GameObject infoPanel;

    [Header("Audio")]
    public AudioSource audioSource;   // Drag the frog's AudioSource component here
    public AudioClip tapSound;        // The frog croak / sound clip

    private Vector2 touchStartPos;
    private float lastTapTime;

    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private Vector3 initialScale;

    void Start()
    {
        initialPosition = transform.position;
        initialRotation = transform.rotation;
        initialScale = transform.localScale;
    }

    void Update()
    {
        // Ignore input if touching a UI element
        // if (EventSystem.current != null &&
        //     EventSystem.current.IsPointerOverGameObject(GetTouchID()))
        //     return;

        // ==========================
        // SINGLE FINGER GESTURES
        // ==========================
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);

            // Store initial touch position
            if (touch.phase == TouchPhase.Began)
            {
                touchStartPos = touch.position;
            }
            // Rotate frog on X and Y axes
            else if (touch.phase == TouchPhase.Moved)
            {
                // Vertical drag → rotate around world X axis (pitch)
                // Horizontal drag → rotate around world Y axis (yaw)
                transform.Rotate(Vector3.right,   -touch.deltaPosition.y * rotationSpeed, Space.World);
                transform.Rotate(Vector3.up,      -touch.deltaPosition.x * rotationSpeed, Space.World);
            }
            // Detect tap or double tap
            else if (touch.phase == TouchPhase.Ended)
            {
                if (Vector2.Distance(touchStartPos, touch.position) < tapThreshold)
                {
                    // DOUBLE TAP = RESET
                    if (Time.time - lastTapTime <= doubleTapTime)
                    {
                        ResetFrog();
                        lastTapTime = 0f;
                    }
                    // SINGLE TAP = SHOW INFO + PLAY SOUND
                    else
                    {
                        lastTapTime = Time.time;

                        Ray ray = Camera.main.ScreenPointToRay(touch.position);

                        if (Physics.Raycast(ray, out RaycastHit hit))
                        {
                            // The frog or its parent must have the tag "Frog"
                            if (hit.collider.CompareTag("Frog") ||
                                hit.collider.transform.parent.CompareTag("Frog"))
                            {
                                if (infoPanel != null)
                                {
                                    infoPanel.SetActive(true);
                                }

                                // Play frog sound
                                if (audioSource != null && tapSound != null)
                                {
                                    audioSource.PlayOneShot(tapSound);
                                }
                            }
                        }
                    }
                }
            }
        }

        // ==========================
        // TWO FINGER GESTURES
        // ==========================
        else if (Input.touchCount == 2)
        {
            Touch t1 = Input.GetTouch(0);
            Touch t2 = Input.GetTouch(1);

            Vector2 prevT1 = t1.position - t1.deltaPosition;
            Vector2 prevT2 = t2.position - t2.deltaPosition;

            // --- 1. TWO-FINGER PAN (move object) ---
            Vector2 currentCenter = (t1.position + t2.position) / 2f;
            Vector2 previousCenter = (prevT1 + prevT2) / 2f;
            Vector2 deltaCenter = currentCenter - previousCenter;

            // Apply separate horizontal and vertical sensitivity
            Vector3 move = new Vector3(
                deltaCenter.x * panSpeedHorizontal,
                deltaCenter.y * panSpeedVertical,
                0f
            );
            // Transform the movement into world space relative to the camera
            Vector3 worldMove = Camera.main.transform.TransformDirection(move);
            transform.position += worldMove;

            // --- 2. PINCH TO SCALE ---
            float curDist = Vector2.Distance(t1.position, t2.position);
            float prevDist = Vector2.Distance(prevT1, prevT2);

            if (prevDist > 0.01f)
            {
                float scaleDelta = curDist / prevDist;
                Vector3 newScale = transform.localScale * scaleDelta;

                // Clamp to limits
                newScale = Vector3.Max(newScale, Vector3.one * minScale);
                newScale = Vector3.Min(newScale, Vector3.one * maxScale);
                transform.localScale = newScale;
            }

            // --- 3. TWIST TO ROTATE AROUND OWN Z AXIS (roll) ---
            float angle = Vector2.SignedAngle(prevT2 - prevT1, t2.position - t1.position);

            // Small threshold to prevent jitter
            if (Mathf.Abs(angle) > 2f)
            {
                // Rotate around the object's own forward axis (local Z)
                transform.Rotate(0f, 0f, angle, Space.Self);
            }
        }
    }

    private void ResetFrog()
    {
        transform.position = initialPosition;
        transform.rotation = initialRotation;
        transform.localScale = initialScale;
    }

    // Helper method for UI touch blocking
    private int GetTouchID()
    {
        if (Input.touchCount > 0)
        {
            return Input.GetTouch(0).fingerId;
        }
        return -1;
    }
}