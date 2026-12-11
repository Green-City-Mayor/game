using Buildings;
using UnityEngine;

namespace CityProject
{
    public class CityProjectInstanceFactory
    {
        public static CityProjectInstance Create(CityProjectSO project)
        {
            if(project is PolicyProjectSO policyProjectSO)
            {
                return new PolicyProjectInstance(policyProjectSO);
            }
            return new CityProjectInstance(project);
        }
    }
}