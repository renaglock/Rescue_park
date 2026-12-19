using System;
using RescueRanch.Core;
using RescueRanch.Sanctuary;

namespace RescueRanch.Missions
{
    /// Los premios de una misión terminada: las monedas y las especies que se desbloquean. Los objetos de regalo los coloca
    /// quien maneja la escena, y los objetos desbloqueados se consultan con MissionSystem.IsUnlocked.
    public static class MissionRewards
    {
        public static void Apply(MissionData mission, Wallet wallet, LevelProgress progress)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (wallet == null) throw new ArgumentNullException(nameof(wallet));
            if (progress == null) throw new ArgumentNullException(nameof(progress));
            wallet.Add(mission.RewardCoins);
            foreach (var species in mission.UnlockSpecies) progress.UnlockSpecies(species);
        }
    }
}
