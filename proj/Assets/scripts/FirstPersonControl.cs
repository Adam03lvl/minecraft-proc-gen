using UnityEngine;

public class FirstPersonControl : MonoBehaviour
{
  public float camAngleX = 0f;
  public float camAngleY = 1f;
  public float maxY = .55f * Mathf.PI;
  public float minY = .1f * Mathf.PI;
  public float cameraDistance = 5f;
  public float moveSpeed = 10f;
  public float yawSensitiviy = 1f;
  public float pitchSensitivity = .5f;
  public float turnVelocity = 10f;
  public float turnSmoothTime= .1f;
  public Camera activeCamera;
  public bool isFirstPerson;
  public CharacterController characterController;

  void Start()
  {
    Cursor.lockState = CursorLockMode.Locked;
    Cursor.visible = false;
    characterController = GetComponent<CharacterController>();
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

    if (!isFirstPerson)
    {
      handleThirdPersonMovement(direction);
      handleThirdPersonLook(-yaw, pitch);
    }
    else
    {
      handleFirstPersonLook(yaw, -pitch);
      transform.Translate(direction.normalized * moveSpeed * Time.deltaTime);
    }
  }

  void handleThirdPersonMovement(Vector3 direction)
  {
    float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg + activeCamera.transform.eulerAngles.y;
    float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref turnVelocity, turnSmoothTime);
    Vector3 moveDir = Quaternion.Euler(0, targetAngle, 0) * Vector3.forward; 

    if (direction.magnitude >= 0.1f)
    {
      transform.rotation = Quaternion.Euler(0f, angle, 0f);
      characterController.Move(moveDir.normalized * moveSpeed * Time.deltaTime);
    }
  }

  void handleFirstPersonLook(float yaw, float pitch)
  {
    transform.Rotate(0, yaw, 0);

    float camPitch = activeCamera.transform.localEulerAngles.x;
    float newPitch = pitch + camPitch;
    if (newPitch > 180) newPitch -= 360;
    newPitch = Mathf.Clamp(newPitch, -90f, 90f);

    Quaternion pitchQuat= Quaternion.Euler(newPitch, 0f, 0f);
    activeCamera.transform.localRotation = pitchQuat;
  }

  void handleThirdPersonLook(float yaw, float pitch)
  {
    camAngleX += 10 * yaw * Time.deltaTime;
    camAngleY += 10 * pitch * Time.deltaTime;

    camAngleY = Mathf.Clamp(camAngleY, minY, maxY);

    float cameraX = cameraDistance * Mathf.Cos(camAngleX) * Mathf.Sin(camAngleY);
    float cameraZ = cameraDistance * Mathf.Sin(camAngleX) * Mathf.Sin(camAngleY);
    float cameraY = cameraDistance * Mathf.Cos(camAngleY);

    Vector3 targetPosition = new(
      cameraX,
      cameraY,
      cameraZ
    );
    activeCamera.transform.position = transform.position + targetPosition;

    activeCamera.transform.LookAt(transform.position);
  }
}
