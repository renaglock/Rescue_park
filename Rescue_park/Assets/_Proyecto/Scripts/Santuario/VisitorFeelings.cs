using System;

namespace RescueRanch.Sanctuary
{
    /// Por qué un visitante está contento o molesto. Las burbujas cuentan lo mismo que el recuento del día: la parte de molestos es la
    /// que le falta a la satisfacción, y lo que piden es lo que más faltó.
    public static class VisitorFeelings
    {
        /// patience: el lugar del visitante entre 0 y 1; los que quedan sobre la satisfacción se molestan. target: lo que está mirando.
        /// sadAnimals: si hay animales tristes o enfermos a la vista.
        public static VisitorFeeling Of(float patience, DaySummary today, bool sadAnimals, ItemDefinition target)
        {
            if (today == null) throw new ArgumentNullException(nameof(today));
            if (patience < today.Satisfaction) return Likes(target);
            return today.MissingNeed switch
            {
                VisitorNeed.Litter => VisitorFeeling.MissesBins,
                VisitorNeed.Rest => VisitorFeeling.MissesSeats,
                VisitorNeed.Toilet => VisitorFeeling.MissesToilet,
                VisitorNeed.Food => VisitorFeeling.MissesFood,
                // La satisfacción nunca llega al 100 %: si no falta nada, no se inventa un reclamo.
                _ => sadAnimals ? VisitorFeeling.MissesHappyAnimals : Likes(target)
            };
        }

        private static VisitorFeeling Likes(ItemDefinition target) =>
            target?.Id switch
            {
                ParkServices.BenchItem or ParkServices.PicnicTableItem or ParkServices.GazeboItem => VisitorFeeling.LikesSeats,
                ParkServices.FoodStallItem => VisitorFeeling.LikesFood,
                ParkServices.ToiletItem => VisitorFeeling.LikesToilet,
                ParkServices.ShopItem => VisitorFeeling.LikesShop,
                ParkServices.ViewpointItem => VisitorFeeling.LikesView,
                _ => VisitorFeeling.LikesAnimals
            };
    }
}
