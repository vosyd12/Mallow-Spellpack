using UnityEngine;
using UnityEngine.UI;

// 보스 위치 안내에 쓸 도트 왕관의 외형만 담당한다.
public sealed class BossCrownGraphic : MaskableGraphic
{
    // 도트 한 줄에서 같은 색이 이어지는 부분을 한 사각형으로 묶는다.
    private static readonly string[] Crown =
    {
        ".......##.......",
        "......#LL#......",
        "......#LG#......",
        ".##....##....##.",
        "#LL#..#LL#..#LL#",
        "#LG#..#LG#..#LG#",
        ".#LG##LGGG##LG#.",
        ".#LLGGGGGGGGLG#.",
        ".#LGGGGRRGGGGG#.",
        "..#GOGRRRRGOG#..",
        "..#OGGGRRGGGO#..",
        "..#OOOOOOOOOO#..",
        "..############..",
        "..#LLLLLLLLGG#..",
        "..#GGGGGGGGGO#..",
        "..############.."
    };

    // 별도 텍스처 없이 금색과 짙은 테두리로 왕관을 표시한다.
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float pixel = rect.width / Crown.Length;
        for (int row = 0; row < Crown.Length; row++)
        {
            string line = Crown[row];
            for (int x = 0; x < line.Length;)
            {
                char key = line[x];
                int left = x++;
                while (x < line.Length && line[x] == key)
                {
                    x++;
                }

                // 투명한 칸에는 정점을 만들지 않는다.
                if (key == '.')
                {
                    continue;
                }

                Color32 tint = key switch
                {
                    'L' => new Color32(255, 250, 183, 255),
                    'G' => new Color32(255, 203, 52, 255),
                    'O' => new Color32(222, 129, 26, 255),
                    'R' => new Color32(214, 49, 65, 255),
                    _ => new Color32(66, 35, 21, 255)
                };
                float x0 = rect.xMin + left * pixel;
                float x1 = rect.xMin + x * pixel;
                float y = rect.yMax - row * pixel;
                int index = mesh.currentVertCount;
                mesh.AddVert(new Vector3(x0, y), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x1, y), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x1, y - pixel), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x0, y - pixel), tint, Vector2.zero);
                mesh.AddTriangle(index, index + 1, index + 2);
                mesh.AddTriangle(index, index + 2, index + 3);
            }
        }
    }
}
