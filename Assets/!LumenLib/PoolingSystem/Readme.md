PoolingSystem 사용법

pool할 프리팹 세팅
1. Create/Lib/Pooling/PoolingObject Data를 선택해 SO를 생성
2. root가 PoolingObject를 상속받은 프리팹을 인스펙터에 넣기
3. PoolingObject를 상속받은 스크립트에서는 Init을 구현 (비워도 가능)

PoolManager 세팅
1. Hierarchy 창에 빈 오브젝트 생성 후 PoolManager 추가
2. PoolManager에 Collect All Pool Data 또는 인스펙터에 하나 하나 추가

Push 및 Pop 방법
- pool에 다시 넣기 : PoolingObject 내에 있는 ReturnToPool() 메서드를 사용
- pool에서 꺼내오기 : ServiceLocator.Get<PoolManager>.Pop(Id, position, rotation);을 사용한다. (roation은 없어도 사용 가능)
- 프리팹으로 꺼내오기 : PoolManager.Spawn(prefab, position, rotation);을 Instantiate 대신 사용한다. SO와 PoolManager 등록이 없어도 처음 꺼낼 때 풀이 만들어진다.
