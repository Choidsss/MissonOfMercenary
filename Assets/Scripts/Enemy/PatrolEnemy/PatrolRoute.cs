using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    [CreateAssetMenu(fileName = "PatrolRoute", menuName = "Enemy/Patrol Route")]
    public class PatrolRoute : ScriptableObject
    {
        [SerializeField] private List<Vector3> _points = new List<Vector3>();

        public IReadOnlyList<Vector3> Points => _points;
    }
}
