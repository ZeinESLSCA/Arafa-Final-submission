using UnityEngine;

// Escape used to quit the game here. Escape now opens the pause menu (see PauseMenu.cs),
// which has its own "Quit Game" button. This component is kept (empty) so the
// object in the Over scene that uses it does not show a "missing script" warning.
// You can safely remove it from that object.
public class QuitApplication : MonoBehaviour
{
}
