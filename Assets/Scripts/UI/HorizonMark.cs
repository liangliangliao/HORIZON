using UnityEngine;
using UnityEngine.UI;

namespace Horizon.UI
{
    public enum Mark { Star, Dawn, Sliders, Feather, Together, Moon, Fire, Arrow, Map, Echo, Compass, Help, Pen }

    // Small stroked icons use the same 32-unit drawing space on every aspect ratio.
    public sealed class HorizonMark : MaskableGraphic
    {
        public Mark Shape;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            float unit = Mathf.Min(r.width, r.height) / 32;
            Vector2 Point(float x, float y) => r.center + new Vector2(x - 16, 16 - y) * unit;
            void Stroke(Vector2 a, Vector2 b, float thickness = 1.5f)
            {
                Vector2 side = Vector2.Perpendicular(b - a).normalized * (unit * thickness / 2);
                int i = mesh.currentVertCount;
                mesh.AddVert(a + side, color, Vector2.zero); mesh.AddVert(b + side, color, Vector2.zero);
                mesh.AddVert(b - side, color, Vector2.zero); mesh.AddVert(a - side, color, Vector2.zero);
                mesh.AddTriangle(i, i + 1, i + 2); mesh.AddTriangle(i, i + 2, i + 3);
            }
            void Path(params float[] xy)
            {
                for (int i = 2; i < xy.Length; i += 2)
                    Stroke(Point(xy[i - 2], xy[i - 1]), Point(xy[i], xy[i + 1]));
            }
            void Arc(float x, float y, float radius, float start = 0, float end = 360)
            {
                Vector2 At(float a) => Point(x + radius * Mathf.Cos(a * Mathf.Deg2Rad), y + radius * Mathf.Sin(a * Mathf.Deg2Rad));
                for (int i = 0; i < 32; i++) Stroke(At(Mathf.Lerp(start, end, i / 32f)), At(Mathf.Lerp(start, end, (i + 1) / 32f)));
            }
            void Star(float x, float y, float size)
            {
                int n = mesh.currentVertCount;
                mesh.AddVert(Point(x, y), color, Vector2.zero);
                for (int j = 0; j <= 8; j++)
                {
                    float a = j * Mathf.PI / 4, length = j % 2 == 0 ? size : size * 0.31f;
                    mesh.AddVert(Point(x + Mathf.Cos(a) * length, y + Mathf.Sin(a) * length), color, Vector2.zero);
                    if (j > 0) mesh.AddTriangle(n, n + j, n + j + 1);
                }
            }
            switch (Shape)
            {
                case Mark.Star: Star(16,16,15); break;
                case Mark.Dawn:
                    Arc(16,21,8,180,360); Path(1,21,31,21); Path(7,25,25,25);
                    Path(16,4,16,9); Path(3,9,7,13); Path(29,9,25,13); break;
                case Mark.Sliders:
                    Path(3,8,8,8); Arc(11,8,3); Path(14,8,29,8);
                    Path(3,16,18,16); Arc(21,16,3); Path(24,16,29,16);
                    Path(3,24,8,24); Arc(11,24,3); Path(14,24,29,24); break;
                case Mark.Feather:
                    Path(3,29,23,9); Path(8,24,8,17,10,12,17,6,28,3,26,12,22,15,25,15,21,20,15,23,8,24);
                    Star(5,7,4); Star(25,25,3); break;
                case Mark.Together:
                    Arc(10,12,4.5f); Arc(22,16,4); Arc(10,27,8,180,330); Arc(22,28,7,180,360);
                    Star(21,5,4); break;
                case Mark.Moon:
                    Arc(16,16,12,14,257); Arc(25,7,12,77,194);
                    Star(22,9,5); Star(29,4,2.4f); break;
                case Mark.Fire:
                    Path(12,28,6,23,5,17,10,10,11,14,15,8,14,3,20,7,23,14,25,12,27,18,25,24,20,28);
                    Path(12,28,11,24,14,21,16,16,20,22,21,25,20,28,12,28); break;
                case Mark.Arrow: Path(11,6,21,16,11,26); break;
                case Mark.Map:
                    Path(3,7,12,4,21,8,29,5,29,25,21,28,12,24,3,27,3,7);
                    Path(12,4,12,24); Path(21,8,21,28); break;
                case Mark.Echo:
                    Arc(16,16,12,-56,56); Arc(16,16,12,124,236);
                    Arc(16,16,7,-60,60); Arc(16,16,7,120,240); Star(16,16,4.3f); break;
                case Mark.Compass: Arc(16,16,13); Path(23,8,18,18,9,24,14,14,23,8); break;
                case Mark.Help: Arc(16,16,13); Arc(16,12,4,180,450); Path(16,16,16,19); Star(16,23,2); break;
                case Mark.Pen: Path(5,27,7,20,23,4,28,9,12,25,5,27); Path(20,7,25,12); Path(16,27,29,27); break;
            }
        }
    }
}
