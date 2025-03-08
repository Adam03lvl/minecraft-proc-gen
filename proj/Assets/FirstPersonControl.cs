using UnityEngine;

public class FirstPersonControl : MonoBehaviour
{

  public float frowardSpeed = 1f;
  // Start is called once before the first execution of Update after the MonoBehaviour is created
  void Start()
  {

  }

  // Update is called once per frame
  void Update()
  {
    transform.transform.Translate(new Vector3(0, 0, Input.GetKey(KeyCode.W) ? frowardSpeed * Time.deltaTime : 0));
    transform.transform.Translate(new Vector3(0, 0, Input.GetKey(KeyCode.S) ? - frowardSpeed * Time.deltaTime : 0));
    transform.transform.Translate(new Vector3(Input.GetKey(KeyCode.D) ? frowardSpeed * Time.deltaTime : 0, 0, 0));
    transform.transform.Translate(new Vector3(Input.GetKey(KeyCode.A) ? - frowardSpeed * Time.deltaTime : 0, 0, 0));
  }
}
