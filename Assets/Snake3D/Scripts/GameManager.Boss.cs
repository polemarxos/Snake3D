using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>
    /// Classic: sometimes a giant snake slithers in. It eats apples and avoids trees and rocks,
    /// but not your body – cut it off so it crashes into you for a big bonus. Touching its body ends your game.
    /// </summary>
    public partial class GameManager
    {
        Snake boss;
        float bossSpawnT = -1f, bossLife;
        static readonly Skin BossSkin = new Skin("Boss", 0, (i, t) => i % 3 == 0 ? Skins.H("2B2B2B") : (i % 3 == 1 ? Skins.H("B71C1C") : Skins.H("8E1414")));

        void ResetBoss(bool canAppear)
        {
            DestroyBoss();
            bossSpawnT = canAppear && Random.value < 0.4f ? Random.Range(40f, 75f) : -1f;
        }

        void DestroyBoss()
        {
            if (boss != null) Destroy(boss.gameObject);
            boss = null;
            if (snake != null) snake.rivals = null;
        }

        void SpawnBoss()
        {
            // enter from the edge farthest from the player, heading inward
            Vector2 me = snake.HeadXZ;
            Vector2 best = Vector2.zero; float bd = -1f;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2 / 16;
                Vector2 p = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (World.R - 6f);
                if (world.HitObstacle(p, 3f) >= 0) continue;
                float d = (p - me).magnitude;
                if (d > bd) { bd = d; best = p; }
            }
            float h = Mathf.Atan2(-best.x, -best.y);
            boss = new GameObject("Giant Snake").AddComponent<Snake>();
            boss.transform.SetParent(transform, false);
            boss.size = 1.9f;
            boss.Build(world, BossSkin, new Vector3(best.x, 0, best.y), h, 26);
            boss.id = "boss"; boss.displayName = "Giant Snake";
            boss.speed = 4.4f;
            boss.Dress(4, 0, 4);
            boss.protect = 2f;
            var list = new List<Snake> { snake };
            boss.rivals = list;
            snake.rivals = new List<Snake> { boss };
            bossLife = 60f;
            Note("A GIANT SNAKE APPEARED!  Make it crash into you", 3.5f);
            Sfx.I.Play("die", 0.6f, 0.55f);
            shakeT = 0.3f;
        }

        void TickBoss(float dt)
        {
            if (bossSpawnT > 0f && boss == null)
            {
                bossSpawnT -= dt;
                if (bossSpawnT <= 0f) SpawnBoss();
            }
            if (boss == null) return;
            if (!boss.alive)
            {
                if (!boss.PopStep(dt, clock, out _)) DestroyBoss();
                return;
            }
            bossLife -= dt;
            if (bossLife <= 0f)
            {
                world.Burst(boss.pos, Skins.H("B71C1C"), 20, 4f, 0.2f);
                Note("The giant snake slithered away", 2.5f);
                DestroyBoss();
                return;
            }
            BossSteer(boss);
            if (!boss.Step(dt)) { BossDefeated(); return; }
            // it eats apples too
            for (int i = world.foods.Count - 1; i >= 0; i--)
            {
                var f = world.foods[i];
                if (f.kind != FoodKind.Apple || (MathX.XZ(f.pos) - boss.HeadXZ).magnitude > 1.3f) continue;
                world.Burst(f.pos, Skins.H("E53935"), 8, 2.5f);
                boss.Bite();
                world.RemoveFood(f);
                world.SpawnFood(FoodKind.Apple, snake, clock);
                if (boss.Length < 60) boss.Grow(2);
            }
        }

        void BossDefeated()
        {
            bool byPlayer = boss.killedBy == snake.id;
            boss.ResetPop();
            int pts = 250 * (snake.doubleT > 0f ? 2 : 1);
            score += pts;
            Stats.Add(Stats.Bosses);
            Moment(100f, "GIANT DEFEATED!");
            AddPopup(boss.pos, "+" + pts + "  GIANT DEFEATED!", Skins.H("FFD54F"), 1.5f);
            world.Burst(boss.pos + Vector3.up, Skins.H("FFD54F"), 30, 5f, 0.18f);
            Sfx.I.Play("best", 0.8f);
            shakeT = 0.4f;
            // a feast where it fell
            for (int i = 0; i < boss.SegCount; i += 3)
            {
                Vector3 sp = boss.SegPos(i);
                Vector2 p = new Vector2(sp.x, sp.z);
                if (p.magnitude > World.R - 1.5f || world.HitObstacle(p, 0.4f) >= 0) continue;
                world.SpawnFoodAt(i % 9 == 0 ? FoodKind.Golden : FoodKind.Orb, world.NewFoodId(), p, clock, Skins.H("FF5252"));
            }
            _ = byPlayer;
            snake.rivals = null;
            RunProgress(true);
        }

        /// <summary>Goes for apples and steers around obstacles and its own body (not around yours).</summary>
        void BossSteer(Snake s)
        {
            Vector2 h = s.HeadXZ;
            Food best = null; float bd = 1e9f;
            foreach (var f in world.foods) { if (f.kind != FoodKind.Apple) continue; float d = (MathX.XZ(f.pos) - h).sqrMagnitude; if (d < bd) { bd = d; best = f; } }
            float desired = s.heading;
            if (best != null) { Vector2 to = MathX.XZ(best.pos) - h; desired = Mathf.Atan2(to.x, to.y); }
            float diff = Mathf.DeltaAngle(s.heading * Mathf.Rad2Deg, desired * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float steer = Mathf.Clamp(diff * 1.6f, -1f, 1f);
            if (BossClear(s, s.heading) < 99f || BossClear(s, s.heading + steer * 0.5f) < 99f)
            {
                float l = BossClear(s, s.heading - 0.8f), r = BossClear(s, s.heading + 0.8f);
                steer = r >= l ? 1f : -1f;
            }
            s.steer = Mathf.Lerp(s.steer, steer, 0.2f);
        }

        float BossClear(Snake s, float ang)
        {
            Vector2 h = s.HeadXZ;
            for (float d = 1.2f; d <= 6.5f; d += 0.7f)
            {
                Vector2 p = h + new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * d;
                if (world.Blocked(p, 0.9f * s.size) || s.NearBody(p, 0.9f * s.size, 6)) return d;
            }
            return 99f;
        }
    }
}
