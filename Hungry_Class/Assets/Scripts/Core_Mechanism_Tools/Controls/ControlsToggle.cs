using TMPro;
using UnityEngine;

/* The controls button in the pause menu.
   Each click switches between dragging and tapping, and the button shows the current choice. */

public class ControlsToggle : MonoBehaviour
{
    [SerializeField] private TMP_Text label;

    private void OnEnable()
    {
        ShowCurrentMode();
    }

    // Called by the button's On Click event
    public void SwitchControls()
    {
        AudioManager.PlayClick();

        if (ControlSettings.Mode == ControlMode.Drag)
            ControlSettings.Mode = ControlMode.Tap;
        else
            ControlSettings.Mode = ControlMode.Drag;

        ShowCurrentMode();
    }

    private void ShowCurrentMode()
    {
        label.text = ControlSettings.Mode == ControlMode.Drag ? "CONTROLS: DRAG" : "CONTROLS: TAP";
    }
}
