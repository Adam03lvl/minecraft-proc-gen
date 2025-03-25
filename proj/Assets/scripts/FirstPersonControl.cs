using UnityEngine;

public class FirstPersonControl : MonoBehaviour
{

  public float moveSpeed = 10f;
  public float yawSpeed = 1f;
  public float pitchSpeed = .5f;
  public Camera fpCamera;

  void Start()
  {
    Cursor.lockState = CursorLockMode.Locked;
    Cursor.visible = false;
    fpCamera = Camera.main;
  }

  void Update()
  {
    bool w = Input.GetKey(KeyCode.W); 
    bool s = Input.GetKey(KeyCode.S); 
    bool a = Input.GetKey(KeyCode.A); 
    bool d = Input.GetKey(KeyCode.D);

    Vector3 movement = new Vector3(
        d ? moveSpeed * Time.deltaTime : (a ? -moveSpeed * Time.deltaTime : 0),
        0,
        w ? moveSpeed * Time.deltaTime : (s ? -moveSpeed * Time.deltaTime : 0)
    );

    transform.Translate(movement);

    float yaw = Input.GetAxis("Mouse X") * yawSpeed;
    float pitch = -Input.GetAxis("Mouse Y") * pitchSpeed;
    float camPitch = fpCamera.transform.localEulerAngles.x;

    transform.Rotate(0, yaw, 0);

    float newPitch = pitch + camPitch;
    if (newPitch > 180) newPitch -= 360;
    newPitch = Mathf.Clamp(newPitch, -90f, 90f);

    Quaternion pitchQuaternion = Quaternion.Euler(newPitch, 0f, 0f);
    fpCamera.transform.localRotation = pitchQuaternion;
  }
}
