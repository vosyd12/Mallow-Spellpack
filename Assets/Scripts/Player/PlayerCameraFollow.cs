using UnityEngine;

// 카메라의 원래 깊이를 유지하면서 플레이어의 평면 위치를 따라간다.
public class PlayerCameraFollow : MonoBehaviour
{
    [SerializeField]
    private Transform _target;

    [Header("맵 경계")]
    [SerializeField]
    private BoxCollider2D _leftWall;
    [SerializeField]
    private BoxCollider2D _rightWall;
    [SerializeField]
    private BoxCollider2D _topWall;
    [SerializeField]
    private BoxCollider2D _bottomWall;

    private Camera _camera;
    private float _defaultSize;

    // 카메라 컴포넌트와 기본 화면 크기를 저장한다.
    private void Awake()
    {
        _camera = GetComponent<Camera>();
        _defaultSize = _camera.orthographicSize;
    }

    // 플레이어를 추적하고 화면이 맵 내부에 위치하도록 제한한다.
    private void LateUpdate()
    {
        if (_target == null)
        {
            return;
        }

        Vector3 position = _target.position;

        // 플레이어의 X Y만 따라가고 카메라 깊이는 유지한댜.
        position.z = transform.position.z;

        ApplyCameraView(position, _defaultSize);
    }

    // 요청한 카메라 위치와 크기를 맵 경계 안으로 보정한다.
    public void ApplyCameraView(Vector3 position, float size)
    {
        // 경계 참조가 누락되면 기존 카메라 이동을 유지한다.
        if (_leftWall == null ||
            _rightWall == null ||
            _topWall == null ||
            _bottomWall == null)
        {
            _camera.orthographicSize = size;
            transform.position = position;
            return;
        }

        // 각 벽의 안쪽 면을 실제 카메라 경계로 사용한다.
        float left = _leftWall.bounds.max.x;        
        float right = _rightWall.bounds.min.x;
        float bottom = _bottomWall.bounds.max.y;
        float top = _topWall.bounds.min.y;

        /*
         ______________ = top
        |              |
        | = left       | = right
        |______________|
               = bottom
        */

        float mapWidth = right - left;
        float mapHeight = top - bottom;

        // 잘못된 경계 설정으로 카메라 크기가 음수가 되는 것을 방지한다.
        if (mapWidth <= 0f || mapHeight <= 0f)
        {
            return;
        }

        // 화면 비율에 따라 맵 내부에 들어갈 수 있는 최대 크기를 계산한다.
        float maxSize = Mathf.Min(
            mapHeight * 0.5f,
            mapWidth * 0.5f / _camera.aspect);

        float halfHeight = Mathf.Min(size, maxSize);
        float halfWidth = halfHeight * _camera.aspect;

        // 화면의 가장자리가 벽을 넘어가지 않도록 중심 좌표를 제한한다.
        position.x = Mathf.Clamp(
            position.x,
            left + halfWidth,
            right - halfWidth);

        position.y = Mathf.Clamp(
            position.y,
            bottom + halfHeight,
            top - halfHeight);

        _camera.orthographicSize = halfHeight;
        transform.position = position;
    }
}