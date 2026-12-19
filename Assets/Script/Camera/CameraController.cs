using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CameraController : MonoBehaviour
{
    public static CameraController instance;
    private const float ZoomCurvePower = 1.1f;
    private const float MinMoveSpeedMultiplier = 1.5f;
    private const float MaxMoveSpeedMultiplier = 8f;
    private const float MouseOrbitResponse = 12f;
    private const float MouseOrbitAcceleration = 240f;
    private const float MinMouseOrbitSpeed = 30f;
    private const float MaxMouseOrbitSpeed = 75f;

    public Camera mainCamera
    {
        get { return Camera.main; }
    }
    public List<Camera> cameras = new List<Camera>();
    public Planet centerPlanet;

    public float moveVelocity;
    public float angularVelocity;
    [SerializeField] private float mouseOrbitSensitivity = 3f;
    private float remainingMouseOrbit;
    private float mouseOrbitSpeed;
    public float zoomVelocity;

    public float creatureMoveLerpVelocity;
    public float creatureCameraSize;
    public float creatureZoomVelocity;

    public float maxCameraSize;
    public float minCameraSize;
    public Slider cameraSizeSlider;

    public float maxRadiusCameraPos;
    public float minRadiusCameraPos;
    public Slider radiusCameraPosSlider;

    private bool isPushingIn = false;
    private Vector3 pushInPos;
    public float pushInVelocity;
    //public float pushInZoomVelocity;
    public float pushInSize;

    private Planet planet;
    private void Awake()
    {
        instance = this; 
        
        radiusCameraPosSlider.value = (Vector2.Distance(transform.position, Vector2.zero) - minRadiusCameraPos) / (maxRadiusCameraPos - minRadiusCameraPos);

        //Camera.main.cullingMask |= 1 << LayerMask.NameToLayer("Light");
    }
    private void OnEnable()
    {
        HorizontalMouseWheel.Enable();
    }
    private void OnDisable()
    {
        HorizontalMouseWheel.Disable();
        ResetMouseOrbit();
    }

    // Start is called before the first frame update
    void Start()
    {
        planet = MouseManager.instance.planets[0];
    }

    // Update is called once per frame
    void Update()
    {
        //Creature creature = MouseManager.instance.creature;
        //if (creature == null)
        //{
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.S)) isPushingIn = false;
        if (Input.GetKey(KeyCode.D)) transform.RotateAround(centerPlanet.transform.position, Vector3.back, angularVelocity * Time.deltaTime);
        if (Input.GetKey(KeyCode.A)) transform.RotateAround(centerPlanet.transform.position, -Vector3.back, angularVelocity * Time.deltaTime);

        bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (!pointerOverUi)
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            cameraSizeSlider.normalizedValue += scroll * zoomVelocity;
        }

        float cameraSize = GetCameraSize(cameraSizeSlider.normalizedValue);
        float viewFraction = Mathf.InverseLerp(minCameraSize, maxCameraSize, cameraSize);
        UpdateMouseOrbit(Application.isFocused && !pointerOverUi, viewFraction);

        float radialStep = moveVelocity * Mathf.Lerp(MinMoveSpeedMultiplier, MaxMoveSpeedMultiplier, viewFraction) * Time.deltaTime;
        if (Input.GetKey(KeyCode.W)) transform.position += transform.up * radialStep;
        if (Input.GetKey(KeyCode.S)) transform.position -= transform.up * radialStep;
        if (Vector2.Distance(transform.position, Vector2.zero) > maxRadiusCameraPos) transform.position = transform.up * maxRadiusCameraPos;
        if (Vector2.Distance(transform.position, Vector2.zero) < minRadiusCameraPos) transform.position = transform.up * minRadiusCameraPos;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.S)) radiusCameraPosSlider.value = (Vector2.Distance(transform.position, Vector2.zero) - minRadiusCameraPos) / (maxRadiusCameraPos - minRadiusCameraPos);
        transform.position = radiusCameraPosSlider.value * (maxRadiusCameraPos - minRadiusCameraPos) * transform.up + minRadiusCameraPos * transform.up;
        //if (Vector3.Dot(transform.up, transform.position) < 0) transform.position = new Vector3(0, 0, -10);
        if (isPushingIn)
        {
            float objectDistance = Vector3.Distance(transform.position, pushInPos);
            float cameraDistance = Mathf.Abs(cameraSize - pushInSize);
            if (cameraDistance > 0f)
            {
                float pushInZoomVelocity = pushInVelocity * (objectDistance / cameraDistance);
                cameraSize = Mathf.Lerp(cameraSize, pushInSize, Time.deltaTime * pushInZoomVelocity);
                cameraSize = Mathf.Clamp(cameraSize, minCameraSize, maxCameraSize);
                cameraSizeSlider.normalizedValue = GetZoomPosition(cameraSize);
            }

            transform.position = Vector3.Lerp(transform.position, pushInPos, Time.deltaTime * pushInVelocity);
            if (Vector3.Distance(transform.position, pushInPos) <= 0.1f) isPushingIn = false;
        }

        foreach (Camera camera in cameras) camera.orthographicSize = cameraSize;

        Vector2 dir = transform.position - planet.transform.position;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90;
        transform.rotation = Quaternion.Euler(0, 0, angle);
        /*
    }
    else
    {
        transform.position = Vector3.Lerp(transform.position, creature.transform.position, Time.deltaTime * creatureMoveLerpVelocity);
        mainCamera.orthographicSize = Mathf.Lerp(mainCamera.orthographicSize, creatureCameraSize, creatureZoomVelocity) * Time.deltaTime;
    }
        */
    }

    private void UpdateMouseOrbit(bool acceptInput, float viewFraction)
    {
        float tilt = HorizontalMouseWheel.ReadNotches();
        if (acceptInput && tilt != 0f)
        {
            isPushingIn = false;
            remainingMouseOrbit += tilt * mouseOrbitSensitivity;
        }

        if (remainingMouseOrbit == 0f)
        {
            mouseOrbitSpeed = 0f;
            return;
        }

        float speedLimit = Mathf.Lerp(MinMouseOrbitSpeed, MaxMouseOrbitSpeed, viewFraction);
        float direction = Mathf.Sign(remainingMouseOrbit);
        if (mouseOrbitSpeed * direction < 0f) mouseOrbitSpeed = 0f;
        float targetSpeed = direction * Mathf.Clamp(Mathf.Abs(remainingMouseOrbit) * MouseOrbitResponse, 1f, speedLimit);
        float elapsed = Time.deltaTime;
        mouseOrbitSpeed = Mathf.MoveTowards(mouseOrbitSpeed, targetSpeed, MouseOrbitAcceleration * elapsed);
        float angleStep = Mathf.MoveTowards(0f, remainingMouseOrbit, Mathf.Abs(mouseOrbitSpeed) * elapsed);
        remainingMouseOrbit -= angleStep;
        if (remainingMouseOrbit == 0f) mouseOrbitSpeed = 0f;
        if (angleStep != 0f) transform.RotateAround(centerPlanet.transform.position, Vector3.back, angleStep);
    }

    private void ResetMouseOrbit()
    {
        remainingMouseOrbit = 0f;
        mouseOrbitSpeed = 0f;
    }

    private float GetCameraSize(float zoomPosition)
    {
        return minCameraSize * Mathf.Pow(maxCameraSize / minCameraSize, Mathf.Pow(zoomPosition, ZoomCurvePower));
    }

    private float GetZoomPosition(float cameraSize)
    {
        float zoomPosition = Mathf.Log(cameraSize / minCameraSize, maxCameraSize / minCameraSize);
        return Mathf.Pow(Mathf.Clamp01(zoomPosition), 1f / ZoomCurvePower);
    }

    public void PushIn(Vector3 pos)
    {
        ResetMouseOrbit();
        isPushingIn = true;
        pos.z = -10;
        pushInPos = pos;
    }
}
