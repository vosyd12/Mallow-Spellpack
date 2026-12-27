using UnityEngine;

// 낙뢰 예고와 음영, 연쇄 번개와 웅덩이 전도를 표시한다.
public sealed partial class SkillVfx
{
    // position과 radius는 착탄 중심과 월드 반경, seconds는 타격까지 남은 예고 시간(초)이다.
    public void Warning(Vector2 position, float radius, float seconds)
    {
        DrawStormCircle(position, radius, seconds, new Color(1f, .09f, .08f));
    }

    // center와 radius는 판정 중심과 월드 반경, seconds는 유지 시간(초), tint는 표시 색상이다.
    private void DrawStormCircle(Vector2 center, float radius, float seconds, Color tint)
    {
        // 사각 메시만 재사용하고 반경이 실제 피해 범위와 일치하도록 크기를 고정한다.
        Vector2 size = _sprites["dust"].bounds.size; // 배율 적용 전 메시의 가로·세로 길이
        Draw("dust", center, radius * 2f / size.x, seconds, order: 4,
            tint: tint, height: radius * 2f / size.y, priority: Priority.Essential, style: 10);
    }

    // camera는 낙뢰를 시전한 전투 카메라다. 중복 시전 시 한 장의 음영만 연장한다.
    public void Storm(Camera camera)
    {
        _sky = camera;
        _stormEnd = Time.time + LightningStormSkill.Duration;
        Active("LightningStorm", LightningStormSkill.Duration);
    }

    // 시전 시작과 끝에만 밝기를 바꾸고 레벨업 일시정지 중에는 현재 밝기를 유지한다.
    private void UpdateStormShade()
    {
        if (_stormShade == null || _stormEnd <= 0f)
        {
            return;
        }

        // remaining은 음영이 끝날 때까지 남은 전투 시간(초)이다.
        float remaining = _stormEnd - Time.time;
        if (_sky == null || remaining <= 0f)
        {
            _stormShade.enabled = false;
            _stormEnd = 0f;
            return;
        }

        // height는 카메라의 월드 높이, size는 원본 스프라이트의 월드 크기다.
        float height = 2f * _sky.orthographicSize;
        Vector2 size = _stormShade.sprite.bounds.size;
        _stormShade.transform.localScale = new Vector3(height * _sky.aspect / size.x, height / size.y, 1f);

        // 첫 타격은 즉시 시작하므로 약한 음영에서 0.16초간 진해지고 마지막 0.32초에 걷힌다.
        float elapsed = LightningStormSkill.Duration - remaining; // 시전 이후 경과 시간(초)
        Color tint = _stormShade.color; // 씬에 지정한 색상에 시간별 불투명도만 적용한다.
        tint.a = _stormOpacity * Mathf.SmoothStep(0.55f, 1f, elapsed / 0.16f)
            * Mathf.SmoothStep(0f, 1f, remaining / 0.32f);
        _stormShade.color = tint;
        _stormShade.enabled = true;
    }

    // 시작점 start에서 direction을 따라 번개의 짧은 가지를 그린다.
    private void Branch(Vector2 start, Vector2 direction)
    {
        // turn은 갈라지는 쪽을 고르고 fork는 가지의 방향과 길이를 정한다.
        float turn = Mathf.Sin(_boltIndex*42.43f);
        Vector2 fork = direction + Vector2.Perpendicular(direction) * (turn < 0 ? -.58f : .58f);
        Draw("stroke",start+fork*.5f,Mathf.Clamp(fork.magnitude,.48f,2),.12f,.65f,
            angle:Vector2.SignedAngle(Vector2.up,fork),height:fork.magnitude);
    }

    // from과 to 사이를 번개로 잇고 도착점에 level에 맞는 타격 효과를 낸다.
    public void Chain(Vector2 from, Vector2 to, int level)
    {
        Active("LightningChain",.32f);
        // delta는 두 지점 사이의 변위, angle은 세로 번개를 돌릴 각도(도)다.
        Vector2 delta = to-from;
        float angle = Vector2.SignedAngle(Vector2.up,delta);
        Draw("stroke",(from+to)*.5f,Mathf.Min(3f,delta.magnitude),.17f,.92f,angle:angle,height:delta.magnitude,priority:Priority.Essential);
        Draw("line",(from+to)*.5f,delta.magnitude*1.08f,.11f,.47f,angle:angle+90,tint:Volt,height:.7f);
        // 줄기를 먼저 그린 뒤 중간 가지와 도착점의 효과를 겹친다.
        Branch(from+delta*.5f,delta*.25f);
        Accent(to,.45f,Volt,level);
        Impact(to,Element.Lightning);
    }

    // pos는 전도된 웅덩이 중심, radius는 웅덩이의 실제 월드 반경이다.
    public void Conduct(Vector2 pos, float radius)
    {
        DrawStormCircle(pos, radius, .4f, new Color(.18f, .78f, 1f));
        Sparks(pos,Volt,12);
    }
}
