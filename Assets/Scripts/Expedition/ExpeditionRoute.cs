using System;
using System.Collections.Generic;

public enum TravelCost
{
    None,
    Standard,
    Risky
}

public sealed class RouteOption
{
    internal RouteOption(int destinationStage, EncounterDefinition encounter, TravelCost travel)
    {
        DestinationStage = destinationStage;
        Definition = encounter;
        Cost = travel;
    }

    public int DestinationStage { get; }
    public EncounterDefinition Definition { get; }
    public TravelCost Cost { get; }
}

public sealed class RouteStage
{
    internal RouteStage(int index, params RouteOption[] options)
    {
        Index = index;
        Options = Array.AsReadOnly(options);
    }

    public int Index { get; }
    public IReadOnlyList<RouteOption> Options { get; }
}

public sealed class ExpeditionRoute
{
    internal ExpeditionRoute(int seed, int generatorVersion, RouteStage[] stages)
    {
        Seed = seed;
        GeneratorVersion = generatorVersion;
        Stages = Array.AsReadOnly(stages);
    }

    public int Seed { get; }
    public int GeneratorVersion { get; }
    public IReadOnlyList<RouteStage> Stages { get; }
}
