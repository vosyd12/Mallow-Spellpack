using System;
using UnityEngine;
using UnityEngine.UI;

// 카운트다운 숫자에 따라 미리 배치된 UI 파티클의 표시 수량을 관리한다.
public class CountdownParticleEffect : MonoBehaviour
{
    [Serializable]
    private struct ParticleCount
    {
        [Min(0)]
        public int SparkleCount;    // 별 모양 입자 수

        [Min(0)]
        public int RadialCount;     // 방사형 빛줄기 수

        [Min(0)]
        public int DustCount;       // 마력 가루 입자 수

        // 카운트다운 단계에 사용할 종류별 입자 수를 설정한다.
        public ParticleCount(
            int sparkleCount,
            int radialCount,
            int dustCount)
        {
            SparkleCount = sparkleCount;
            RadialCount = radialCount;
            DustCount = dustCount;
        }
    }

    [Header("파티클 참조")]
    [SerializeField]
    private Image[] _sparkleParticles;

    [SerializeField]
    private Image[] _radialParticles;

    [SerializeField]
    private Image[] _dustParticles;

    [Header("카운트다운 단계별 파티클 수량")]
    [SerializeField]
    private ParticleCount _countdown5 = new ParticleCount(2, 1, 1);

    [SerializeField]
    private ParticleCount _countdown4 = new ParticleCount(3, 2, 2);

    [SerializeField]
    private ParticleCount _countdown3 = new ParticleCount(5, 4, 3);

    [SerializeField]
    private ParticleCount _countdown2 = new ParticleCount(7, 6, 5);

    [SerializeField]
    private ParticleCount _countdown1 = new ParticleCount(10, 9, 7);

    [SerializeField]
    private ParticleCount _countdown0 = new ParticleCount(14, 12, 10);

    private int _currentNumber = -1;

    // 카운트다운 시작 전 모든 파티클을 숨기고 입력 감지를 해제한다.
    private void Awake()
    {
        InitializeParticles(_sparkleParticles);
        InitializeParticles(_radialParticles);
        InitializeParticles(_dustParticles);

        ResetParticles();
    }

    // 표시 영역이 비활성화되면 이전 카운트다운 상태를 정리한다.
    private void OnDisable()
    {
        ResetParticles();
    }

    // 현재 카운트다운 숫자에 해당하는 파티클 수량을 적용한다.
    public void ShowParticles(int number)
    {
        // 표시 범위를 벗어난 숫자는 기존 파티클을 정리하고 종료한다.
        if (number < 0 || number > 5)
        {
            ResetParticles();
            return;
        }

        // 같은 숫자에서는 이미 적용한 파티클 상태를 유지한다.
        if (_currentNumber == number)
        {
            return;
        }

        ParticleCount count = GetParticleCount(number);

        _currentNumber = number;

        // 기존에 배치한 이미지 중 현재 단계에 필요한 수량만 표시한다.
        SetVisibleCount(_sparkleParticles, count.SparkleCount);
        SetVisibleCount(_radialParticles, count.RadialCount);
        SetVisibleCount(_dustParticles, count.DustCount);
    }

    // 카운트다운 종료 시 파티클을 숨기고 다음 연출을 준비한다.
    public void ResetParticles()
    {
        _currentNumber = -1;

        SetVisibleCount(_sparkleParticles, 0);
        SetVisibleCount(_radialParticles, 0);
        SetVisibleCount(_dustParticles, 0);
    }

    // 카운트다운 숫자에 대응하는 Inspector 설정을 반환한다.
    private ParticleCount GetParticleCount(int number)
    {
        return number switch
        {
            5 => _countdown5,
            4 => _countdown4,
            3 => _countdown3,
            2 => _countdown2,
            1 => _countdown1,
            0 => _countdown0,
            _ => default
        };
    }

    // 파티클 이미지가 전투 중 터치와 클릭 입력을 가로채지 않도록 설정한다.
    private void InitializeParticles(Image[] particles)
    {
        // 연결된 파티클이 없는 그룹은 초기화를 생략한다.
        if (particles == null)
        {
            return;
        }

        foreach (Image particle in particles)
        {
            // Inspector에 비어 있는 슬롯은 제외한다.
            if (particle == null)
            {
                continue;
            }

            particle.raycastTarget = false;
        }
    }

    // 미리 배치된 이미지 중 지정된 수량만 활성화한다.
    private void SetVisibleCount(
        Image[] particles,
        int visibleCount)
    {
        // 연결된 파티클이 없는 그룹은 표시 처리를 생략한다.
        if (particles == null)
        {
            return;
        }

        int count = Mathf.Clamp(
            visibleCount,
            0,
            particles.Length);

        for (int i = 0; i < particles.Length; i++)
        {
            Image particle = particles[i];

            // 누락된 참조는 건너뛰고 나머지 이미지를 처리한다.
            if (particle == null)
            {
                continue;
            }

            bool shouldShow = i < count;

            // 표시 상태가 변경되는 경우에만 이미지 활성 상태를 갱신한다.
            if (particle.enabled != shouldShow)
            {
                particle.enabled = shouldShow;
            }
        }
    }
}