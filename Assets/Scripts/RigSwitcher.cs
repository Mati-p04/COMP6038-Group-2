using UnityEngine;

public class RigSwitcher : MonoBehaviour
{
    [SerializeField] GameObject desktopCamera;        // camera with the desktop controls
    [SerializeField] GameObject xrOrigin;             // the VR rig (head and controllers)
    [SerializeField] bool forceXRInEditor = false;    // test the XR rig inside the editor

    void Awake()
    {
        // Compile-time switch: the Android (headset) build always uses XR.
#if UNITY_ANDROID && !UNITY_EDITOR
        bool useXR = true;
#else
        bool useXR = forceXRInEditor;
#endif
        desktopCamera.SetActive(!useXR); // exactly one rig is active at a time
        xrOrigin.SetActive(useXR);
    }
}
