using System.Collections.Generic;
using UnityEngine;

namespace KongTian
{
    // The root stays in the XY physics plane. Only this child banks around the nose axis.
    public sealed class FighterModel : MonoBehaviour
    {
        private static readonly Dictionary<int, Mesh> Meshes = new Dictionary<int, Mesh>();
        private static Material _material;
        private MeshRenderer _renderer;
        private MeshFilter _filter;
        private MaterialPropertyBlock _properties;
        private float _bank;

        public static FighterModel Attach(SpriteRenderer sprite, GameConfig.EnemyType? enemy = null)
        {
            var model = sprite.GetComponentInChildren<FighterModel>(true);
            if (sprite.sprite != null)
            {
                if (model != null) model.gameObject.SetActive(false);
                return null;
            }
            if (_material == null)
            {
                var shader = Resources.Load<Shader>("FighterHull");
                if (shader == null || !shader.isSupported)
                {
                    sprite.sprite = enemy.HasValue ? ShapeFactory.Enemy : ShapeFactory.Player;
                    return null;
                }
                _material = new Material(shader) { name = "Fighter hulls" };
            }
            if (model == null)
            {
                var child = new GameObject("Fighter 3D");
                child.transform.SetParent(sprite.transform, false);
                model = child.AddComponent<FighterModel>();
                model._renderer = child.AddComponent<MeshRenderer>();
                model._filter = child.AddComponent<MeshFilter>();
                model._properties = new MaterialPropertyBlock();
            }
            int key = enemy.HasValue ? (int)enemy.Value : -1;
            if (!Meshes.TryGetValue(key, out var mesh) || mesh == null)
                Meshes[key] = mesh = new Hull().Build(enemy);
            model.gameObject.SetActive(true);
            model._filter.sharedMesh = mesh;
            model._renderer.sharedMaterial = _material;
            model._renderer.sortingOrder = sprite.sortingOrder;
            model.transform.localPosition = Vector3.back * (enemy.HasValue ? .27f : 1f);
            model._renderer.SetPropertyBlock(null);
            model.ResetPose();
            return model;
        }

        public void ResetPose()
        {
            _bank = 0;
            transform.localRotation = Quaternion.identity;
            _renderer.enabled = true;
        }

        public void Fly(float lateral, bool visible)
        {
            _bank = Mathf.MoveTowards(_bank, -24f * lateral, 160f * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(0, _bank, 0);
            _renderer.enabled = visible;
        }

        public void Flash(Color tint, bool active)
        {
            tint.a = active ? .8f : 0;
            _properties.SetColor("_Flash", tint);
            _renderer.SetPropertyBlock(_properties);
        }

        // Each panel is a closed faceted solid. Local +Y is forward and -Z faces the camera.
        private sealed class Hull
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Color32> _colors = new List<Color32>();
            private readonly List<int> _indices = new List<int>();
            private readonly Color32 _steel = new Color32(53, 73, 109, 255);
            private readonly Color32 _white = new Color32(207, 232, 253, 255);

            private void Face(Vector3 a, Vector3 b, Vector3 c, Color32 color)
            {
                int i = _vertices.Count;
                _vertices.Add(a); _vertices.Add(b); _vertices.Add(c);
                _indices.Add(i); _indices.Add(i + 1); _indices.Add(i + 2);
                _colors.Add(color); _colors.Add(color); _colors.Add(color);
            }

            // Four corners in clockwise order, with a raised ridge and a shallow belly.
            private void Part(Color32 color, float z, float height, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
            {
                var corners = new[] { a, b, c, d };
                Vector3 center = (a + b + c + d) * .25f;
                Vector3 top = center + Vector3.back * (z + height);
                Vector3 bottom = center + Vector3.back * (z - .045f);
                bool flip = Vector3.Cross(b - a, c - a).z > 0;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = (Vector3)corners[i] + Vector3.back * z;
                    Vector3 q = (Vector3)corners[(i + 1) % 4] + Vector3.back * z;
                    if (flip) (p, q) = (q, p);
                    Face(p, q, top, color);
                    Face(q, p, bottom, _steel);
                }
            }

            public Mesh Build(GameConfig.EnemyType? type)
            {
                bool player = !type.HasValue;
                bool tank = type == GameConfig.EnemyType.Tank;
                bool gunner = type == GameConfig.EnemyType.Gunner;
                bool diver = type == GameConfig.EnemyType.Diver;
                Color32 paint = player ? new Color32(38,126,255,255) :
                    tank ? new Color32(153,177,202,255) : gunner ? new Color32(255,151,32,255) :
                    diver ? new Color32(206,69,255,255) : new Color32(245,47,68,255);
                Color32 glow = player ? new Color32(42,226,255,0) : new Color32(255,78,25,0);
                float span = tank ? .58f : diver ? .37f : .56f;
                float nose = player || diver ? .64f : tank ? .32f : .46f;
                float width = tank ? .31f : diver ? .13f : .18f;
                float tip = player ? -.33f : diver ? -.49f : gunner ? .07f : .35f;
                float engine = tank ? .33f : diver ? .115f : .19f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 P(float x, float y) => new Vector2(side * x, y);
                    Part(paint, 0, .085f, P(.05f,.25f), P(span,tip), P(span*.88f,tip-.12f), P(.06f,-.32f));
                    Part(player ? _white : paint, .035f, .095f, P(engine,.21f),
                        P(engine+.095f,-.13f), P(engine+.07f,-.41f), P(engine-.08f,-.41f));
                    Part(glow, .06f, .035f, P(engine-.062f,-.37f), P(engine+.062f,-.37f),
                        P(engine+.02f,-.56f), P(engine-.02f,-.56f));
                    if (gunner || tank)
                    {
                        float x = tank ? .39f : .32f;
                        float r = tank ? .14f : .063f;
                        Part(tank ? paint : _steel, .065f, .09f, P(x-r,.4f), P(x+r,.4f),
                            P(x+r,-.28f), P(x-r,-.28f));
                        Part(glow, .11f, .04f, P(x-r,.41f), P(x+r,.41f), P(x+r,.32f), P(x-r,.32f));
                    }
                    else
                    {
                        Part(player ? glow : _white, .04f, .05f, P(span*.55f,tip*.5f+.12f),
                            P(span,tip), P(span*.94f,tip-.075f), P(span*.58f,tip*.5f+.025f));
                    }
                }
                Part(player ? _white : paint, .055f, .145f, new Vector2(0,nose),
                    new Vector2(width,-.09f), new Vector2(0,-.46f), new Vector2(-width,-.09f));
                Part(_steel, .15f, .085f, new Vector2(0,.32f), new Vector2(.105f,.055f),
                    new Vector2(0,-.15f), new Vector2(-.105f,.055f));
                Part(glow, .205f, .04f, new Vector2(0,.27f), new Vector2(.066f,.06f),
                    new Vector2(0,-.04f), new Vector2(-.066f,.06f));
                var mesh = new Mesh { name = type?.ToString() ?? "Interceptor" };
                mesh.SetVertices(_vertices);
                mesh.SetColors(_colors);
                mesh.SetTriangles(_indices, 0);
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}
