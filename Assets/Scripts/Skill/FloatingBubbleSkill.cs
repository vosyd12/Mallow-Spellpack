using UnityEngine;

// 떠다니는 비눗방울 자동 시전
public class FloatingBubbleSkill : SkillBehaviour
{
    [SerializeField] private FloatingBubble _bubblePrefab;
    [SerializeField] private LineRenderer _trace;

    [SerializeField]
    private SkillData _data = new SkillData
    {
        _skillId = "FloatingBubble",
        _element = Element.Water,
        _shape = SkillData.SkillShape.Projectile,
        _baseDamage = 9f,
        _coolDown = 6f
    };

    public override SkillData Data => _data;

    // 카드 뒷면에 표시할 스킬의 동작 원리
    public override string CardDescription => "사방으로 퍼진 방울이 닿으면 터집니다.";

    // level에 해당하는 기본 효과를 카드의 비교 문구로 반환한다.
    protected override string CardEffect(int level) => $"방울 {GetCount(level)}개";

    // 시전과 미리보기에 공통으로 사용할 level별 발사할 방울 수를 계산한다.
    private int GetCount(int level) => level == 5 ? 12 : 2 * level + 1;

    // 크기가 다른 방울을 여러 방향으로 생성한다.
    public override bool TryCast(Player player, EnemySpawner enemySpawner)
    {
        if (!isActiveAndEnabled || _bubblePrefab == null ||
            !SkillCast.Ready(player, enemySpawner, Data))
        {
            return false;
        }

        int level = Data.LevelCappedAtFive; // 이번 시전의 1~5단계 효과 레벨
        var cast = new SkillCast(player, enemySpawner, Data, _trace);
        // 이번에 내보낼 방울 수
        int count = GetCount(level);
        float start = Random.Range(0f, 360f);
        for (int i = 0; i < count; i++)
        {
            float angle = start + 360f * i / count;
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
            Instantiate(_bubblePrefab, player.transform.position, Quaternion.identity)
                .Launch(cast, direction, Random.Range(0.7f, 1.3f));
        }

        return true;
    }
}
