using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

public class EndScene : MonoBehaviour
{
    private bool isLoadingMenu;

    private void Update()
    {
        if (isLoadingMenu || !WasAnyKeyOrMouseButtonPressed()) return;

        isLoadingMenu = true;
        SceneManager.LoadScene("MenuPrincipal");
    }

    private static bool WasAnyKeyOrMouseButtonPressed()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            return true;

        if (Mouse.current == null) return false;

        foreach (var control in Mouse.current.allControls)
        {
            if (control is ButtonControl button && button.wasPressedThisFrame)
                return true;
        }

        return false;
    }
}
