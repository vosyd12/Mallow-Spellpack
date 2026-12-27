using UnityEngine;

// 투사체의 이동과 충돌에 붙이는 연출을 관리한다.
public sealed partial class SkillVfx
{
    // 불씨가 from에서 to로 전이될 때 두 지점을 연결한다.
    public void Transfer(Vector2 from, Vector2 to)
    {
        // delta로 연결선의 길이와 회전 방향을 정한다.
        Vector2 delta = to - from;
        Draw("line",(from+to)*.5f,delta.magnitude,.13f,.88f,angle:Vector2.SignedAngle(Vector2.right,delta),
            tint:Fire,height:.86f);
    }

    // 위성이 적과 접촉한 위치 pos에 짧은 타격 무늬를 그린다.
    public void OrbitHit(Vector2 pos) => Draw("magic",pos,.93f,.21f,.86f,.72f,tint:Magic);

    // 중심 pos에서 radius에 비례해 파편을 흩뿌린다. rock이면 돌조각, 아니면 나뭇잎이다.
    // 돌조각과 나뭇잎은 짧은 포물선을 그리며 감속한다. 원본 스프라이트를 재사용한다.
    private void Scatter(Vector2 pos, float radius, bool rock)
    {
        // i는 파편의 각도와 크기, 회전 속도를 정하는 순번이다.
        for (int i=0; i<9; i++)
        {
            // a는 출발 각도(라디안), size는 조각 크기, part는 이동값을 적용할 효과다.
            float a = i*2.4f + Time.time;
            float size = .13f + (i%4)*.043f;
            var part = Draw(rock ? "boulder" : "water", pos, size, .37f + .055f*(i%4),
                .94f, -.22f, a*Mathf.Rad2Deg, i%2==0 ? 310f : -260f,
                tint:rock ? Gold : new Color(.48f,.95f,.23f),height:size*(rock ? .8f : .42f),style:9);
            if (part != null)
                part.Drift = new Vector2(Mathf.Cos(a),Mathf.Sin(a)) * radius*(.71f+i%3*.14f);
        }
    }

    // bullet의 발사 위치를 level로 강조하고 투사체를 따라가는 본체와 후광을 그린다.
    public void WaterShot(Transform bullet, int level)
    {
        Active("Waterball",.85f);
        Accent(bullet.position,.48f,Water,level);
        Draw("water",bullet.position,.51f,10f,.92f,anchor:bullet);
        Draw("dust",bullet.position,1.2f,10f,.65f,material:_halo,tint:Water,anchor:bullet);
    }

    // 스킬 id와 level에 맞춰 이동체 body의 경과 시간 age(초)에 따른 잔상을 그린다.
    public void Travel(string id, SpriteRenderer body, float age, int level)
    {
        Active(id,.24f);
        // pos는 현재 이동체 중심이다. 발사 직후에만 속성별 color로 강조한다.
        Vector2 pos = body.transform.position;
        if (age < .06f)
        {
            Color color = id switch
            {
                "WanderingTornado" => Wind, "RollingBoulder" => Gold,
                "SpreadingEmber" => Fire, "ArcaneOrbit" => Magic, _ => Water
            };
            Accent(pos,.58f,color,level);
        }
        // width는 잔상 크기에 사용할 가로 배율이다. 바위는 아래에서 실제 너비로 바꾼다.
        float width = body.transform.lossyScale.x;
        switch (id)
        {
            case "WanderingTornado":
                Style(body,5,age,level);
                body.sprite = _funnel[(int)(age*16)%8];
                Draw("dust",pos+Vector2.down*width*.36f,width,.29f,.4f,.55f,order:3,height:width*.32f);
                Sparks(pos,Wind,3,1.7f);
                break;
            case "RollingBoulder":
                // 기존 바위 표면의 명암을 복원하고 회전하는 본체에 적용한다.
                Style(body, 3, age, level);
                // width는 바위의 실제 월드 너비다. 고정 그림자 뒤에 흙먼지만 남긴다.
                width = body.sprite.bounds.size.x * body.transform.lossyScale.x;
                Draw("dust",pos+Vector2.down*width*.36f,width,.31f,.34f,.48f,order:-3,height:.32f*width);
                if (age < .06f) Scatter(pos,.82f,true);
                Sparks(pos+Vector2.down*width*.34f,Gold,2,1.6f);
                break;
            case "SpreadingEmber":
                Draw("ember",pos,width,.17f,.6f,angle:body.transform.eulerAngles.z,order:14);
                Sparks(pos,Fire,2,1.4f);
                break;
            case "ArcaneOrbit":
                Style(body,7,age,level);
                if (age < .06f) Draw("magic",pos,width*1.8f,.36f,1,.72f);
                break;
            case "FloatingBubble":
                body.transform.rotation = Quaternion.Euler(0,0,9*Mathf.Sin(age*6));
                Style(body,4,age,level);
                break;
        }
        // 4레벨부터는 종류별 잔상 위에 흰 불꽃을 추가한다.
        if (level >= 4) Sparks(pos,Color.white,1,1.2f);
    }
}
