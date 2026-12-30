using HarmonyLib;
using JetBrains.Annotations;
using Jewelcrafting;

namespace ComfortTweaks.gems
{
    public static class Overexertion
    {
        [PublicAPI]
        public struct Config
        {
            [AdditivePower] public float DamageIncrease;
            [AdditivePower] public float Penalty;
        }

        [HarmonyPatch(typeof(Character), nameof(Character.Damage))]
        [UsedImplicitly]
        private class AddOverexertionDamage
        {
            [UsedImplicitly]
            private static bool Prepare() => OtherMods.Jewelcrafting;

            [UsedImplicitly]
            private static void Prefix(HitData hit)
            {
                if (!API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
                if (hit.GetAttacker() is Player attacker && attacker.GetEffectPower<Config>("Overexertion") is var config)
                {
                    // Without the gem there is nothing to do: this runs for every hit a player lands.
                    if (config.DamageIncrease == 0f && config.Penalty == 0f) return;
                    hit.ApplyModifier(1+config.DamageIncrease / 100f);
                    if (attacker.m_seman.GetStatusEffect(ComfortTweaks.restedHash)?.GetRemaningTime() >= attacker.m_seman.GetStatusEffect(ComfortTweaks.restedHash)?.GetRemaningTime()*(config.Penalty/100f))
                    {
                        attacker.m_seman.GetStatusEffect(ComfortTweaks.restedHash).m_ttl -= attacker.m_seman.GetStatusEffect(ComfortTweaks.restedHash).GetRemaningTime() * (config.Penalty/100f);
                    }
                    else
                        attacker.ApplyDamage(new HitData
                            {
                                m_damage = new HitData.DamageTypes
                                {
                                    m_damage = attacker.GetMaxHealth() * (config.Penalty / 100),
                                },
                                m_point = attacker.GetCenterPoint(),
                            },
                            true,
                            true);
                }
            }
        }
    }
}
