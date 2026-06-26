using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ResetButtonController : MonoBehaviour
{
    [SerializeField] private Button resetButton;

    private void OnEnable()
    {
        if (resetButton == null) return;

        resetButton.onClick.RemoveListener(ReloadScene);
        resetButton.onClick.AddListener(ReloadScene);
    }

    private void OnDisable()
    {
        if (resetButton == null) return;

        resetButton.onClick.RemoveListener(ReloadScene);
    }

    private void ReloadScene()
    {
        // Reset static data để nút Kick hoạt động lại sau khi load scene.
        KickButtonController.ResetKickState();

        Scene scene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(scene.buildIndex);
    }
}