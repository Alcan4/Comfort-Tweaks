using JetBrains.Annotations;
using Jewelcrafting;

namespace ComfortTweaks.gems
{
    public static class Acceleration
    {
        [PublicAPI]
        public struct Config
        {
            [InverseMultiplicativePercentagePower] public float Power;
        }

        static Acceleration()
        {
            if (!API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
            AnimationSpeedManager.Add((character, speed) =>
            {
                if (character is not Player player || !player.InAttack() || player.m_currentAttack is null ||
                    Player.m_localPlayer is null || !player.m_seman.HaveStatusEffect(ComfortTweaks.restedHash))
                {
                    return speed;
                }

                return speed * (1 + Player.m_localPlayer.GetEffectPower<Config>("Acceleration").Power / 100f);
            });
        }
    }
}
