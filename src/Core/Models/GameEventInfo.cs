namespace RealmBuilders.Core.Models;

public static class GameEventInfo
{
    public static string GetName(GameEventType type) => type switch
    {
        GameEventType.RoyalProcession => "Royal Procession",
        GameEventType.DragonAwakens => "Dragon Awakens",
        GameEventType.Festival => "Festival",
        GameEventType.FairyCircleComplete => "Fairy Circle Complete",
        GameEventType.WatchtowerNetwork => "Watchtower Network",
        GameEventType.PortalConvergence => "Portal Convergence",
        GameEventType.CrystalResonance => "Crystal Resonance",
        GameEventType.HermitsPeak => "Hermit's Peak",
        _ => type.ToString()
    };

    public static string GetDescription(GameEventType type) => type switch
    {
        GameEventType.RoyalProcession =>
            "A grand road network with villages along it has attracted royalty! All villages along the road gain +3 points.",
        GameEventType.DragonAwakens =>
            "The Dragon's Lair is fully surrounded! The dragon awakens, scoring +8 but turning the weakest neighbor to ruins.",
        GameEventType.Festival =>
            "A village surrounded by diverse terrain hosts a grand festival! The village scores triple and neighbors gain +2.",
        GameEventType.FairyCircleComplete =>
            "Six different tile types surround the Fairy Ring, completing the circle! Score is tripled and neighbors gain +1.",
        GameEventType.WatchtowerNetwork =>
            "Two watchtowers have established a line of sight! Both gain +5 and permanently ignore fog.",
        GameEventType.PortalConvergence =>
            "Three portals form a convergence! All portals rescore, seeing through each other's connections.",
        GameEventType.CrystalResonance =>
            "A Crystal Cave resonates with powerful neighbors! It absorbs the score of all adjacent tiles.",
        GameEventType.HermitsPeak =>
            "A mountain has stood alone for many turns, becoming legendary. It now scores 7 points permanently.",
        _ => ""
    };

    public static string GetWeatherName(WeatherType type) => type switch
    {
        WeatherType.ClearSkies => "Clear Skies",
        WeatherType.Rain => "Rain",
        WeatherType.Fog => "Fog",
        WeatherType.Storm => "Storm",
        WeatherType.EnchantedWind => "Enchanted Wind",
        _ => type.ToString()
    };

    public static string GetWeatherEffect(WeatherType type) => type switch
    {
        WeatherType.ClearSkies => "No modifiers",
        WeatherType.Rain => "River +1/tile, Forest -1. Consecutive rain floods long rivers!",
        WeatherType.Fog => "Watchtower range capped at 2. Portal/Fairy Ring range reduced.",
        WeatherType.Storm => "Mountain +2, Dragon's Lair +2. Road range limited.",
        WeatherType.EnchantedWind => "Unlockable tiles +1. Crystal Cave sees further.",
        _ => ""
    };
}
