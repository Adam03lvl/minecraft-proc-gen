using UnityEngine;

public class PlayerControl : MonoBehaviour
{
  public float moveSpeed = 10f;
  public float camAngleX = 0f;
  public float camAngleY = 1f;
  public float maxY = .7f * Mathf.PI;
  public float minY = .1f * Mathf.PI;
  public float cameraDistance = 3f;
  public float yawSensitiviy = 1f;
  public float pitchSensitivity = .5f;
  public float xCamSensitivity = 10f;
  public float yCamSensitivity = 7f;
  public float turnVelocity = 10f;
  public float turnSmoothTime= .1f;

  public Vector3 velocity;

  public Camera activeCamera;
  public Transform head;

  private bool isFirstPerson;
  void Start()
  {
    Cursor.lockState = CursorLockMode.Locked;
    Cursor.visible = false;
    head = GameObject.Find("head").GetComponent<Transform>();
  }

  void Update()
  {
    activeCamera = CameraSwitcher.EnabledCamera;
    isFirstPerson = (activeCamera.name == "FirstPerson");

    float yaw = Input.GetAxis("Mouse X") * yawSensitiviy;
    float pitch = Input.GetAxis("Mouse Y") * pitchSensitivity;

    float hInput = Input.GetAxisRaw("Horizontal");
    float vInput = Input.GetAxisRaw("Vertical");
    Vector3 direction = new(hInput, 0, vInput);

    float flyInput = Input.GetAxisRaw("Jump");

    Vector3 movVector = Vector3.zero;

    if (!isFirstPerson)
    {
      movVector = handleThirdPersonMovement(direction);
      handleThirdPersonLook(yaw, pitch);
    }
    else
    {
      handleFirstPersonLook(yaw, pitch);
      movVector = transform.TransformDirection(direction.normalized) * moveSpeed * Time.deltaTime;
    }

    movVector.y += flyInput * moveSpeed * Time.deltaTime;

    transform.Translate(movVector, Space.World);
  }

  Vector3 handleThirdPersonMovement(Vector3 direction)
  {
    if (direction.magnitude < 0.1f)
      return Vector3.zero;

    float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg + activeCamera.transform.eulerAngles.y;
    float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref turnVelocity, turnSmoothTime);
    transform.rotation = Quaternion.Euler(0f, angle, 0f);

    Vector3 moveDir = Quaternion.Euler(0, targetAngle, 0) * Vector3.forward; 
    return moveDir.normalized * moveSpeed * Time.deltaTime;
  }

  void handleFirstPersonLook(float yaw, float pitch)
  {
    transform.Rotate(0, yaw, 0);

    float camPitch = activeCamera.transform.localEulerAngles.x;
    float newPitch = camPitch - pitch;
    if (newPitch > 180) newPitch -= 360;
    newPitch = Mathf.Clamp(newPitch, -90f, 90f);

    Quaternion pitchQuat= Quaternion.Euler(newPitch, 0f, 0f);
    activeCamera.transform.localRotation = pitchQuat;
  }

  void handleThirdPersonLook(float yaw, float pitch)
  {
    camAngleX -= xCamSensitivity * yaw * Time.deltaTime;
    camAngleY += yCamSensitivity * pitch * Time.deltaTime;

    camAngleY = Mathf.Clamp(camAngleY, minY, maxY);

    Vector3 targetPosition = new(
      cameraDistance * Mathf.Cos(camAngleX) * Mathf.Sin(camAngleY),
      cameraDistance * Mathf.Cos(camAngleY),
      cameraDistance * Mathf.Sin(camAngleX) * Mathf.Sin(camAngleY)
    );
    activeCamera.transform.position = head.position + targetPosition;

    activeCamera.transform.LookAt(head.position);
  }
}
