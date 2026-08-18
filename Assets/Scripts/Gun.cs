using System.Collections;
using UnityEngine;

// 총을 구현
public class Gun : MonoBehaviour {
    // 총의 상태를 표현하는 데 사용할 타입을 선언
    public enum State {
        Ready, // 발사 준비됨
        Empty, // 탄알집이 빔
        Reloading // 재장전 중
    }

    public State state { get; private set; } // 현재 총의 상태

    public Transform fireTransform; // 탄알이 발사될 위치

    public ParticleSystem muzzleFlashEffect; // 총구 화염 효과
    public ParticleSystem shellEjectEffect; // 탄피 배출 효과

    private LineRenderer bulletLineRenderer; // 탄알 궤적을 그리기 위한 렌더러

    private AudioSource gunAudioPlayer; // 총 소리 재생기

    public GunData gunData; // 총의 현재 데이터

    private float fireDistance = 50f; // 사정거리

    public int ammoRemain = 100; // 남은 전체 탄알
    public int magAmmo; // 현재 탄알집에 남아 있는 탄알

    private float lastFireTime; // 총을 마지막으로 발사한 시점

    private void Awake() {
        // 사용할 컴포넌트의 참조 가져오기
        bulletLineRenderer = GetComponent<LineRenderer>();
        gunAudioPlayer = GetComponent<AudioSource>();

        // 총알 경로에서 사용할 점을 2개로 변경
        bulletLineRenderer.positionCount = 2;
        // 라인 렌더러 비활성화
        bulletLineRenderer.enabled = false;

    }

    private void OnEnable() {
        // 총 상태 초기화

        // 탄알 초기화
        ammoRemain = gunData.startAmmoRemain;
        // 탄창 초기화
        magAmmo = gunData.magCapacity;
        
        // 발사 가능 상태로 초기화
        state = State.Ready;
        lastFireTime = 0;
        
    }

    // 발사 시도
    public void Fire() {
        // 발사 준비되고 발사 시간도 돌았음
        if(state == State.Ready && Time.time >= lastFireTime + gunData.timeBetFire)
        {
            Shot();
            lastFireTime = Time.time;
        }

    }

    // 실제 발사 처리
    private void Shot() {
        RaycastHit hit;
        Vector3 hitPosition = Vector3.zero;

        if(Physics.Raycast(fireTransform.position, fireTransform.forward, out hit, fireDistance))
        {   

            // idamageable는 데미지 주는게 가능한 오브젝트들을 표현한 인터페이스임
            // OnDamage도 인터페이스 내부 메서드
            IDamageable target = hit.collider.GetComponent<IDamageable>();

            if(target != null)
            {
                // 맞은 대상에게 줄 데미지, hitinfo에 있는 충돌 부분과 충돌 표면 법선 벡터
                target.OnDamage(gunData.damage, hit.point, hit.normal);
            }

            hitPosition = hit.point;

        } else
        {
            // 만일 데미지 주는게 불가능한 오브젝트면 사정거리만큼 간다
            hitPosition = fireTransform.position + fireDistance * fireTransform.forward;
        }

        // 타격 시 이펙트 출력
        StartCoroutine(ShotEffect(hitPosition));

        // 탄창 하나 줄이고 비었는지 확인
        if(--magAmmo <= 0 ) state = State.Empty;
    }

    // 발사 이펙트와 소리를 재생하고 탄알 궤적을 그림
    private IEnumerator ShotEffect(Vector3 hitPosition) {
        // 발사 이펙트 발생
        muzzleFlashEffect.Play();
        shellEjectEffect.Play();

        // 소리 재생
        gunAudioPlayer.PlayOneShot(gunData.shotClip);

        // 선 시작점은 총구의 위치
        bulletLineRenderer.SetPosition(0, fireTransform.position);
        // 선 끝점은 초점 위치
        bulletLineRenderer.SetPosition(1, hitPosition);

        // 라인 렌더러를 활성화하여 탄알 궤적을 그림
        bulletLineRenderer.enabled = true;

        // 0.03초 동안 잠시 처리를 대기
        yield return new WaitForSeconds(0.03f);

        // 라인 렌더러를 비활성화하여 탄알 궤적을 지움
        bulletLineRenderer.enabled = false;
    }

    // 재장전 시도
    public bool Reload() {
        // 이미 재장전 or 남은 탄알 x or 이미 탄창 다 차 있음
        if(state == State.Reloading || ammoRemain <= 0 || magAmmo >= gunData.magCapacity) return false;
        else
        {
            StartCoroutine(ReloadRoutine());
            return true;
        }
    }

    // 실제 재장전 처리를 진행
    private IEnumerator ReloadRoutine() {
        // 현재 상태를 재장전 중 상태로 전환
        state = State.Reloading;

        gunAudioPlayer.PlayOneShot(gunData.reloadClip);

        // 재장전 소요 시간 만큼 처리 쉬기
        yield return new WaitForSeconds(gunData.reloadTime);

        // 현재 탄창 남은거 고려해서 채우기
        int ammoToFill = gunData.magCapacity - magAmmo;
        // 잔탄이 부족해서 현재 탄창 다 못 채우면 남은 잔탄만 채우기
        if(ammoRemain < ammoToFill) ammoToFill = ammoRemain;

        // 총 잔탄에서는 빼고 현재 탄창에는 더하기
        magAmmo += ammoToFill;
        ammoRemain -= ammoToFill;

        // 총의 현재 상태를 발사 준비된 상태로 변경
        state = State.Ready;
    }
}