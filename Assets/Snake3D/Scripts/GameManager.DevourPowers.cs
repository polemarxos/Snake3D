using UnityEngine;

namespace Snake3D
{
    /// <summary>
    /// Devour power-ups: each phone spawns its own, only for its own player, near the snake and scaled to its size.
    /// Magnet = grab food from further away, Shield = can't be swallowed (and no tail bites) for 10 s,
    /// Double = twice the growth, Ghost = glide through big things and snakes, Golden = instant growth.
    /// </summary>
    public partial class GameManager
    {
        bool devRelax;
        float devPowerT, devShieldT;
        static readonly FoodKind[] DevPowerKinds = { FoodKind.Magnet, FoodKind.Shield, FoodKind.Double, FoodKind.Ghost, FoodKind.Golden };

        void DevPowersReset()
        {
            world.ClearFood();
            devPowerT = Random.Range(8f, 14f);
            devShieldT = 0f;
        }

        void DevPowersTick(float dt)
        {
            if (snake == null) return;
            float sz = Mathf.Max(StartSize, snake.size);
            for (int i = world.foods.Count - 1; i >= 0; i--)
            {
                var f = world.foods[i];
                f.scale = sz; // grows with you
                f.pos.y = (World.IsPower(f.kind) ? 0.65f : 0.45f) * sz;
                if (snake.alive && (MathX.XZ(f.pos) - snake.HeadXZ).magnitude < 0.9f * sz + HeadR(snake)) TakeDevPower(f);
            }
            if (devShieldT > 0f) { devShieldT -= dt; if (devShieldT <= 0f) snake.shield = false; }
            if (!snake.alive) return;
            devPowerT -= dt;
            if (devPowerT <= 0f)
            {
                devPowerT = Random.Range(12f, 20f);
                if (world.foods.Count < 2) SpawnDevPower(sz);
            }
        }

        void SpawnDevPower(float sz)
        {
            float a = snake.heading + Random.Range(-1.1f, 1.1f);
            float d = Random.Range(6f, 14f) * sz + 0.5f;
            Vector2 p = snake.HeadXZ + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * d;
            if (p.magnitude > World.R - 3f * sz - 1f) p = p.normalized * (World.R - 3f * sz - 1f);
            var kind = DevPowerKinds[Random.Range(0, DevPowerKinds.Length)];
            var f = world.SpawnFoodAt(kind, world.NewFoodId(), p, clock, Color.white, sz);
            f.life = 18f;
        }

        void TakeDevPower(Food f)
        {
            var s = snake;
            Vector3 at = f.pos;
            world.RemoveFood(f);
            string txt = "";
            switch (f.kind)
            {
                case FoodKind.Magnet: s.magnetT = 10f; txt = "MAGNET!"; break;
                case FoodKind.Shield: s.shield = true; devShieldT = 10f; txt = "SHIELD!"; break;
                case FoodKind.Double: s.doubleT = 10f; txt = "DOUBLE GROWTH!"; break;
                case FoodKind.Ghost: s.ghostT = 6f; txt = "GHOST!"; break;
                case FoodKind.Golden: GrowBy(s, s.size * 0.8f); txt = "GOLDEN SNACK!"; break;
            }
            world.Burst(at, Skins.H("FFFFFF"), 12, 3f * s.size, 0.1f * s.size);
            AddPopup(at, txt, Skins.H("80D8FF"), 1.2f);
            Sfx.I.Play("fly", 0.7f, 0.8f);
            if (!devRelax) Stats.Add(Stats.Powers);
        }
    }
}
