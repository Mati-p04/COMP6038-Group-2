using UnityEngine;

public class RigSwitcher : MonoBehaviour
{
    [SerializeField] GameObject desktopCamera;        // camera with the desktop controls
    [SerializeField] GameObject xrOrigin;             // the VR rig
    [SerializeField] bool forceXRInEditor = false;    // used to test the XR rig inside the editor

    void Awake()
    {
        // a compile time switch since the Android build always uses XR
#if UNITY_ANDROID && !UNITY_EDITOR
        bool useXR = true;
#else
        bool useXR = forceXRInEditor;
#endif
        desktopCamera.SetActive(!useXR); // makes sure only one rig is active at the same time
        xrOrigin.SetActive(useXR);
    }
}
