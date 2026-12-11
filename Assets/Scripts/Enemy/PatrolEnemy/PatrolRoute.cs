using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    // 추가: 씬 오브젝트 참조 대신 순찰 지점의 월드 좌표를 에셋에 저장.
    [CreateAssetMenu(fileName = "PatrolRoute", menuName = "Enemy/Patrol Route")]
    public class PatrolRoute : ScriptableObject
    {
        [SerializeField] private List<Vector3> _points = new List<Vector3>();

        public IReadOnlyList<Vector3> Points => _points;
    }
}
