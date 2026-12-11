using System.Collections.Generic;

namespace CityProject
{
    public interface ICityProjectInstance
    {
        CityProjectSO CityProjectSO { get; }
        float TimeActive { get; }

        void Cancel();
        void Complete();
        bool IsCompleted();
        void PayTurnCost();
        void Tick(float tickDelta);
        int TurnsRemaining(float progressModifier = 1);
        int TurnsRequired(float progressModifier = 1);
        float CompletionRate();
        IReadOnlyDictionary<ResourceType, float> Summary();
        float GetYield(ResourceType type);
    }
}