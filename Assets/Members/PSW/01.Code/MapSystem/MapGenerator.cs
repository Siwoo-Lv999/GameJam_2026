using System;
using System.Collections.Generic;
using System.Linq;
using _LumenLib.PoolingSystem.Runtime;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.Modules;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>방 하나가 차지하는 월드 범위</summary>
    [Serializable]
    public struct MapArea
    {
        public RoomType type;
        /// <summary>몇 번째 구역인지</summary>
        public int zone;
        public Rect inside;
    }

    /// <summary>
    /// 인스펙터의 맵 생성 버튼으로 맵을 만들어 씬에 저장한다.
    /// 플레이할 때는 씬의 맵, 저장 파일의 맵 순서로 찾아 쓰고 둘 다 없을 때만 새로 만든다.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class MapGenerator : MonoBehaviour
    {
        /// <summary>같은 시드에서 다른 맵이 나오게 생성 코드나 설정을 바꾸면 올린다. 예전 저장은 버려진다.</summary>
        public const int Version = 3;

        [SerializeField] private MapSettingsSO settings;
        [Tooltip("첫 구역에 입구와 최종 보스방이 있고, 나머지 구역에는 보스방이 하나씩 있다")]
        [SerializeField] private MapZone[] zones;

        [Header("Scene")]
        [SerializeField] private Tilemap tilemap;
        [Tooltip("지상 타일만 겹쳐 그린다. 충돌은 없다")]
        [SerializeField] private Tilemap surfaceTilemap;
        [SerializeField] private TileBase groundTile;
        [SerializeField] private MapDecorator decorator;
        [SerializeField] private MapSaveManager saveManager;
        [SerializeField] private Transform player;

        [Header("Prefab")]
        [SerializeField] private GameObject gatePrefab;
        [SerializeField] private GameObject restPrefab;
        [Tooltip("막다른 곁길 끝에 놓는다. 비우면 놓지 않는다")]
        [SerializeField] private SporePod podPrefab;
        [Tooltip("구역마다 방 하나와 지상에 놓는다. 비우면 놓지 않는다")]
        [SerializeField] private QuantumPortal portalPrefab;
        [SerializeField] private Color surfacePortalColor = new(0.8f, 0.95f, 1f);

        // 만들어진 맵. 버튼을 누르면 채워지고 씬에 저장된다
        [SerializeField, HideInInspector] private Transform map;
        [SerializeField, HideInInspector] private PlayerTrigger startTrigger;
        [SerializeField, HideInInspector] private List<BossRoom> bossRooms = new();
        [SerializeField, HideInInspector] private BossRoom finalRoom;
        [SerializeField, HideInInspector] private OrbAltar altar;
        [SerializeField, HideInInspector] private List<BossSeal> seals = new();
        [SerializeField, HideInInspector] private List<QuantumPortal> portals = new();
        [SerializeField, HideInInspector] private List<MapArea> areas = new();

        /// <summary>플레이어가 지상의 구멍으로 떨어졌을 때 한 번</summary>
        public event Action OnGameStarted;
        /// <summary>보스를 잡을 때마다 남은 보스 수를 알린다 (최종 보스 제외)</summary>
        public event Action<int> OnBossCleared;
        public event Action OnGameCleared;
        /// <summary>방에 처음 들어갔을 때 그 방의 Areas 번호를 알린다</summary>
        public event Action<int> OnExplored;

        public bool HasMap => map != null;
        public IReadOnlyList<MapArea> Areas => areas;
        /// <summary>한 번이라도 들어간 방의 Areas 번호</summary>
        public IReadOnlyList<int> ExploredAreas => _save.exploredAreas;
        public IReadOnlyList<MapZone> Zones => zones;
        /// <summary>마지막으로 죽어서 그림자가 남아 있는 자리. 그림자를 잡았거나 죽은 적이 없으면 null</summary>
        public Vector2? DeathPosition => _save.hasShadow ? _save.shadowPosition : null;
        /// <summary>구역마다 하나씩 있는 양자 포탈. 맨 뒤는 지상의 포탈이다.</summary>
        public IReadOnlyList<QuantumPortal> Portals => portals;
        /// <summary>충돌을 맡는 바탕 타일맵. 모든 구역의 땅이 들어 있다.</summary>
        public Tilemap Ground => tilemap;
        public Transform Player => player;
        /// <summary>지하 휴식 지점에서 이어 하면 처음부터 true다. 이때 OnGameStarted는 불리지 않는다.</summary>
        public bool IsStarted { get; private set; }
        /// <summary>최종 보스까지 잡은 저장인지. 불러온 저장이면 Start에서 이미 정해져 있다.</summary>
        public bool IsGameCleared => _save != null && _save.isFinalBossCleared;
        public int BossesLeft { get; private set; }
        /// <summary>지금까지 잡은 보스 수 (최종 보스 제외)</summary>
        public int BossesCleared => bossRooms.Count - BossesLeft;

        private MapLayout _layout;
        private MapTerrain _terrain;
        private MapSaveData _save;
        // 봉인 목표와 그에 딸린 물건이 놓인 자리. 포탈과 포자 주머니가 피한다
        private readonly List<Vector2> _sealSpots = new();
        private RestPoint[] _restPoints;
        private EnemySpawner _enemySpawner;

        private void Awake()
        {
            LoadOrGenerate();
            PlaceEnemies();
            RestoreProgress();
            UpdateHealthScale();
            foreach (BossRoom room in bossRooms.Append(finalRoom))
                room.IntroPrefab = settings.bossIntroPrefab;

            startTrigger.OnEntered += StartGame;
            finalRoom.OnCleared += HandleGameCleared;
            altar.OnActivated += finalRoom.Lock;
            altar.OnSummoned += finalRoom.Summon;
            foreach (BossRoom room in bossRooms)
                room.OnCleared += HandleBossCleared;
            foreach (BossSeal seal in seals)
                seal.OnProgress += HandleSealProgress;
            foreach (QuantumPortal portal in portals)
                portal.OnVisited += HandlePortalVisited;
            for (int i = 0; i < _restPoints.Length; i++)
            {
                int index = i;
                _restPoints[i].OnRested += () => HandleRested(index);
            }
        }

        private void Update()
        {
            if (!TryExplore(player.position, out int area)) return;
            saveManager.Save(_save);
            OnExplored?.Invoke(area);
        }

        /// <summary>position이 있는 방을 들른 것으로 친다. 방이 아니거나 이미 들렀으면 false</summary>
        private bool TryExplore(Vector2 position, out int area)
        {
            area = areas.FindIndex(other => other.inside.Contains(position));
            if (area < 0 || _save.exploredAreas.Contains(area)) return false;
            _save.exploredAreas.Add(area);
            return true;
        }

        private void LoadOrGenerate()
        {
            bool isLoaded = saveManager.TryLoad(out _save);

            if (HasMap)
            {
                // 다른 맵에서 한 진행은 이 맵에 맞지 않는다
                if (!isLoaded || _save.version != Version || !_save.seeds.SequenceEqual(zones.Select(zone => zone.seed)))
                    _save = CreateSave();
            }
            else if (isLoaded && _save.version == Version && _save.seeds.Count == zones.Length)
            {
                for (int i = 0; i < zones.Length; i++)
                    zones[i].seed = _save.seeds[i];
                Build();
            }
            else
            {
                Generate();
            }
        }

        private void RestoreProgress()
        {
            BossesLeft = bossRooms.Count;
            RestoreAltar();
            RestoreShop();
            foreach (int index in _save.clearedBosses)
            {
                if (index < 0 || index >= bossRooms.Count || bossRooms[index].IsCleared) continue;
                bossRooms[index].RestoreCleared();
                BossesLeft--;
                if (!_save.isFinalBossCleared) altar.RestoreOrb(index);
            }

            foreach (BossSeal seal in seals)
                seal.Restore(_save.brokenSeals.Where(broken => broken.zone == seal.Zone).Select(broken => broken.index).ToList());

            foreach (int index in _save.visitedPortals)
                if (index >= 0 && index < portals.Count) portals[index].RestoreVisited();

            _restPoints = map.GetComponentsInChildren<RestPoint>(true);
            bool isRespawning = PlayerRespawn.TryConsume(out Vector2 deathPosition);
            if (isRespawning) SaveShadow(deathPosition);
            RestoreShadow();
            RestoreExplored();
            if (_save.restIndex < 0 || _save.restIndex >= _restPoints.Length) return;

            if (isRespawning && player.TryGetComponent(out PlayerController controller))
                _restPoints[_save.restIndex].SetRespawn(controller);

            Vector2 rest = _restPoints[_save.restIndex].transform.position;
            player.position = new Vector3(rest.x, rest.y + 1f, player.position.z);
            // 지상에서 쉬었다면 아직 구멍으로 떨어지기 전이다
            IsStarted = rest.y < MapTerrain.UndergroundTop;
        }

        // 들른 방을 저장하지 않던 때의 저장이라도, 진행한 흔적이 있는 방은 맵에 보이게 한다
        private void RestoreExplored()
        {
            _save.exploredAreas.RemoveAll(area => area < 0 || area >= areas.Count);

            IEnumerable<Vector2> known = portals.Where(portal => _save.visitedPortals.Contains(portals.IndexOf(portal)))
                .Select(portal => (Vector2)portal.transform.position)
                .Concat(seals.SelectMany(seal => seal.Targets).Where(target => target.IsBroken)
                    .Select(target => (Vector2)target.transform.position))
                .Concat(bossRooms.Where(room => room.IsCleared).Select(room => room.Inside.center));
            if (_save.restIndex >= 0 && _save.restIndex < _restPoints.Length)
                known = known.Append(_restPoints[_save.restIndex].transform.position);

            foreach (Vector2 position in known.ToList())
                TryExplore(position + Vector2.up, out _);
        }

        // 죽어서 씬을 다시 열어도 골드와 산 강화가 남는다
        private void RestoreShop()
        {
            if (!player.TryGetComponent(out PlayerWallet wallet) || !player.TryGetComponent(out PlayerUpgrades upgrades)) return;

            if (_save.gold >= 0) wallet.Restore(_save.gold);
            upgrades.Restore(_save.upgrades);

            wallet.OnGoldChanged += gold =>
            {
                _save.gold = gold;
                saveManager.Save(_save);
            };
            upgrades.OnChanged += () =>
            {
                _save.upgrades = upgrades.Purchased.ToList();
                saveManager.Save(_save);
            };
        }

        private void RestoreAltar()
        {
            // 재단이 없던 때 만들어 씬에 저장한 맵에도 놓는다
            if (altar == null) CreateAltar();
            altar.Setup(areas.Where(area => area.type == RoomType.Boss).Select(area => zones[area.zone].glowColor).ToList());

            if (_save.isFinalBossCleared)
            {
                finalRoom.RestoreCleared();
                altar.RestoreUsed();
            }
            else finalRoom.WaitForSummon();
        }

        // 그림자는 하나뿐이라 다시 죽으면 새로 죽은 자리로 옮겨 간다
        private void SaveShadow(Vector2 position)
        {
            // 보스와 그림자를 한꺼번에 상대하지 않게 보스방에서 죽었으면 문 앞에 둔다
            BossRoom room = bossRooms.Append(finalRoom).FirstOrDefault(other => !other.IsCleared && other.Inside.Contains(position));
            _save.shadowPosition = room != null ? room.Entrance + Vector2.up : position;
            _save.hasShadow = true;
            saveManager.Save(_save);
        }

        private void RestoreShadow()
        {
            if (!_save.hasShadow) return;

            PlayerShadowSpawner spawner = player.GetComponentInChildren<PlayerShadowSpawner>();
            if (spawner == null) return;

            spawner.SetShadow(_save.shadowPosition);
            spawner.OnDefeated += HandleShadowDefeated;
        }

        private void HandleShadowDefeated()
        {
            _save.hasShadow = false;
            saveManager.Save(_save);
        }

        /// <summary>지금 맵을 지우고 새로 만들어 저장한다. 진행 상황도 처음으로 돌아간다.</summary>
        public void Generate()
        {
            System.Random random = new();
            foreach (MapZone zone in zones)
                if (!zone.lockSeed) zone.seed = random.Next();

            Build();
            _save = CreateSave();
            saveManager.Save(_save);
        }

        private MapSaveData CreateSave() => new()
        {
            seeds = zones.Select(zone => zone.seed).ToList(),
            version = Version
        };

        /// <summary>씬의 맵을 지운다.</summary>
        public void Clear()
        {
            tilemap.ClearAllTiles();
            surfaceTilemap.ClearAllTiles();
            bossRooms.Clear();
            seals.Clear();
            _sealSpots.Clear();
            portals.Clear();
            areas.Clear();
            if (HasMap)
                DestroyImmediate(map.gameObject);
        }

        private void Build()
        {
            Clear();
            map = new GameObject("GeneratedMap").transform;
            map.SetParent(transform, false);

            _layout = MapLayout.Create(settings, zones);
            _terrain = new MapTerrain(_layout, zones);

            _terrain.Paint(tilemap, zones[0].tile, surfaceTilemap, groundTile);
            for (int i = 1; i < zones.Length; i++)
                _terrain.PaintZone(tilemap, CreateZoneTilemap(i), i);
            if (tilemap.TryGetComponent(out TilemapCollider2D tileCollider))
                tileCollider.ProcessTilemapChanges();
            if (tilemap.TryGetComponent(out CompositeCollider2D composite))
                composite.GenerateGeometry();

            decorator.Decorate(_terrain, _layout, tilemap.GetComponent<TilemapRenderer>(), zones, player, map);

            CreateSurface();
            CreateEnemySpawner();
            foreach (MapRoom room in _layout.Rooms)
                CreateContents(room);
            CreateSeals();
            CreatePortals();
            CreatePods();
            // 저장된 휴식 지점 번호가 밀리지 않게 맨 뒤에 둔다
            Spawn(restPrefab, _terrain.SurfaceRest, map);

            Debug.Log($"맵 생성 완료 (방 {_layout.Rooms.Count}개, 시드 {string.Join(", ", zones.Select(zone => $"{zone.name} {zone.seed}"))})", this);
        }

        // 충돌은 바탕 타일맵이 맡고, 여기에는 그림만 겹친다
        private Tilemap CreateZoneTilemap(int zone)
        {
            GameObject overlay = new($"{zones[zone].name} Tiles");
            overlay.transform.SetParent(map, false);
            // 순서 값이 같으므로 뒤 구역을 카메라 쪽으로 조금 당겨 앞 구역 위에 그린다
            overlay.transform.localPosition = new Vector3(0f, 0f, -0.01f * zone);
            overlay.AddComponent<Grid>().cellSize = tilemap.layoutGrid.cellSize;

            Tilemap zoneTilemap = overlay.AddComponent<Tilemap>();
            zoneTilemap.tileAnchor = tilemap.tileAnchor;

            TilemapRenderer ground = tilemap.GetComponent<TilemapRenderer>();
            TilemapRenderer zoneRenderer = overlay.AddComponent<TilemapRenderer>();
            zoneRenderer.sharedMaterial = ground.sharedMaterial;
            zoneRenderer.sortingLayerID = ground.sortingLayerID;
            zoneRenderer.sortingOrder = ground.sortingOrder + 1;
            return zoneTilemap;
        }

        private void CreateSurface()
        {
            RectInt hole = _terrain.StartHole;
            RectInt sky = _terrain.SkyArea;
            int startX = hole.xMin - 14;
            player.position = new Vector3(startX, _terrain.GetSurfaceHeight(startX) + 1.5f, player.position.z);

            startTrigger = PlayerTrigger.Create("StartTrigger", map,
                new Rect(hole.x, hole.y, hole.width, hole.height * 0.5f));

            // 절벽을 타고 맵 밖으로 나가지 못하게 하늘을 막는다. 갈고리는 걸리지 않는 레이어다
            GameObject lid = new("SkyLid") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            lid.transform.SetParent(map);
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
            parent.SetParent(map);

            areas.Add(new MapArea { type = room.Type, zone = room.Zone, inside = MapTerrain.GetInside(room) });

            switch (room.Type)
            {
                case RoomType.Rest:
                    Spawn(restPrefab, MapTerrain.GetCellFloor(room.Cells.position), parent);
                    break;
                case RoomType.Boss:
                    bossRooms.Add(CreateBossRoom(room, parent));
                    break;
                case RoomType.FinalBoss:
                    finalRoom = CreateBossRoom(room, parent);
                    CreateAltar();
                    break;
            }
        }

        private BossRoom CreateBossRoom(MapRoom room, Transform parent)
        {
            // 보스방의 통로는 하나뿐이다
            Rect door = MapTerrain.GetDoor(room.Links[0]);
            GameObject gate = Spawn(gatePrefab, new Vector2(door.center.x, door.yMin), parent);

            BossRoom bossRoom = parent.gameObject.AddComponent<BossRoom>();
            bossRoom.Setup(zones[room.Zone].bossPrefab, gate, MapTerrain.GetInside(room));
            return bossRoom;
        }

        private void CreateAltar()
        {
            Rect inside = finalRoom.Inside;
            altar = Spawn(settings.altarPrefab.gameObject, new Vector2(inside.center.x, inside.yMin), finalRoom.transform)
                .GetComponent<OrbAltar>();
        }

        #region Seal

        // 보스방은 막다른 방이라 그 구역의 일반 방은 모두 보스방을 지나지 않고 갈 수 있다
        private void CreateSeals()
        {
            foreach (MapRoom room in _layout.Rooms)
            {
                MapZone zone = zones[room.Zone];
                if (room.Type != RoomType.Boss || zone.sealPrefab == null) continue;

                Transform parent = new GameObject($"{zone.name} Seal").transform;
                parent.SetParent(map, false);

                Rect door = MapTerrain.GetDoor(room.Links[0]);
                BossSeal seal = Spawn(zone.sealPrefab.gameObject, new Vector2(door.center.x, door.yMin), parent).GetComponent<BossSeal>();
                BossRoom bossRoom = bossRooms.Find(other => other.Inside == MapTerrain.GetInside(room));
                seal.Setup(room.Zone, bossRoom, CreateSealTargets(room, seal.TargetCount, parent));
                seals.Add(seal);
            }
        }

        /// <summary>보스방과 서로에게서 먼 방을 골라 하나씩 놓는다. 막다른 방을 먼저 쓴다.</summary>
        private SealTarget[] CreateSealTargets(MapRoom bossRoom, int count, Transform parent)
        {
            // 방 사이의 거리보다 늘 크다
            const float poolScore = 100f;

            // 봉인을 바꿔도 적과 장식 위치가 달라지지 않게 난수를 따로 쓴다
            System.Random random = new(zones[bossRoom.Zone].seed / 2 + 1);
            List<RectInt> usedPools = new();
            List<MapRoom> rooms = _layout.Rooms.Where(room => room.Zone == bossRoom.Zone && CanHoldSeal(room)).ToList();
            MapZone zone = zones[bossRoom.Zone];
            List<Vector2> used = new() { bossRoom.Cells.center };
            List<SealTarget> targets = new();

            while (targets.Count < count && rooms.Count > 0)
            {
                MapRoom room = rooms.OrderByDescending(GetScore).First();
                rooms.Remove(room);

                Vector2Int cell = room.Cells.position + new Vector2Int(random.Next(room.Cells.width), random.Next(room.Cells.height));
                if (!_terrain.TryPickFloor(random, cell, 2, out Vector2 floor)) continue;

                used.Add(room.Cells.center);
                SealTarget target = Spawn(zone.sealTargetPrefab.gameObject, floor, parent).GetComponent<SealTarget>();
                _sealSpots.Add(floor);
                usedPools.AddRange(GetPools(room));
                target.Connect(map, MapTerrain.GetInside(room));
                targets.Add(target);
                if (zone.sealHelperPrefab != null) CreateSealHelper(room, floor, zone.sealHelperPrefab, random, parent);
            }

            return targets.ToArray();

            float GetScore(MapRoom room) =>
                used.Min(center => Vector2.Distance(center, room.Cells.center)) + (room.Links.Count == 1 ? 1.5f : 0f)
                + (zone.sealTargetPrefab.PrefersPool && GetPools(room).Any(pool => !usedPools.Contains(pool)) ? poolScore : 0f);

            IEnumerable<RectInt> GetPools(MapRoom room)
            {
                Rect inside = MapTerrain.GetInside(room);
                return _terrain.Pools.Where(pool => new Rect(pool.xMin, pool.y - 1f, pool.width, 3f).Overlaps(inside));
            }
        }

        // 포탈 방은 비워 둔다
        private bool CanHoldSeal(MapRoom room) => room.Type == RoomType.Normal
            && !portals.Any(portal => MapTerrain.GetInside(room).Contains(portal.transform.position));

        /// <summary>목표가 있는 방에서 가장 적은 방을 지나 갈 수 있는 일반 방에 놓는다. 놓을 데가 없으면 같은 방에 놓는다.</summary>
        private void CreateSealHelper(MapRoom targetRoom, Vector2 target, GameObject prefab, System.Random random, Transform parent)
        {
            // 목표와 겹치지 않게 떨어뜨리는 거리
            const float minDistance = 6f;

            // 가까운 방부터 나온다. 보스방은 막다른 방이라 지나갈 일이 없다
            List<MapRoom> reached = new() { targetRoom };
            for (int i = 0; i < reached.Count; i++)
                reached.AddRange(reached[i].Links
                    .Select(link => link.A == reached[i] ? link.B : link.A)
                    .Where(room => room.Zone == targetRoom.Zone && !reached.Contains(room))
                    .OrderBy(_ => random.Next()).ToList());

            foreach (MapRoom room in reached.Skip(1).Where(CanHoldSeal).Append(targetRoom))
                for (int i = 0; i < 8; i++)
                {
                    Vector2Int cell = room.Cells.position + new Vector2Int(random.Next(room.Cells.width), random.Next(room.Cells.height));
                    if (!_terrain.TryPickFloor(random, cell, 2, out Vector2 floor) || Vector2.Distance(floor, target) < minDistance) continue;

                    Spawn(prefab, floor, parent);
                    _sealSpots.Add(floor);
                    return;
                }
        }

        private void HandleSealProgress()
        {
            _save.brokenSeals.Clear();
            foreach (BossSeal seal in seals)
                for (int i = 0; i < seal.Targets.Count; i++)
                    if (seal.Targets[i].IsBroken)
                        _save.brokenSeals.Add(new SealProgress { zone = seal.Zone, index = i });
            saveManager.Save(_save);
        }

        #endregion

        #region Portal

        /// <summary>구역마다 지나가는 길에 있는 방 하나를 포탈 방으로 바꾼다. 그 방에는 적이 나오지 않는다.</summary>
        private void CreatePortals()
        {
            if (portalPrefab == null) return;

            Transform parent = new GameObject("Quantum Portals").transform;
            parent.SetParent(map, false);

            for (int zone = 0; zone < zones.Length; zone++)
            {
                if (!TryPickPortalRoom(zone, out Rect inside, out Vector2 floor))
                {
                    Debug.LogWarning($"'{zones[zone].name}' 구역에 포탈을 놓을 방이 없다.", this);
                    continue;
                }

                ClearDecorations(floor);
                QuantumPortal portal = Spawn(portalPrefab.gameObject, floor, parent).GetComponent<QuantumPortal>();
                portal.Setup(zones[zone].glowColor, inside);
                portals.Add(portal);
            }

            // 저장된 포탈 번호가 밀리지 않게 맨 뒤에 둔다
            CreateSurfacePortal(parent);
        }

        private void CreateSurfacePortal(Transform parent)
        {
            Vector2 floor = _terrain.SurfacePortal;
            ClearDecorations(floor);
            QuantumPortal portal = Spawn(portalPrefab.gameObject, floor, parent).GetComponent<QuantumPortal>();
            portal.Setup(surfacePortalColor);
            portals.Add(portal);
        }

        private bool TryPickPortalRoom(int zone, out Rect inside, out Vector2 floor)
        {
            // 포탈을 바꿔도 적과 봉인 위치가 달라지지 않게 난수를 따로 쓴다
            System.Random random = new(zones[zone].seed / 5 + 11);
            // 막다른 방에는 포자 주머니가 있다. 한 칸짜리 방이 포탈 방으로 알아보기 쉽다
            IEnumerable<MapRoom> rooms = _layout.Rooms
                .Where(room => room.Zone == zone && room.Type == RoomType.Normal && room.Links.Count > 1)
                .OrderBy(room => room.Cells.width * room.Cells.height).ThenBy(_ => random.Next());

            foreach (MapRoom room in rooms)
            {
                Rect area = MapTerrain.GetInside(room);
                if (_sealSpots.Any(spot => area.Contains(spot))) continue;

                inside = area;
                foreach (Vector2Int cell in room.Cells.allPositionsWithin)
                    if (_terrain.TryFindOpenFloor(cell, 2, 6, out floor)) return true;
            }

            inside = default;
            floor = default;
            return false;
        }

        // 바닥 장식이 포탈을 가리지 않게 치운다
        private void ClearDecorations(Vector2 floor)
        {
            Rect area = new(floor.x - 2.6f, floor.y - 0.5f, 5.2f, 1.5f);
            foreach (string group in new[] { "Decorations", "Glows", "SurfaceDecorations" })
            {
                Transform parent = map.Find(group);
                for (int i = parent != null ? parent.childCount - 1 : -1; i >= 0; i--)
                    if (area.Contains(parent.GetChild(i).position)) DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }

        private void HandlePortalVisited()
        {
            _save.visitedPortals.Clear();
            for (int i = 0; i < portals.Count; i++)
                if (portals[i].IsVisited) _save.visitedPortals.Add(i);
            saveManager.Save(_save);
        }

        #endregion

        #region Pod

        /// <summary>막다른 곁길마다 입구에서 먼 바닥에 포자 주머니를 하나씩 놓는다.</summary>
        private void CreatePods()
        {
            if (podPrefab == null) return;

            Transform parent = new GameObject("Spore Pods").transform;
            parent.SetParent(map, false);
            // 주머니를 바꿔도 적과 봉인 위치가 달라지지 않게 난수를 따로 쓴다
            System.Random[] randoms = zones.Select(zone => new System.Random(zone.seed / 3 + 7)).ToArray();

            foreach (MapRoom room in _layout.Rooms)
                if (room.Type == RoomType.Normal && room.Links.Count == 1
                    && TryPickPodFloor(room, randoms[room.Zone], out Vector2 floor))
                    Spawn(podPrefab.gameObject, floor, parent);
        }

        private bool TryPickPodFloor(MapRoom room, System.Random random, out Vector2 best)
        {
            MapLink link = room.Links[0];
            Vector2 entry = link.IsVertical
                ? MapTerrain.GetCellFloor(link.Cell)
                : new Vector2(link.Cell.x * MapTerrain.CellWidth, MapTerrain.GetCellFloor(link.Cell).y);

            best = default;
            float bestDistance = -1f;
            foreach (Vector2Int cell in room.Cells.allPositionsWithin)
            {
                for (int i = 0; i < 6; i++)
                {
                    if (!_terrain.TryPickFloor(random, cell, 1, out Vector2 floor)) break;
                    // 물웅덩이 바닥과 봉인 목표 옆은 피한다
                    if (floor.y < MapTerrain.GetCellFloor(cell).y - 0.1f) continue;
                    if (_sealSpots.Any(spot => Vector2.Distance(spot, floor) < 5f)) continue;

                    float distance = Vector2.Distance(entry, floor);
                    if (distance <= bestDistance) continue;
                    bestDistance = distance;
                    best = floor;
                }
            }

            return bestDistance >= 0f;
        }

        #endregion

        private void HandleBossCleared()
        {
            BossesLeft--;
            _save.clearedBosses.Clear();
            for (int i = 0; i < bossRooms.Count; i++)
            {
                if (!bossRooms[i].IsCleared) continue;
                _save.clearedBosses.Add(i);
                altar.AddOrb(i);
            }
            saveManager.Save(_save);
            UpdateHealthScale();

            OnBossCleared?.Invoke(BossesLeft);
        }

        // 이미 나와 있는 적은 그대로 두고, 다음에 나오는 적과 보스부터 바뀐다
        private void UpdateHealthScale()
        {
            if (_enemySpawner != null) _enemySpawner.HealthScale = 1f + settings.enemyHealthPerBoss * BossesCleared;

            foreach (BossRoom room in bossRooms.Append(finalRoom))
                room.HealthScale = 1f + settings.bossHealthPerBoss * BossesCleared;
        }

        private void HandleGameCleared()
        {
            _save.isFinalBossCleared = true;
            saveManager.Save(_save);
            OnGameCleared?.Invoke();
        }

        private void HandleRested(int index)
        {
            if (_save.restIndex == index) return;
            _save.restIndex = index;
            saveManager.Save(_save);
        }

        // 씬에 놓인 뒤에도 프리팹을 고치면 따라 바뀌게 연결을 유지한다
        private static GameObject Spawn(GameObject prefab, Vector2 position, Transform parent)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                GameObject instance = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.transform.position = position;
                return instance;
            }
#endif
            return Instantiate(prefab, position, Quaternion.identity, parent);
        }

        #region Enemy

        private EnemySpawner CreateEnemySpawner()
        {
            EnemySpawner spawner = new GameObject("Enemy Spawner").AddComponent<EnemySpawner>();
            spawner.transform.SetParent(map, false);
            spawner.Setup(player);
            return spawner;
        }

        /// <summary>일반 방에 적을 새로 뽑아 놓는다. 시드와 상관없이 플레이할 때마다 달라진다.</summary>
        private void PlaceEnemies()
        {
            if (zones.All(zone => zone.enemies.Length == 0 && zone.flyingElites.Length == 0)) return;

            EnemySpawner spawner = map.GetComponentInChildren<EnemySpawner>();
            if (spawner == null) spawner = CreateEnemySpawner();
            _enemySpawner = spawner;

            // 씬에 저장된 맵에는 지형 정보가 없어 실제 땅 콜라이더로 바닥을 찾는다
            Physics2D.SyncTransforms();
            System.Random random = new();
            foreach (MapArea area in areas)
            {
                if (area.type != RoomType.Normal || portals.Any(portal => area.inside.Contains(portal.transform.position))) continue;

                foreach (Vector2Int cell in MapTerrain.GetCells(area.inside).allPositionsWithin)
                    PlaceEnemies(spawner, cell, zones[area.zone], random);
            }
        }

        private void PlaceEnemies(EnemySpawner spawner, Vector2Int cell, MapZone zone, System.Random random)
        {
            const int maxAttempts = 8;

            LayerMask groundMask = 1 << tilemap.gameObject.layer;
            List<Vector2> used = new();
            int count = random.Next(settings.enemiesPerCell.x, settings.enemiesPerCell.y + 1);
            for (int i = 0; i < count; i++)
            {
                bool isFlying = zone.flyingElites.Length > 0
                    && (zone.enemies.Length == 0 || random.NextDouble() < settings.flyingChance);
                PoolingObjectDataSO[] enemies = isFlying ? zone.flyingElites : zone.enemies;
                if (enemies.Length == 0) return;

                PoolingObjectDataSO enemy = enemies[random.Next(enemies.Length)];
                float height = isFlying ? settings.flyingHeight : 0.05f;
                for (int attempt = 0; attempt < maxAttempts; attempt++)
                {
                    if (!TryPickEnemyFloor(cell, random, groundMask, out Vector2 floor)) break;
                    if (used.Any(other => Vector2.Distance(other, floor) < settings.enemySpacing)) continue;
                    if (!spawner.TryAddPoint(enemy, floor, height, groundMask)) continue;

                    used.Add(floor);
                    break;
                }
            }
        }

        /// <summary>땅 콜라이더에서 몸이 들어갈 만큼 비어 있고 양옆이 평평한 바닥을 아무 데나 고른다.</summary>
        private bool TryPickEnemyFloor(Vector2Int cell, System.Random random, LayerMask groundMask, out Vector2 floor)
        {
            const int sideMargin = 5;
            const float castHeight = 6f;
            // 웅덩이 바닥까지 닿는 길이
            const float castDistance = 9.5f;

            float cellFloor = MapTerrain.GetCellFloor(cell).y;
            for (int i = 0; i < 40; i++)
            {
                int x = cell.x * MapTerrain.CellWidth + random.Next(sideMargin, MapTerrain.CellWidth - sideMargin);
                RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, cellFloor + castHeight), Vector2.down, castDistance, groundMask);
                // 거리가 0이면 바위 속에서 쏜 것이다
                if (!IsGround(hit) || hit.distance <= 0f) continue;
                if (Physics2D.OverlapBox(hit.point + Vector2.up * 1.55f, new Vector2(3f, 3f), 0f, groundMask)) continue;
                if (!IsSupported(hit.point + Vector2.left) || !IsSupported(hit.point + Vector2.right)) continue;

                floor = hit.point;
                return true;
            }

            floor = default;
            return false;

            bool IsGround(RaycastHit2D hit) =>
                hit && hit.collider.gameObject == tilemap.gameObject && hit.normal.y > 0.9f;

            bool IsSupported(Vector2 point) =>
                IsGround(Physics2D.Raycast(point + Vector2.up * 0.2f, Vector2.down, 0.4f, groundMask));
        }

        #endregion

        private void OnDrawGizmos()
        {
            foreach (MapArea area in areas)
            {
                Gizmos.color = area.type switch
                {
                    RoomType.Entrance => Color.white,
                    RoomType.Rest => Color.green,
                    RoomType.Boss => Color.red,
                    RoomType.FinalBoss => Color.magenta,
                    _ => Color.gray
                };
                Gizmos.DrawWireCube(area.inside.center, area.inside.size);
            }
        }
    }
}

