using UnityEngine;

// 보호막의 생성과 균열, 소멸을 관리한다.
public sealed partial class SkillVfx
{
    // 보호막 중심 pos에 level에 맞는 단계 장식을 붙인다.
    public void ShieldRank(Vector2 pos, int level) => Accent(pos,.91f,Gold,level);

    // owner에게 life초 동안 보호막을 붙이고 초기 흡수량 absorption을 균열 기준으로 저장한다.
    public void Shield(Transform owner, float life, int absorption)
    {
        // 다시 시전할 때 이전 보호막과 균열을 정리한 뒤 새 효과를 연결한다.
        EndShield();
        Active("EarthShield",life);
        _absorption = absorption;
        _shield = Draw("shield",owner.position,1.9f,life,.18f,order:14,anchor:owner);
        _cracks = Draw("dust",owner.position,1.83f,life,0,spin:12,material:_fracture,tint:Gold,anchor:owner);
        Flash(owner.position,Gold,1.8f,15,_shieldProfile);
    }

    // 피격 위치 pos에서 잔여 흡수량 remaining에 따라 균열 또는 파괴 효과를 낸다.
    public void Block(Vector2 pos, int remaining)
    {
        if (_cracks != null)
        {
            // ratio는 초기 흡수량 대비 남은 비율이며 균열 단계와 투명도를 결정한다.
            float ratio = remaining / Mathf.Max(1,_absorption);
            Style(_cracks.Image, 6, ratio <= .15f ? 5 : ratio <= .4f ? 3 : ratio <= .7f ? 2 : 0);
            _cracks.Alpha = ratio <= .15f ? 1f : ratio <= .4f ? .7f : ratio <= .7f ? .42f : .1f;
        }
        // 흡수량이 소진될 때만 돌조각과 파괴 섬광을 재생한다.
        if (remaining <= 0)
        {
            Scatter(pos,1.74f,true);
            Flash(pos,Gold,2.6f,32,_breakProfile);
        }
        else Sparks(pos,Gold,8);
    }

    // 보호막과 균열을 함께 숨기고 다음 시전을 위해 참조를 비운다.
    public void EndShield()
    {
        _until["EarthShield"] = 0f;
        if (_shield != null) _shield.Image.enabled = false;
        if (_cracks != null) _cracks.Image.enabled = false;
        _shield = _cracks = null;
    }
}
