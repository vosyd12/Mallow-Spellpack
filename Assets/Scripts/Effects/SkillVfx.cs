using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 전투 판정과 분리된 씬 전용 효과. 지속 시간은 전투 시간에 맞춘다.
// 도메인 재로드를 꺼도 이전 플레이의 정적 상태가 다음 실행에 남지 않도록 초기화한다.
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public sealed partial class SkillVfx : MonoBehaviour
{
    public static SkillVfx Current { get; private set; }
    private static readonly int Hero = Shader.PropertyToID("_SkillHero");
    [SerializeField] private Transform _player;

    [SerializeField] private Sprite[] _art;
    [SerializeField] private Material _body, _halo, _ion, _fracture; // 본체, 후광, 전기 발광, 균열용 공유 재질
    [SerializeField] private SpriteRenderer _stormShade; // 카메라를 따라가며 HUD 아래 전장만 어둡게 하는 면
    [SerializeField, Range(0f, 0.4f)] private float _stormOpacity = 0.3f; // 시전 중 최대 음영 불투명도
    [SerializeField, Range(1f, 1.8f)] private float _stormGlow = 1.3f; // 낙뢰 줄기와 착탄 발광 배율
    private float _stormEnd; // 전투 시간 기준으로 음영이 사라질 시각(초)
    [SerializeField] private ParticleSystem _sparks;
    [SerializeField] private Light2D[] _lights;
    [Header("Impact Local Volumes")]
    [SerializeField, Range(0f, 1f)] private float _flashWeight = .32f; // 조명 한 개가 후처리에 기여하는 최대 비율이다.
    [SerializeField] private VolumeProfile _slashProfile; // 화염 참격 중앙 불꽃
    [SerializeField] private VolumeProfile _emberProfile; // 번지는 불씨의 연쇄 폭발
    [SerializeField] private VolumeProfile _bubbleProfile; // 비눗방울 파열
    [SerializeField] private VolumeProfile _stormProfile; // 낙뢰 착탄
    [SerializeField] private VolumeProfile _heatProfile; // 화염 장판의 열기 파동
    [SerializeField] private VolumeProfile _trapProfile; // 마력의 함정 폭발
    [SerializeField] private VolumeProfile _splashProfile; // 물방울 적중
    [SerializeField] private VolumeProfile _shieldProfile; // 보호막 생성
    [SerializeField] private VolumeProfile _breakProfile; // 보호막 파괴
    private Volume[] _flashVolumes; // 조명과 같은 순서로 보관해 동시 타격도 각각 감쇠한다.
    [Header("일반 공격과 경험치 구슬")]
    [SerializeField] private LocalPulse _attackPulse; // 일반 탄환의 적중 위치에서만 재생한다.
    [SerializeField] private LocalPulse _pickupPulse; // 실제 경험치 획득 연출과 동시에 재생한다.

    // 자주 겹치는 두 효과는 스킬 조명을 밀어내지 않도록 각각 전용 볼륨 하나를 재사용한다.
    [System.Serializable]
    private sealed class LocalPulse
    {
        [SerializeField] private Volume _volume; // 씬에 배치한 프로필과 영역을 사용하는 로컬 볼륨
        [SerializeField, Range(0f, 1f)] private float _peak; // 시작 순간에 적용할 최대 비중
        [SerializeField, Min(.01f)] private float _duration; // 전투 시간을 기준으로 감쇠하는 초
        private float _end; // 마지막 재생이 끝나는 게임 시각

        // position은 가장 최근에 이펙트가 발생한 전장 좌표다.
        public void Play(Vector2 position)
        {
            _volume.transform.position = position;
            _end = Time.time + _duration;
            _volume.weight = _peak;
        }

        // 연속 발생 시 비중을 누적하지 않고 마지막 발생 시각부터 다시 감쇠한다.
        public void Tick()
        {
            if (_end <= 0f)
                return;

            float remaining = Mathf.Clamp01((_end - Time.time) / _duration); // 남은 수명의 비율
            _volume.weight = _peak * remaining * remaining;
            if (remaining <= 0f)
                _end = 0f;
        }

        // 씬 이탈이나 연출 중단 시에는 남은 시간을 취소한다.
        public void Stop()
        {
            _end = 0f;
            if (_volume)
                _volume.weight = 0f;
        }
    }

    // position은 스킬 탄환을 제외한 일반 공격의 충돌 지점이다.
    public void BasicHit(Vector2 position) => _attackPulse.Play(position);

    // position은 흡수가 완료된 구슬의 마지막 위치다.
    public void CollectOrb(Vector2 position) => _pickupPulse.Play(position);

    [Header("Effect Pool")]
    [SerializeField, Range(32, 240)] private int _capacity = 128;
    [SerializeField, Range(0f, 1f)] private float _density = 1f;

    private static readonly Color Fire = new(1f, .34f, .045f);
    private static readonly Color Water = new(.18f, .78f, 1f);
    private static readonly Color Volt = new(.48f, .52f, 1f);
    private static readonly Color Wind = new(.24f, 1f, .68f);
    private static readonly Color Gold = new(1f, .66f, .21f);
    private static readonly Color Magic = new(.76f, .28f, 1f);
    private readonly Dictionary<string, Sprite> _sprites = new();
    private readonly List<Layer> _pool = new();
    private readonly Sprite[] _burst = new Sprite[8], _flame = new Sprite[8], _funnel = new Sprite[8];
    private float[] _lightEnds;
    private int _lightIndex;
    private Layer _shield, _cracks;
    private float _absorption;
    private Camera _sky; // 낙뢰 시작 높이와 음영 범위를 결정할 전투 카메라
    private enum Priority { Decoration, Glow, Hit, Essential }
    private readonly Dictionary<string, float> _until = new();
    private MaterialPropertyBlock _properties;
    private static readonly int Detail = Shader.PropertyToID("_Detail");
    private static readonly int Dimming = Shader.PropertyToID("_SkillDimming");
    private float _brightness = 1f;
    private int _boltIndex;

    // 같은 스킬의 여러 발사체는 한 종류로 계산한다.
    private void Active(string id, float seconds)
    {
        _until.TryGetValue(id, out float previous);
        _until[id] = Mathf.Max(previous, Time.time + seconds);
    }

    private void UpdateBrightness()
    {
        int count = 0;
        foreach (float end in _until.Values)
            if (end > Time.time) count++;
        float target = count <= 2 ? 1f : count <= 4 ? .85f : count <= 7 ? .7f : .58f;
        _brightness = Mathf.MoveTowards(_brightness, target, Time.deltaTime * (target < _brightness ? 8f : 2f));
        Shader.SetGlobalFloat(Dimming, 1f - _brightness);
    }

    // 공유 머터리얼을 복제하지 않고 스프라이트별 연출 종류와 시작 시간을 전달한다.
    private void Style(SpriteRenderer image, int kind, float value = 0f, float rank = 1f)
    {
        _properties.Clear();
        _properties.SetVector(Detail, new Vector4(kind, value, Time.time, rank));
        image.SetPropertyBlock(_properties);
    }

    private void Accent(Vector2 pos, float radius, Color color, int level)
    {
        if (level >= 2) Sparks(pos, color, level * 2);
        if (level >= 3) Draw("magic", pos, radius*1.9f, .29f, .53f, .55f, tint:color, priority:Priority.Glow);
        if (level >= 4) Draw("pop", pos, radius*2.3f, .39f, .72f, .44f, spin:130, tint:color);
        if (level >= 5) Draw("IonBurst", pos, radius*2.55f, .32f, .37f, .6f, spin:-96, material:_ion, tint:color);
    }

    private class Layer
    {
        public SpriteRenderer Image;
        public Sprite[] Frames;
        public Transform Anchor;
        public bool Attached;
        public Priority Importance;
        public float Start, Life, Spin, Growth, Angle, Alpha, NextDrop;
        public Vector2 Size, Origin, Drift;
    }

    // 스프라이트와 타격 조명의 로컬 볼륨을 한 번씩 찾아 재사용한다.
    private void Awake()
    {
        _properties = new MaterialPropertyBlock();
        foreach (Sprite sprite in _art)
            _sprites.Add(sprite.name, sprite);
        for (int i = 0; i < 8; i++)
        {
            _burst[i] = _sprites["burst" + i];
            _flame[i] = _sprites["firearea" + i];
            _funnel[i] = _sprites["tornado" + i];
        }
        _lightEnds = new float[_lights.Length];

        // 같은 오브젝트의 3D 트리거와 볼륨이 조명의 위치와 크기를 그대로 따른다.
        _flashVolumes = new Volume[_lights.Length];
        for (int i = 0; i < _lights.Length; i++) // i는 공유 조명의 슬롯 번호다.
        {
            if (!_lights[i].TryGetComponent(out Volume volume) || volume.isGlobal ||
                !_lights[i].TryGetComponent<BoxCollider>(out _))
            {
                Debug.LogError("Impact Light의 Local Volume과 BoxCollider를 확인하세요.", _lights[i]);
                continue;
            }

            _flashVolumes[i] = volume;
            volume.weight = 0f;
        }
    }

    private void OnEnable() => Current = this;

    // 장면 전환이나 연출 중단 시 카메라에 남을 수 있는 음영도 함께 해제한다.
    private void OnDisable()
    {
        _attackPulse.Stop();
        _pickupPulse.Stop();
        _stormEnd = 0f;
        _sky = null;
        if (_stormShade != null)
        {
            _stormShade.enabled = false;
        }

        if (Current == this) Current = null;
        Shader.SetGlobalVector(Hero, Vector4.zero);
        Shader.SetGlobalFloat(Dimming, 0f);
        _until.Clear();
        _shield = _cracks = null;
        foreach (Layer layer in _pool)
            if (layer.Image) layer.Image.enabled = false;
        foreach (Light2D lamp in _lights)
            if (lamp) lamp.enabled = false;
        // 조명과 별개로 렌더러에 등록된 볼륨도 즉시 정지한다.
        foreach (Volume volume in _flashVolumes) // volume은 비활성화할 조명 슬롯의 후처리다.
            if (volume) volume.weight = 0f;
        if (_sparks) _sparks.Clear();
    }

    // 풀이 가득 차면 요청보다 중요도가 낮고 오래된 연출부터 교체한다.
    private Layer Draw(string key, Vector2 pos, float size, float life, float opacity = 1f,
        float growth = 0f, float angle = 0f, float spin = 0f, int order = 18,
        Material material = null, Color? tint = null, Transform anchor = null,
        Sprite[] frames = null, float height = 0f, Priority priority = Priority.Decoration, int style = 0, float value = 0f)
    {
        if (anchor || key.StartsWith("slash", System.StringComparison.Ordinal))
            priority = Priority.Essential;
        else if (material == _halo || material == _ion)
            priority = Priority.Glow;

        Layer layer = null;
        Layer victim = null;
        foreach (Layer item in _pool)
        {
            if (item.Image.enabled)
            {
                if (_pool.Count >= _capacity && (int)item.Importance < (int)priority &&
                    (victim == null || (int)item.Importance < (int)victim.Importance ||
                     (item.Importance == victim.Importance && item.Start < victim.Start)))
                    victim = item;
                continue;
            }
            layer = item;
            break;
        }
        layer ??= victim;
        if (layer == null)
        {
            if (_pool.Count >= _capacity) return null;
            var image = new GameObject("Skill layer").AddComponent<SpriteRenderer>();
            image.transform.SetParent(transform, false);
            layer = new Layer { Image = image };
            _pool.Add(layer);
        }
        layer.Importance = priority;
        layer.Origin = pos;
        layer.Drift = Vector2.zero;
        layer.Start = Time.time;
        layer.NextDrop = .04f;
        layer.Life = life;
        layer.Alpha = opacity;
        layer.Spin = spin;
        layer.Growth = growth;
        layer.Angle = angle;
        layer.Size = new Vector2(size, height > 0f ? height : size);
        layer.Anchor = anchor;
        layer.Attached = anchor != null;
        layer.Frames = frames;
        var sr = layer.Image;
        sr.sharedMaterial = material ? material : _body;
        // 연속 낙뢰에서 길게 늘인 줄기와 원형 감전 무늬가 섞이지 않도록 순서를 분리한다.
        sr.sortingOrder = key == "stroke" ? 27 : order;
        sr.sprite = _sprites[key];
        // 줄기에는 value를 발광 배율로 전달한다. 연쇄 번개는 기본 배율을 유지한다.
        if (key == "stroke") Style(sr, 2, ++_boltIndex * 13.71f, Mathf.Max(1f, value));
        else if (key == "water" && style == 0) Style(sr, 4);
        else if (style != 0) Style(sr, style, value);
        else sr.SetPropertyBlock(null);
        Color color = tint ?? Color.white;
        color.a = opacity;
        sr.color = color;
        sr.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, angle));
        sr.transform.localScale = (Vector3)(layer.Size * (1f-growth)) + Vector3.forward;
        sr.enabled = true;
        return layer;
    }

    // shot을 같은 프레임에 다시 발사해도 이전 물방울 효과가 따라가지 않게 한다.
    internal void DetachShot(Transform shot)
    {
        foreach (Layer layer in _pool) // 풀에서 발사체를 따라가는 효과
        {
            if (layer.Attached && layer.Anchor == shot)
            {
                layer.Image.enabled = false;
                layer.Anchor = null;
                layer.Attached = false;
            }
        }
    }

    // 전투 시간에 맞춰 화면 음영과 개별 효과의 밝기, 위치, 수명을 갱신한다.
    private void LateUpdate()
    {
        // 전투가 멈추면 두 볼륨도 현재 밝기를 유지한다.
        _attackPulse.Tick();
        _pickupPulse.Tick();
        UpdateBrightness();
        UpdateStormShade();
        // 여러 타격이 겹쳐도 마법사 주변만 투명해지도록 셰이더에 위치를 전달한다.
        if (_player)
        {
            Vector3 pos = _player.position;
            Shader.SetGlobalVector(Hero, new Vector4(pos.x, pos.y + .16f, 0f, .84f));
        }
        for (int i = 0; i < _lights.Length; i++)
        {
            if (!_lights[i].enabled) continue;
            // t는 섬광의 남은 수명 비율이다. fade는 중첩 보정까지 반영한 밝기다.
            float t = Mathf.Clamp01((_lightEnds[i] - Time.time) / .22f);
            float fade = t * t * _brightness;
            _lights[i].intensity = .72f * fade;
            if (_flashVolumes[i])
                _flashVolumes[i].weight = _flashWeight * fade;
            if (t <= 0f) _lights[i].enabled = false;
        }

        for (int index = _pool.Count - 1; index >= 0; index--)
        {
            Layer layer = _pool[index];
            SpriteRenderer sr = layer.Image;
            if (!sr.enabled) continue;
            float age = Time.time - layer.Start;
            float t = age / Mathf.Max(.001f, layer.Life);
            if (t >= 1f || (layer.Attached && (!layer.Anchor || !layer.Anchor.gameObject.activeInHierarchy)))
            {
                sr.enabled = false;
                if (layer.Frames == _flame && layer.Life-age <= .05f)
                    Smoke(sr.transform.position,layer.Size.x / 2.3f);
                if (layer == _shield) _shield = null;
                if (layer == _cracks) _cracks = null;
                continue;
            }
            if (layer.Attached) sr.transform.position = layer.Anchor.position;
            else if (layer.Drift != Vector2.zero)
                sr.transform.position = layer.Origin + layer.Drift * (t*(2f-t)) + Vector2.down * (.39f*t*t);
            if (sr.sprite == _sprites["water"] && age >= layer.NextDrop)
            {
                layer.NextDrop = age + .04f;
                Draw("splash", sr.transform.position, .34f, .18f, .7f, .38f, order: 14);
            }
            if (layer.Frames != null)
                sr.sprite = layer.Frames[layer.Frames == _burst ? (int)(t*8) : (int)(age*15)%8];
            float fade = 1f - t;
            float scale = 1f - layer.Growth * fade * fade * fade;
            sr.transform.localScale = (Vector3)(layer.Size * scale) + Vector3.forward;
            sr.transform.rotation = Quaternion.Euler(0,0,layer.Angle + age * layer.Spin);
            Color color = sr.color;
            color.a = layer.Alpha * (layer.Life > 1f
                ? Mathf.Min(1f, fade*layer.Life*4f) * (.88f+.12f*Mathf.Cos(age*6f))
                : 1f - t*t);
            sr.color = color;
        }
    }

    // 파티클의 방향은 게임의 Random 상태를 소비하지 않는다.
    private void Sparks(Vector2 pos, Color color, int count, float speed = 3f)
    {
        int n = Mathf.RoundToInt(count * _density);
        for (int i = 0; i < n; i++)
        {
            float a = i * 2.4f + Time.time;
            _sparks.Emit(new ParticleSystem.EmitParams
            {
                position = pos, velocity = new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * speed * (.55f + i%5*.17f),
                startColor = Color.Lerp(color, Color.white, i%3*.2f),
                startLifetime = .17f + .043f*(i%6), startSize = .055f + .023f*(i%5),
                rotation = a * Mathf.Rad2Deg
            }, 1);
        }
    }

    // pos는 착탄점, color는 색상, size는 월드 크기, count는 불꽃 수, glow는 후광과 전기 발광 배율이다.
    // profile은 이번 섬광에만 사용할 후처리 설정이다. 효과가 바뀌면 같은 슬롯에 다시 지정한다.
    private void Flash(Vector2 pos, Color color, float size, int count, VolumeProfile profile, float glow = 1f)
    {
        // 낙뢰의 순간 발광만 키우고 다른 스킬과 공유하는 조명은 기존 밝기를 유지한다.
        Draw("dust",pos,size*1.55f,.27f,.55f * glow,.32f,order:13,material:_halo,tint:color);
        Draw("IonBurst",pos,size,.21f,.52f * glow,.52f,spin:50f,material:_ion,tint:color);
        Sparks(pos,color,count);
        if (_lights.Length == 0) return;
        // 가장 오래된 슬롯부터 재사용하고 프로필 원본의 값은 변경하지 않는다.
        int i = _lightIndex++ % _lights.Length; // 이번 섬광이 사용할 슬롯 번호
        Light2D lamp = _lights[i]; // 착탄 위치에 표시할 조명
        if (_flashVolumes[i])
        {
            _flashVolumes[i].sharedProfile = profile;
            _flashVolumes[i].weight = _flashWeight * _brightness;
        }
        lamp.transform.position = pos;
        lamp.color = color;
        lamp.transform.localScale = Vector3.one * Mathf.Clamp(size * .43f, .6f, 1.6f);
        _lightEnds[i] = Time.time+.22f;
        lamp.enabled = true;
    }

    public void Impact(Vector2 pos, Element element)
    {
        Color color = element switch
        {
            Element.Fire => Fire, Element.Water => Water, Element.Lightning => Volt,
            Element.Wind => Wind, Element.Earth => Gold, _ => Magic
        };
        Draw("IonBurst",pos,1.3f,.15f,.75f,.45f,material:_ion,tint:color);
        Sparks(pos,color,5);
    }
}
