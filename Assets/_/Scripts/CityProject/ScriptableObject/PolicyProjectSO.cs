using UnityEngine;
using CityProject;

namespace Buildings
{
    [CreateAssetMenu(fileName = "New Policy", menuName = "CityProjectSO/Policy")]
    public class PolicyProjectSO : CityProjectSO
    {
        [Header("Policy")]
        [SerializeField] BuildingProjectSO buildingProject;
        public BuildingProjectSO BuildingProject => buildingProject;
        public void SetBuildingProject(BuildingProjectSO buildingProject) => this.buildingProject = buildingProject;
    }
}
//Expand this to make more building tiles
public enum BuildingType
{
    EmptyPlot = 0,
    Residential = 1,
    Commerical = 2,
    Government = 3,
    Education = 4,
    BusStation = 5,
    Garden = 6,
    GrassPark = 7,
    NuclearPlant = 8,
    ParkingLot = 9,
    SolarPlant = 10,
    Staduim = 11,
    Subway = 12,
    ThemePark = 13,
    WindPlant = 14,
}
public enum HappinessType { Resident = 0, Business = 1 }



