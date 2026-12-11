using UnityEngine;

public class VolumeControl : MonoBehaviour
{
    public GameObject volController;

    public void ToggleVolumeControl()
    {
        bool show = !volController.activeSelf;
        volController.SetActive(show);
        Time.timeScale = show ? 0 : 1;
    }
}
