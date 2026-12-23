using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 닫힌 설정창과 별개로 HUD에서 Android 뒤로가기와 톱니 버튼을 함께 처리한다.
public sealed class IngameSettingsController : MonoBehaviour
{
    private const string LobbySceneName = "LobbyScene"; // 전투를 중단하고 돌아갈 빌드 씬 이름
    [SerializeField] private Player _player; // 전투 가능 여부와 피격 진동 설정을 제공한다.
    [SerializeField] private FloatingJoystick _joystick; // 열 때 진행 중인 드래그를 해제한다.
    [SerializeField] private Button _openButton; // 안전 영역 좌측 상단의 톱니 버튼이다.
    [SerializeField] private Button _closeButton; // 인게임 설정창의 닫기 버튼이다.
    [SerializeField] private RectTransform _panel; // 배경 입력까지 차단하는 설정창 루트다.
    [SerializeField] private Toggle _vibration; // 피격 진동 사용 여부를 선택한다.
    [SerializeField] private TMP_Text _vibrationLabel; // 색상과 관계없이 현재 선택을 표시한다.
    [SerializeField] private Button _lobbyButton; // 설정창에서 로비 이동 여부를 묻는 버튼
    [SerializeField] private GameObject _lobbyConfirmation; // 확인과 취소 버튼을 담은 창
    [SerializeField] private Button _confirmLobby; // 현재 전투를 정산 없이 종료한다.
    [SerializeField] private Button _cancelLobby; // 전투를 멈춘 채 설정으로 돌아간다.
    private bool _loadingLobby; // 로딩이 시작되면 재입력과 중복 전환을 차단한다.

    private bool _paused; // 이 창이 시간을 멈춘 경우에만 닫을 때 복구한다.
    private float _previousScale; // 열기 직전의 게임 시간 배율이다.
    private bool _joystickWasEnabled; // 원래 꺼져 있던 입력은 닫을 때 켜지 않는다.
    private int _lastChangeFrame = -1; // 같은 프레임에 버튼과 뒤로가기가 중복 처리되지 않게 한다.

    // 카드 연출과 전투 종료가 시간 배율을 제어하는 동안에는 창을 열지 않는다.
    private bool CanOpen => !_paused && Time.timeScale > 0f &&
        _player.CanAct && !_player.IsLevelUpCardOpen;

    // HUD가 켜질 때 인게임 씬에서만 버튼과 토글 이벤트를 연결한다.
    private void OnEnable()
    {
        // 필수 연결이 빠진 상태에서 시간을 정지하면 창을 닫을 수 없으므로 먼저 검사한다.
        if (!_player || !_joystick || !_openButton || !_closeButton ||
            !_panel || !_vibration || !_vibrationLabel || !_lobbyButton ||
            !_lobbyConfirmation || !_confirmLobby || !_cancelLobby)
        {
            Debug.LogError("인게임 설정창의 Inspector 연결을 확인하세요.", this);
            enabled = false;
            return;
        }

        _openButton.onClick.AddListener(OpenSettings);
        _closeButton.onClick.AddListener(CloseSettings);
        _lobbyButton.onClick.AddListener(ShowLobbyConfirmation);
        _confirmLobby.onClick.AddListener(ConfirmLobby);
        _cancelLobby.onClick.AddListener(CancelLobby);
        _vibration.onValueChanged.AddListener(ChangeVibration);
    }

    // HUD가 사라지면 입력 구독과 이 창의 일시정지를 해제한다.
    private void OnDisable()
    {
        // 씬 전환이나 HUD 비활성화 때도 메뉴가 정지한 시간을 돌려놓는다.
        if (_openButton)
            _openButton.onClick.RemoveListener(OpenSettings);
        if (_closeButton)
            _closeButton.onClick.RemoveListener(CloseSettings);
        if (_lobbyButton)
            _lobbyButton.onClick.RemoveListener(ShowLobbyConfirmation);
        if (_confirmLobby)
            _confirmLobby.onClick.RemoveListener(ConfirmLobby);
        if (_cancelLobby)
            _cancelLobby.onClick.RemoveListener(CancelLobby);
        if (_vibration)
            _vibration.onValueChanged.RemoveListener(ChangeVibration);

        CloseSettings();
    }

    // 전투 상태에 맞춰 톱니 버튼을 갱신하고 뒤로가기로 창을 전환한다.
    private void Update()
    {
        // Android 시스템 뒤로가기와 에디터 Esc는 같은 입력으로 전달된다.
        _openButton.interactable = CanOpen;
        if (_loadingLobby || _lastChangeFrame == Time.frameCount ||
            Keyboard.current?.escapeKey.wasPressedThisFrame != true)
        {
            return;
        }

        // 확인창에서는 뒤로가기 한 번으로 전투가 재개되지 않게 한다.
        if (_paused && _lobbyConfirmation.activeSelf)
            CancelLobby();
        else if (_paused)
            CloseSettings();
        else
            OpenSettings();
    }

    // 톱니 버튼이나 뒤로가기로 열 때 진행 중인 조작을 취소하고 전투를 멈춘다.
    private void OpenSettings()
    {
        // 닫기와 열기가 한 프레임에 겹쳐도 기존 배율을 한 번만 저장한다.
        if (!CanOpen || _lastChangeFrame == Time.frameCount)
            return;

        // 조이스틱의 OnDisable이 이동 값을 초기화하기 전에 활성 상태를 보관한다.
        _lastChangeFrame = Time.frameCount;
        _paused = true;
        _previousScale = Time.timeScale;
        _joystickWasEnabled = _joystick.enabled;
        _joystick.enabled = false;
        Time.timeScale = 0f;

        // 처음 표시할 때는 저장 이벤트를 발생시키지 않는다.
        _vibration.SetIsOnWithoutNotify(_player.VibrateOnDamage);
        RefreshVibrationLabel();
        SetLobbyConfirmation(false);
        _panel.gameObject.SetActive(true);
    }

    // 로비 버튼은 이동하지 않고 먼저 중단 여부를 묻는다.
    private void ShowLobbyConfirmation()
    {
        if (_paused && !_loadingLobby && _lastChangeFrame != Time.frameCount)
            SetLobbyConfirmation(true);
    }

    // 취소 버튼과 뒤로가기는 시간 배율과 조이스틱을 건드리지 않는다.
    private void CancelLobby()
    {
        if (!_loadingLobby)
            SetLobbyConfirmation(false);
    }

    // visible이 참이면 확인창만 입력을 받고 거짓이면 설정 버튼을 다시 허용한다.
    private void SetLobbyConfirmation(bool visible)
    {
        _lastChangeFrame = Time.frameCount;
        _closeButton.interactable = !visible;
        _vibration.interactable = !visible;
        _lobbyButton.interactable = !visible;
        _lobbyConfirmation.SetActive(visible);
    }

    // 확인을 눌렀을 때만 정산을 생략하고 로비로 전환한다.
    private void ConfirmLobby()
    {
        if (!_paused || _loadingLobby || !_lobbyConfirmation.activeSelf ||
            _lastChangeFrame == Time.frameCount)
            return;

        // 로드 도중에는 전투를 계속 멈추고 씬이 내려갈 때 OnDisable에서 시간을 복구한다.
        _loadingLobby = true;
        _confirmLobby.interactable = false;
        _cancelLobby.interactable = false;
        try
        {
            if (Application.CanStreamedLevelBeLoaded(LobbySceneName) &&
                SceneManager.LoadSceneAsync(LobbySceneName, LoadSceneMode.Single) != null)
                return;

            Debug.LogError("빌드 씬 목록에서 LobbyScene을 확인하세요.", this);
        }
        catch (System.Exception error) // 로드를 시작하지 못한 원인을 콘솔에 남긴다.
        {
            Debug.LogException(error, this);
        }

        // 로드 요청이 실패하면 확인과 취소를 다시 허용한다.
        _loadingLobby = false;
        _confirmLobby.interactable = true;
        _cancelLobby.interactable = true;
    }

    // 닫기 버튼이나 뒤로가기 입력 시 창을 열기 전의 게임 상태로 돌아간다.
    private void CloseSettings()
    {
        // 중복 닫기가 다른 UI의 일시정지를 해제하지 않도록 한다.
        if (!_paused)
            return;

        _lastChangeFrame = Time.frameCount;
        _paused = false;
        Time.timeScale = _previousScale;
        if (_panel)
            _panel.gameObject.SetActive(false);
        if (_joystick && !_loadingLobby)
            _joystick.enabled = _joystickWasEnabled;
    }

    // useVibration은 토글에서 선택한 피격 진동 사용 여부다.
    private void ChangeVibration(bool useVibration)
    {
        _player.SetVibrateOnDamage(useVibration);
        RefreshVibrationLabel();
    }

    // 진동 사용 여부를 색상과 함께 한글로 표시한다.
    private void RefreshVibrationLabel()
    {
        _vibrationLabel.text = _vibration.isOn ? "피격 진동   켜짐" : "피격 진동   꺼짐";
        _vibrationLabel.color = _vibration.isOn ? new Color32(255, 236, 164, 255) : new Color32(223, 207, 225, 255);
    }
}
