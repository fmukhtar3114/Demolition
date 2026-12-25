using System.Collections.Generic;
using UnityEngine;

namespace Demolition.View
{
    /// <summary>Cosmetic particles (dust, fire, sparks, glass shards, shock rings, glow). Never touches physics.</summary>
    public sealed class Fx
    {
        enum Kind { Dust, Fire, Spark, Shard, Ring, Glow }

        sealed class P
        {
            public Kind k; public SpriteRenderer sr; public Vector2 pos, vel; public float life, decay, size, rot, vrot; public Color col;
        }

        readonly Transform root;
        readonly List<P> live = new List<P>();
        readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();

        public Fx(Transform parent) { root = new GameObject("Fx").transform; root.SetParent(parent, false); }

        static float R(float a, float b) => Random.Range(a, b);

        SpriteRenderer Get(Sprite s, int order)
        {
            var sr = pool.Count > 0 ? pool.Pop() : new GameObject("p").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(root, false);
            sr.gameObject.SetActive(true);
            sr.sprite = s; sr.sortingOrder = order; sr.color = Color.white;
            sr.transform.localRotation = Quaternion.identity;
            return sr;
        }

        void Add(Kind k, Sprite s, int order, Vector2 pos, Vector2 vel, float decay, float size, Color col, float vrot = 0)
        {
            live.Add(new P { k = k, sr = Get(s, order), pos = pos, vel = vel, life = 1, decay = decay, size = size, col = col, rot = R(0, 360), vrot = vrot });
        }

        // all positions/velocities in design pixels (y down) and px per second

        public void Dust(Vector2 px, int n, float sz = 1f)
        {
            for (int i = 0; i < n; i++)
                Add(Kind.Dust, Art.Dust, 60, px + new Vector2(R(-40, 40), R(-20, 10)), new Vector2(R(-120, 120), R(-70, -5)), R(.25f, .45f), R(40, 80) * sz, Color.white);
        }

        /// <summary>A gas tank: a fireball on top of the normal blast.</summary>
        public void Fireball(Vector2 px)
        {
            Explosion(px);
            Add(Kind.Glow, Art.Glow, 70, px, Vector2.zero, .8f, 640, Color.white);
            for (int i = 0; i < 22; i++) { float a = R(0, 6.28f), s = R(80, 420); Add(Kind.Fire, Art.Fire, 73, px, new Vector2(Mathf.Cos(a) * s, Mathf.Sin(a) * s - 140), R(.9f, 1.6f), R(50, 105), Color.white); }
        }

        public void Explosion(Vector2 px)
        {
            Add(Kind.Glow, Art.Glow, 70, px, Vector2.zero, 1.3f, 420, Color.white);
            Add(Kind.Ring, Art.RingSprite, 65, px, Vector2.zero, 2.2f, 10, new Color(1, .94f, .82f));
            for (int i = 0; i < 16; i++) { float a = R(0, 6.28f), s = R(60, 300); Add(Kind.Fire, Art.Fire, 72, px, new Vector2(Mathf.Cos(a) * s, Mathf.Sin(a) * s - 80), R(1.4f, 2.2f), R(30, 70), Color.white); }
            for (int i = 0; i < 22; i++) { float a = R(0, 6.28f), s = R(300, 800); Add(Kind.Spark, Art.White, 74, px, new Vector2(Mathf.Cos(a) * s, Mathf.Sin(a) * s - 200), R(1, 1.8f), 3, Materials.Hex(0xffd27a)); }
            Dust(px, 10, 1.6f);
        }

        /// <summary>A glass leg bursting: bright shards in all directions.</summary>
        public void GlassBurst(Vector2 px, float h)
        {
            for (int i = 0; i < 16; i++)
                live.Add(new P { k = Kind.Shard, sr = Get(Art.Shard, 46), pos = px + new Vector2(R(-10, 10), R(-h / 2, h / 2)), vel = new Vector2(R(-260, 260), R(-320, 40)), life = R(1.8f, 3), decay = 1,
                    size = R(6, 14), col = i % 2 == 0 ? Materials.Hex(0xe2fbff) : Materials.Hex(0x8fdcf2), rot = R(0, 360), vrot = R(-12, 12) * Mathf.Rad2Deg });
        }

        public void Shards(FacadeSpec f)
        {
            int n = Mathf.Max(4, (int)(f.w / 9));
            for (int i = 0; i < n; i++)
            {
                Color c = f.mat == MaterialKind.Concrete ? new[] { Materials.Hex(0xbfe6ff), Materials.Hex(0x8fd0ff), Materials.Hex(0xe8f7ff) }[Random.Range(0, 3)]
                    : f.mat == MaterialKind.Brick ? new[] { Materials.Hex(0xc9643f), Materials.Hex(0xa64b2c) }[Random.Range(0, 2)]
                    : new[] { Materials.Hex(0xc98c51), Materials.Hex(0xa86c38) }[Random.Range(0, 2)];
                var p = new P { k = Kind.Shard, sr = Get(Art.Shard, 45), pos = new Vector2(f.x + R(0, f.w), f.y + R(10, f.h - 10)), vel = new Vector2(R(-160, 160), R(-260, 20)), life = R(2.5f, 4), decay = 1, size = R(5, 12), col = c, rot = R(0, 360), vrot = R(-12, 12) * Mathf.Rad2Deg };
                live.Add(p);
            }
            Dust(new Vector2(f.x + f.w / 2, f.y + f.h / 2), 2, .8f);
        }

        public void Update(float dt)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                float a = 1;
                switch (p.k)
                {
                    case Kind.Dust:
                        p.pos += p.vel * dt; p.vel *= Mathf.Pow(.97f, dt * 60); p.life -= dt * p.decay; p.size += 28 * dt; a = Mathf.Max(0, p.life) * .8f; break;
                    case Kind.Fire:
                        p.pos += p.vel * dt; p.vel *= Mathf.Pow(.92f, dt * 60); p.vel.y -= 60 * dt; p.life -= dt * p.decay; a = Mathf.Max(0, p.life); break;
                    case Kind.Spark:
                        p.vel.y += 900 * dt; p.pos += p.vel * dt; p.life -= dt * p.decay; a = Mathf.Max(0, p.life); break;
                    case Kind.Shard:
                        p.vel.y += 1400 * dt; p.pos += p.vel * dt; p.rot += p.vrot * dt; p.life -= dt;
                        if (p.pos.y > SimWorld.GY - 2) { p.pos.y = SimWorld.GY - 2; p.vel.y *= -.3f; p.vel.x *= .6f; p.vrot *= .5f; }
                        a = Mathf.Min(1, p.life); break;
                    case Kind.Ring:
                        p.size += 900 * dt; p.life -= dt * p.decay; a = Mathf.Max(0, p.life); break;
                    case Kind.Glow:
                        p.life -= dt * p.decay; a = Mathf.Max(0, p.life); break;
                }
                if (p.life <= 0) { p.sr.gameObject.SetActive(false); pool.Push(p.sr); live.RemoveAt(i); continue; }
                var t = p.sr.transform;
                t.localPosition = SimWorld.ToWorld(p.pos.x, p.pos.y);
                var c = p.col; c.a *= a; p.sr.color = c;
                switch (p.k)
                {
                    case Kind.Spark:
                        {
                            float len = p.vel.magnitude * .03f;
                            t.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-p.vel.y, p.vel.x) * Mathf.Rad2Deg);
                            t.localScale = new Vector3(Mathf.Max(3, len) / 4f, 3 / 4f, 1);
                            break;
                        }
                    case Kind.Fire:
                        { float s = p.size * (1.4f - p.life * .4f) * 2 / 128f; t.localScale = new Vector3(s, s, 1); break; }
                    case Kind.Ring:
                        { float s = p.size * 2 / 116f; t.localScale = new Vector3(s, s, 1); break; }
                    case Kind.Shard:
                        { float s = p.size / 16f; t.localScale = new Vector3(s, s, 1); t.localRotation = Quaternion.Euler(0, 0, -p.rot); break; }
                    default:
                        { float s = p.size * 2 / 128f; t.localScale = new Vector3(s, s, 1); break; }
                }
            }
        }

        public void Clear()
        {
            foreach (var p in live) { p.sr.gameObject.SetActive(false); pool.Push(p.sr); }
            live.Clear();
        }
    }
}
