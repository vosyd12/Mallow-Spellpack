// 씬 전환 요청과 로드 완료 확인에서 같은 빌드 씬 이름을 사용한다.
internal static class SceneNames
{
    public const string Title = "TitleScene"; // 앱 복귀 시 다시 시작할 타이틀
    public const string Lobby = "LobbyScene"; // 시작, 정산, 전투 중단 후 이동할 로비
    public const string Ingame = "IngameScene"; // 로비의 강화 정보를 넘길 전투 씬
}
