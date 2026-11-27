using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Main menu: tombol di kiri, tata surya (latar) di kanan.</summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Kamera")]
    public Camera cam;
    public Vector3 focusPoint = Vector3.zero;
    public Vector3 cameraOffset = new Vector3(0f, 70f, -95f);
    public float shiftFraction = 0.42f;         // seberapa jauh tata surya digeser ke kanan
    public float swayDegrees = 5f;

    [Header("Tombol")]
    public Button startButton;
    public Button optionsButton;
    public Button quitButton;

    [Header("Options")]
    public GameObject optionsPanel;
    public Slider volumeSlider;
    public Toggle fullscreenToggle;
    public Button resetButton;
    public TMP_Text resetLabel;
    public Button optionsBackButton;

    float resetArmedUntil;
    float resetFeedbackUntil;
    TMP_Text startLabel;

    void Start()
    {
        Time.timeScale = 1f;
        if (!cam) cam = Camera.main;

        if (startButton)
        {
            startButton.onClick.AddListener(GameFlow.StartGame);
            startLabel = startButton.GetComponentInChildren<TMP_Text>(true);
            RefreshStartLabel();
        }
        if (optionsButton) optionsButton.onClick.AddListener(() => ShowOptions(true));
        if (quitButton)
        {
#if UNITY_WEBGL || UNITY_IOS
            quitButton.gameObject.SetActive(false);
#else
            quitButton.onClick.AddListener(Quit);
#endif
        }
        if (optionsBackButton) optionsBackButton.onClick.AddListener(() => ShowOptions(false));
        if (resetButton) resetButton.onClick.AddListener(OnResetClicked);

        if (volumeSlider)
        {
            volumeSlider.SetValueWithoutNotify(GameProgress.MasterVolume);
            volumeSlider.onValueChanged.AddListener(v => GameProgress.MasterVolume = v);
        }
        if (fullscreenToggle)
        {
            fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
            fullscreenToggle.onValueChanged.AddListener(v => Screen.fullScreen = v);
        }
        if (optionsPanel) optionsPanel.SetActive(false);
        if (resetLabel) resetLabel.text = "Reset Progress";
    }

    void RefreshStartLabel()
    {
        if (startLabel)
            startLabel.text = GameProgress.TutorialDone ? "Lanjutkan" : "Start Game";
    }

    void Update()
    {
        // kamera: goyang pelan mengelilingi tata surya
        if (cam)
        {
            float yaw = Mathf.Sin(Time.time * 0.12f) * swayDegrees;
            Vector3 offset = Quaternion.Euler(0f, yaw, 0f) * cameraOffset;
            Vector3 pos; Quaternion rot;
            CameraUtil.Pose(cam, focusPoint, offset, shiftFraction, out pos, out rot);
            cam.transform.SetPositionAndRotation(pos, rot);
        }

        if (Input.GetKeyDown(KeyCode.Escape) && optionsPanel && optionsPanel.activeSelf) ShowOptions(false);

        if (resetLabel && resetArmedUntil > 0f && Time.unscaledTime > resetArmedUntil)
        {
            resetArmedUntil = 0f;
            resetLabel.text = "Reset Progress";
        }
        if (resetLabel && resetFeedbackUntil > 0f && Time.unscaledTime > resetFeedbackUntil)
        {
            resetFeedbackUntil = 0f;
            resetLabel.text = "Reset Progress";
        }
    }

    void ShowOptions(bool show) { if (optionsPanel) optionsPanel.SetActive(show); }

    void OnResetClicked()
    {
        if (resetArmedUntil > 0f && Time.unscaledTime <= resetArmedUntil)
        {
            GameProgress.ResetAll();
            resetArmedUntil = 0f;
            resetFeedbackUntil = Time.unscaledTime + 2.5f;
            if (resetLabel) resetLabel.text = "Progress direset!";
            RefreshStartLabel();
        }
        else
        {
            resetFeedbackUntil = 0f;
            resetArmedUntil = Time.unscaledTime + 3f;
            if (resetLabel) resetLabel.text = "Yakin? Klik lagi";
        }
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
