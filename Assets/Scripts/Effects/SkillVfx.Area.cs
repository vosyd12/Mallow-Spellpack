using UnityEngine;

// 범위 공격, 장판과 함정의 연출을 모은다.
public sealed partial class SkillVfx
{
    // id와 level로 효과를 고른다. pos와 radius는 월드 중심과 반경이다.
    // heading과 angle은 참격 방향과 각도(도), chain은 연쇄 폭발 깊이다.
    public void Area(string id, int level, Vector2 pos, float radius, float heading, float angle, int chain)
    {
        // diameter는 원형 효과의 외곽 여백을 포함한 지름이다.
        float diameter = radius * 2.16f;
        Active(id, .45f);
        switch (id)
        {
            case "FlameSlash":
                // key로 참격 각도에 맞는 그림을 고르고 두 겹의 잔상을 그린다.
                string key = "slash" + Mathf.Clamp(Mathf.RoundToInt((angle-70)/20),0,4);
                Draw(key,pos,2.07f*radius,.29f,.9f,.06f,heading,style:1,value:angle);
                Draw(key,pos,1.97f*radius,.37f,.34f,.18f,heading-8,30,16,tint:Fire,style:1,value:angle);
                // i는 부채꼴 가장자리의 9개 위치다. 중앙에는 섬광, 끝에는 단계 장식을 더한다.
                for (int i = -4; i <= 4; i++)
                {
                    // a는 라디안 각도, edge는 해당 각도의 월드 위치다.
                    float a = (heading + angle*i/8) * Mathf.Deg2Rad;
                    Vector2 edge = pos + new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius*.94f;
                    if (i == 4) Accent(edge,.95f,Fire,level);
                    if (i == 0) Flash(edge,Fire,2f,8+level,_slashProfile);
                    else Sparks(edge,Gold,2+level,1.8f);
                }
                break;
            case "SpreadingEmber":
                Draw("burst0",pos,diameter,.43f,frames:_burst,priority:Priority.Hit);
                Accent(pos,radius,Fire,level);
                Draw("firepulse",pos,diameter,.33f,.9f,.82f);
                Flash(pos,Fire,diameter*(.7f+.1f*Mathf.Min(chain,4)),12+level*2,_emberProfile);
                break;
            case "FloatingBubble":
                Draw("bubble",pos,radius,.12f,.8f,.63f,style:4,priority:Priority.Hit);
                Draw("pop",pos,diameter*1.24f,.36f,1,.72f,spin:80,priority:Priority.Hit);
                Accent(pos,radius,Water,level);
                Draw("wind",pos,diameter,.24f,.86f,.6f);
                Flash(pos,Water,diameter,12+level*2,_bubbleProfile);
                break;
            case "LightningStorm":
                // length는 착탄점부터 화면 상단까지 줄기가 이어질 월드 길이다.
                float length = _sky ? Mathf.Max(1f,_sky.transform.position.y + _sky.orthographicSize - pos.y) : 10f;
                Draw("stroke",pos+Vector2.up*length*.5f,5f,.23f,height:length,priority:Priority.Essential,value:_stormGlow);
                // 번개 줄기와 착탄 섬광만 남기고 타격 범위 안의 선과 회전 무늬는 생략한다.
                DrawStormCircle(pos, radius, .42f, new Color(.15f, .58f, 1f));
                Flash(pos,Volt,diameter,12+level,_stormProfile,_stormGlow);
                break;
        }
    }

    // 화염이 사라지는 위치 pos에 반경 radius에 맞춰 연기와 불티를 남긴다.
    public void Smoke(Vector2 pos, float radius)
    {
        Draw("dust",pos,radius*2.15f,.85f,.65f,order:0,tint:new Color(.22f,.12f,.09f));
        Draw("dust",pos,radius*1.85f,.48f,.42f,.46f,spin:38,order:2,tint:Color.gray);
        Sparks(pos,Fire,7,1.6f);
    }

    // area를 따라가는 반경 radius의 불길을 life초 동안 표시하고 level 장식을 붙인다.
    public void Flame(Transform area, float radius, float life, int level)
    {
        Active("FireArea",life);
        Accent(area.position,radius,Fire,level);
        Draw("firearea0",area.position,radius*2.3f,life,.36f,spin:26,order:1,anchor:area,frames:_flame);
    }

    // 장판 중심 pos에 반경 radius의 열기와 불씨를 표시한다.
    public void Heat(Vector2 pos, float radius)
    {
        Draw("firepulse",pos,radius*2.14f,.32f,.9f,.44f,priority:Priority.Hit);
        Flash(pos,Fire,radius*1.6f,9,_heatProfile);
        // i는 중앙 기준 왼쪽, 중앙, 오른쪽 불씨의 순서다.
        for (int i=-1; i<=1; i++)
            Draw("ember",pos+new Vector2(i*radius*.48f,.22f),1.3f,.36f,.74f,.26f,90+i*9);
    }

    // trap에 반경 radius의 문양을 life초 동안 유지하고 level 장식을 붙인다.
    public void Trap(Transform trap, float radius, float life, int level)
    {
        Active("PureTrail",life);
        Accent(trap.position,radius,Magic,level);
        Draw("pop",trap.position,radius*2.7f,life,.81f,spin:-62,order:4,tint:Magic,anchor:trap);
        Draw("mark",trap.position,radius*2.35f,life,.6f,order:2,anchor:trap);
        Draw("magic",trap.position,radius*2.3f,life,.9f,spin:90,order:3,anchor:trap);
    }

    // 중심 pos에 폭발 반경 radius에 맞는 마력과 섬광을 표시한다.
    public void Detonate(Vector2 pos, float radius)
    {
        Draw("magic",pos,radius*2.2f,.36f,1,.86f,priority:Priority.Hit);
        Draw("dust",pos+Vector2.up*radius,radius,.34f,.9f,.4f,material:_halo,tint:Magic,height:radius*3.4f);
        Flash(pos,Magic,2*radius,24,_trapProfile);
    }


    // 회오리가 끝난 위치 pos에서 나뭇잎을 날린다.
    public void Disperse(Vector2 pos)
    {
        Scatter(pos,1.1f,false);
        Draw("wind",pos,1.65f,.3f,.74f,.8f);
    }

    // pos에서 반경 radius만큼 퍼지는 바람에 level별 섬광을 더한다.
    public void Gust(Vector2 pos, float radius, int level)
    {
        Active("WindPulse",.5f);
        Accent(pos,radius,Wind,level);
        Draw("wind",pos,radius*2.34f,.36f,1,.86f,priority:Priority.Essential);
        Scatter(pos,radius,false);
        Draw("wind",pos,radius*2f,.5f,.72f,.93f);
        Sparks(pos,Wind,20+3*level,radius*3);
        Draw("dust",pos,radius*2,.35f,.22f,.9f,material:_halo,tint:Wind);
    }

    // 물방울이 닿은 pos에 웅덩이 반경 radius에 맞춰 물보라를 그린다.
    public void Splash(Vector2 pos, float radius)
    {
        Draw("splash",pos,2.5f*radius,.35f,1,.78f,spin:45,priority:Priority.Hit);
        Draw("puddle",pos,2.14f*radius,.65f,.55f,.67f,order:2);
        Flash(pos,Water,1.6f*radius,16,_splashProfile);
    }
}
