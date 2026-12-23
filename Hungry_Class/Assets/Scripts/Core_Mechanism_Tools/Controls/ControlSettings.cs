using UnityEngine;

public enum ControlMode
{
    Drag, // hold a food, drag it onto a student and let go
    Tap   // tap a food, then tap a student
}

/* Remembers which controls the player chose, even after closing the game.
   Any script can read ControlSettings.Mode. */

public static class ControlSettings
{
    private const string Save_Key = "ControlMode";

    public static ControlMode Mode
    {
        get { return (ControlMode)PlayerPrefs.GetInt(Save_Key, (int)ControlMode.Drag); }
        set
        {
            PlayerPrefs.SetInt(Save_Key, (int)value);
            PlayerPrefs.Save();
        }
    }
}
