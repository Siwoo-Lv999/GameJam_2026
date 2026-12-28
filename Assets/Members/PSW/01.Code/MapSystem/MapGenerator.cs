using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>시작할 때 맵을 만들고 플레이어를 지상에 세운다.</summary>
    [DefaultExecutionOrder(-100)]
    public class MapGenerator : MonoBehaviour
    {
        [SerializeField] private MapSettingsSO settings;
        [SerializeField] private bool useRandomSeed = true;
        [Tooltip("같은 숫자면 항상 같은 맵이 나온다")]
        [SerializeField] private int seed;

        [Header("Scene")]
        [SerializeField] private Tilemap tilemap;
        [SerializeField] private TileBase groundTile;
        [SerializeField] private Transform player;

        [Header("Prefab")]
        [SerializeField] private GameObject gatePrefab;
        [SerializeField] private GameObject restPrefab;
        [Tooltip("보스방 순서대로 쓴다. 보스방보다 적으면 처음부터 다시 쓴다")]
        [SerializeField] private GameObject[] bossPrefabs;
        [SerializeField] private GameObject finalBossPrefab;
        [SerializeField] private GameObject[] enemyPrefabs;

        /// <summary>플레이어가 지상의 구멍으로 떨어졌을 때 한 번</summary>
        public event Action OnGameStarted;
        /// <summary>보스를 잡을 때마다 남은 보스 수를 알린다 (최종 보스 제외)</summary>
        public event Action<int> OnBossCleared;
        public event Action OnGameCleared;

        public MapLayout Layout { get; private set; }
        public MapTerrain Terrain { get; private set; }
        public int Seed => seed;
        public bool IsStarted { get; private set; }
        public int BossesLeft { get; private set; }

        private System.Random _random;
        private BossRoom _finalRoom;

        private void Awake()
        {
            if (useRandomSeed)
                seed = Environment.TickCount;
            Generate();
        }

        private void Generate()
        {
            _random = new System.Random(seed);
            Layout = MapLayout.Create(settings, _random);
            Terrain = new MapTerrain(Layout, _random);

            Terrain.Paint(tilemap, groundTile);
            if (tilemap.TryGetComponent(out TilemapCollider2D tileCollider))
                tileCollider.ProcessTilemapChanges();
            if (tilemap.TryGetComponent(out CompositeCollider2D composite))
                composite.GenerateGeometry();

            CreateSurface();
            foreach (MapRoom room in Layout.Rooms)
                CreateContents(room);

            Debug.Log($"맵 생성 완료 (시드 {seed}, 방 {Layout.Rooms.Count}개)", this);
        }

        private void CreateSurface()
        {
            RectInt hole = Terrain.StartHole;
            RectInt sky = Terrain.SkyArea;
            int startX = hole.xMin - 14;
            player.position = new Vector3(startX, Terrain.GetSurfaceHeight(startX) + 1.5f, player.position.z);

            PlayerTrigger trigger = PlayerTrigger.Create("StartTrigger", transform,
                new Rect(hole.x, hole.y, hole.width, hole.height * 0.5f));
            trigger.OnEntered += StartGame;

            // 절벽을 타고 맵 밖으로 나가지 못하게 하늘을 막는다. 갈고리는 걸리지 않는 레이어다
            GameObject lid = new("SkyLid") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            lid.transform.SetParent(transform);
            lid.transform.position = new Vector3(sky.center.x, sky.yMax - 2f);
            lid.AddComponent<BoxCollider2D>().size = new Vector2(sky.width + 4f, 1f);
        }

        private void StartGame(GameObject _)
        {
            if (IsStarted) return;
            IsStarted = true;
            OnGameStarted?.Invoke();
        }

        private void CreateContents(MapRoom room)
        {
            Transform parent = new GameObject($"{room.Type} {room.Cells.position}").transform;
            parent.SetParent(transform);

            switch (room.Type)
            {
                case RoomType.Normal:
                    foreach (Vector2Int cell in room.Cells.allPositionsWithin)
                        SpawnEnemies(cell, parent);
                    break;
                case RoomType.Rest:
                    Instantiate(restPrefab, MapTerrain.GetCellFloor(room.Cells.position), Quaternion.identity, parent);
                    break;
                case RoomType.Boss:
                    GameObject prefab = bossPrefabs.Length > 0 ? bossPrefabs[BossesLeft % bossPrefabs.Length] : null;
                    BossesLeft++;
                    CreateBossRoom(room, parent, prefab, false).OnCleared += HandleBossCleared;
                    break;
                case RoomType.FinalBoss:
                    _finalRoom = CreateBossRoom(room, parent, finalBossPrefab, true);
                    _finalRoom.OnCleared += () => OnGameCleared?.Invoke();
                    break;
            }
        }

        private BossRoom CreateBossRoom(MapRoom room, Transform parent, GameObject bossPrefab, bool isLocked)
        {
            // 보스방의 통로는 하나뿐이다
            Rect door = MapTerrain.GetDoor(room.Links[0]);
            GameObject gate = Instantiate(gatePrefab, door.center, Quaternion.identity, parent);
            gate.transform.localScale = new Vector3(1f, door.height, 1f);

            BossRoom bossRoom = parent.gameObject.AddComponent<BossRoom>();
            bossRoom.Setup(bossPrefab, gate, MapTerrain.GetInside(room), isLocked);
            return bossRoom;
        }

        private void HandleBossCleared()
        {
            BossesLeft--;
            if (BossesLeft == 0)
                _finalRoom.Unlock();
            OnBossCleared?.Invoke(BossesLeft);
        }

        private void SpawnEnemies(Vector2Int cell, Transform parent)
        {
            if (enemyPrefabs.Length == 0) return;

            int count = _random.Next(settings.enemiesPerCell.x, settings.enemiesPerCell.y + 1);
            for (int i = 0; i < count; i++)
            {
                GameObject prefab = enemyPrefabs[_random.Next(enemyPrefabs.Length)];
                if (!Terrain.TryPickFloor(cell, 2, out Vector2 floor)) continue;

                GameObject enemy = Instantiate(prefab, floor, Quaternion.identity, parent);
                // 발이 바닥에 닿게 올린다
                if (enemy.TryGetComponent(out BoxCollider2D box))
                {
                    float bottom = (box.offset.y - box.size.y * 0.5f) * enemy.transform.localScale.y;
                    enemy.transform.position = floor + Vector2.up * (0.05f - bottom);
                }
            }
        }

        private void OnDrawGizmos()
        {
            if (Layout == null) return;

            foreach (MapRoom room in Layout.Rooms)
            {
                Gizmos.color = room.Type switch
                {
                    RoomType.Entrance => Color.white,
                    RoomType.Rest => Color.green,
                    RoomType.Boss => Color.red,
                    RoomType.FinalBoss => Color.magenta,
                    _ => Color.gray
                };
                Rect inside = MapTerrain.GetInside(room);
                Gizmos.DrawWireCube(inside.center, inside.size);
            }
        }
    }
}
