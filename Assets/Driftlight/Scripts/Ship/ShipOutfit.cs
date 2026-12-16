using UnityEngine;

namespace Driftlight
{
    public static class ShipOutfit
    {
        public static Color ColorFor(GameState.Paint color) => color == GameState.Paint.Solar ? new Color(1f, .38f, .09f) :
            color == GameState.Paint.Orchid ? new Color(.9f, .36f, 1f) : Hud.Accent;

        public static void Paint(Transform model, GameState.Paint finish)
        {
            var block = new MaterialPropertyBlock();
            Color color = ColorFor(finish);
            foreach (var part in model.GetComponentsInChildren<MeshRenderer>())
            {
                bool stripe = part.name.EndsWith("Stripe") || part.name == "Dorsal Fin";
                if (!stripe && !part.name.EndsWith("Wing") && part.name != "Fuselage") continue;
                block.SetColor("_BaseColor", stripe ? color : Color.Lerp(Color.white, color, 0.36f));
                block.SetColor("_EmissionColor", stripe ? color * 0.55f : Color.black);
                part.SetPropertyBlock(block);
            }
        }

        public static void Install(ShipController ship)
        {
            var run = GameState.Current;
            var hp = ship.GetComponent<Health>();
            if (run.frame == GameState.Frame.Kestrel)
            {
                ship.yawRate *= 1.25f;
                ship.pitchRate *= 1.25f;
                ship.strafeSpeed *= 1.35f;
                hp.maxHull -= 20f;
            }
            else if (run.frame == GameState.Frame.Atlas)
            {
                hp.maxHull += 55f;
                ship.cruiseSpeed *= 0.82f;
                ship.boostSpeed *= 0.82f;
            }
            hp.maxShield += 40 * GameState.Rank(GameState.Upgrade.Shields);
            hp.Restore();
            var blaster = ship.GetComponent<Blaster>();
            blaster.fireRate *= 1f + .35f * GameState.Rank(GameState.Upgrade.Blasters);
            blaster.aimAssistDegrees = run.mode == GameState.Mode.Explorer ? 8f : run.mode == GameState.Mode.Veteran ? 3f : 5f;
            float boost = 1f + .30f * GameState.Rank(GameState.Upgrade.Boost);
            ship.boostSpeed *= boost;
            ship.boostRecharge *= boost;
            ship.GetComponent<EngineGlow>().glowColor = ColorFor(run.paint) * 3.4f;
            Paint(ship.visual, run.paint);
            Debug.Log($"[RUN] {run.frame} / {run.mode} / {run.paint}   hull={hp.maxHull} shields={hp.maxShield} fire={blaster.fireRate}");
        }
    }
}
