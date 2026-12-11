using AYellowpaper.SerializedCollections;
using System.Collections.Generic;

namespace CityProject
{
    public interface ICityProject
    {
        string Name { get; }
        string Description { get; }
        int TurnsRequired { get; }
        int Cost { get; }
        IReadOnlyDictionary<ResourceType, int> Yields { get; }
        IReadOnlyList<CityProjectSO> Unlocks { get; }
    }
}
