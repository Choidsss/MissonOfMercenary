using UnityEngine;

namespace MIssionOfMercenary
{
    public class CameraShakeWhenExit : MonoBehaviour
    {
        [SerializeField] float _delay;
        [SerializeField] Camera _mainCamera;
        [SerializeField] CameraShakerEditor _shakeEditor;


        //이 스크립트는 컨테이너 연출 이후, 기지에서 탈출할 때 사용하는 스크립트
        //계속해서 뛸때 코루틴으로 기지 여기저기서 폭발 연출을 줄 예정.(이거만 하면 연출도 끝)
        //폭발이 일어날 때마다 플레이어의 메인카메라 흔들기.
        //기지 밖에 다이어로그포인트에 닿으면 이후에는, 흔들리지 않게, 그리고 암전되면서 엔딩


        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
        
        }

        // Update is called once per frame
        void Update()
        {
        
        }
    }
}
