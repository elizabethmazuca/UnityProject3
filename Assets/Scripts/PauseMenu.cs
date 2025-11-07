using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Audio (Master only)")]
    [SerializeField] private Slider masterSlider;

    [Header("Scene Names")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    bool _paused;

    void Awake()
    {
        if (pausePanel) pausePanel.SetActive(false);
        if (settingsPanel) settingsPanel.SetActive(false);

        if (!PlayerPrefs.HasKey("vol_master")) PlayerPrefs.SetFloat("vol_master", 0.5f);
        var v = PlayerPrefs.GetFloat("vol_master", 0.5f);
        if (masterSlider) masterSlider.value = v;
        AudioListener.volume = Mathf.Clamp01(v);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) TogglePause();
    }

    public void TogglePause()
    {
        _paused = !_paused;
        Time.timeScale = _paused ? 0f : 1f;
        if (pausePanel) pausePanel.SetActive(_paused);
        if (!_paused && settingsPanel) settingsPanel.SetActive(false);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void OnResume() { if (_paused) TogglePause(); }
    public void OnOpenSettings() { if (pausePanel && settingsPanel) settingsPanel.SetActive(true); }
    public void OnCloseSettings() { if (settingsPanel) settingsPanel.SetActive(false); }

    public void OnRestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void OnExitToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadSceneAsync(0);
    }

    public void OnQuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void OnMasterVolumeChanged(float v)
    {
        AudioListener.volume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat("vol_master", v);
    }
}
