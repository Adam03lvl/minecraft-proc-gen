using UnityEngine;

public class CameraSwitcher : MonoBehaviour
{

  public Camera firstPersonCamera;
  public Camera thirdPersonCamera;
  public static Camera EnabledCamera { get; private set;}

  void Start()
  {
    firstPersonCamera = GameObject.Find("FirstPerson").GetComponent<Camera>();
    thirdPersonCamera = GameObject.Find("ThirdPerson").GetComponent<Camera>();
    enableFirstPerson();
  }

  void Update()
  {
    if (Input.GetKeyDown(KeyCode.C))
    {
      if (firstPersonCamera.enabled) enableThirdPerson(); 
      else enableFirstPerson();
    }
  }

  void enableFirstPerson()
  {
    firstPersonCamera.enabled = true;
    thirdPersonCamera.enabled = false;
    EnabledCamera = firstPersonCamera;
  } 

  void enableThirdPerson()
  {
    firstPersonCamera.enabled = false;
    thirdPersonCamera.enabled = true;
    EnabledCamera = thirdPersonCamera;
  }
}
