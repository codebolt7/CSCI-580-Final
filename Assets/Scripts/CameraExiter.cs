using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class CameraExiter : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            GetComponent<FreeCamera>().enabled = false;
        }
        else if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            GetComponent<FreeCamera>().enabled = true;
        }
    }
}
