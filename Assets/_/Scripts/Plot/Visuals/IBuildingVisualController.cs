using Buildings;
using CityEventSystem;

public interface IBuildingVisualController
{
    void ApplyUpgrade(PolicyProjectSO upgrade);
    void ClearDamage();
    void Downgrade(PolicyProjectSO upgrade);
    void SetDamage(BuildingDamageType type);
}