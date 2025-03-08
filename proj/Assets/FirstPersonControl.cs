using UnityEngine;

public class FirstPersonControl : MonoBehaviour
{

  public float frowardSpeed = 10f;
  // Start is called once before the first execution of Update after the MonoBehaviour is created
  void Start()
  {

  }

  // Update is called once per frame
  void Update()
  {
    if (Input.GetKey(KeyCode.W))
    {
      transform.transform.Translate(new Vector3(0, 0, frowardSpeed * Time.deltaTime));
    }
  }
}
