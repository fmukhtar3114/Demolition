using System.Collections.Generic;
using UnityEngine;

namespace Demolition
{
    [CreateAssetMenu(menuName = "Demolition/Job Catalog", fileName = "JobCatalog")]
    public class JobCatalog : ScriptableObject
    {
        public List<JobData> jobs = new List<JobData>();
    }
}
