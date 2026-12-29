using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 방 배치를 동굴 모양의 땅으로 바꾼다.
    /// 방 안쪽으로 바위를 불규칙하게 채우되, 통로와 구멍 둘레(_keep)는 비워 두어 길이 막히지 않게 한다.
    /// 룰타일은 네 칸이 만나는 점을 기준으로 그려지므로 땅인지 아닌지를 점으로 저장한다.
    /// </summary>
    public class MapTerrain
    {
        public const int CellWidth = 26;
        public const int CellHeight = 20;

        /// <summary>땅 표면은 점보다 이만큼 튀어나온다 (tile.png 80px / 448ppu)</summary>
        public const float SurfaceOffset = 80f / 448f;

        private const int Wall = 2;
        private const int DoorHeight = 5;
        // 바위가 가장 두꺼운 곳에서도 통로가 방까지 닿는 길이
        private const int TunnelLength = 10;
        private const int HoleWidth = 8;
        private const int LeftHole = 3;
        private const int RightHole = 15;
        // 이단 점프나 갈고리로 오를 수 있는 간격
        private const int StepHeight = 4;
        private const int StepWidth = 3;
        private const int MaxHill = 4;
        private const int Headroom = 4;

        private const int MaxPoolDepth = 3;
        private const int MinPoolWidth = 18;
        // 물과 구멍, 물 없는 방 사이에 남기는 디딜 곳
        private const int PoolBank = 2;
        // 아래층 천장이 뚫리지 않게 남기는 두께
        private const int PoolBed = 2;

        private const int SideMargin = 22;
        private const int BottomMargin = 14;
        private const int DropDepth = 10;
        private const int SkyHeight = 30;
        // 지상 타일은 지표면에서 이만큼 내려간 곳부터 옅어져 지하 타일로 바뀐다
        private const int SurfaceDepth = 2;
        private const int SurfaceFade = 7;
        /// <summary>이 높이보다 아래가 지하다</summary>
        public const int UndergroundTop = CellHeight - Wall;

        /// <summary>표면에서 이만큼 들어간 곳까지만 타일을 깐다. 그 안쪽은 벽 안쪽 어둠이 완전히 가린다.</summary>
        public const int PaintDepth = 7;
        // 구역이 바뀌는 곳에서 두 타일이 섞이는 폭
        private const float ZoneFade = 8f;
        private const float ZoneWobble = 6f;

        /// <summary>땅 점이 있는 범위 (월드 좌표와 같다)</summary>
        public RectInt Bounds { get; }
        public int SurfaceY => CellHeight + DropDepth - 1;
        /// <summary>지상에서 하늘이 뚫린 가로 범위</summary>
        public RectInt SkyArea { get; }
        public RectInt StartHole { get; }
        /// <summary>지상 휴식 지점의 바닥. 둘레는 항상 평평하다.</summary>
        public Vector2 SurfaceRest => new(SurfaceRestX, SurfaceY + SurfaceOffset);
        private int SurfaceRestX => StartHole.xMin - 19;
        /// <summary>지상 포탈의 바닥. 둘레는 항상 평평하다. 휴식 지점과 구멍 옆 상점 사이다.</summary>
        public Vector2 SurfacePortal => new(SurfacePortalX, SurfaceY + SurfaceOffset);
        private int SurfacePortalX => StartHole.xMin - 10;
        /// <summary>물이 찬 웅덩이. y는 물가 땅의 점, 폭은 파낸 점의 수다.</summary>
        public IReadOnlyList<RectInt> Pools => _pools;

        private readonly bool[,] _solid;
        // 바위나 장식으로 막으면 안 되는 빈 곳
        private readonly bool[,] _keep;
        private readonly List<RectInt> _pools = new();
        private readonly IReadOnlyList<MapZone> _zones;
        private readonly System.Random[] _randoms;
        private readonly float[] _depths;
        // 지금 만드는 방이 속한 구역의 난수
        private System.Random _random;
        private readonly Vector2 _noiseOffset;

        public MapTerrain(MapLayout layout, IReadOnlyList<MapZone> zones)
        {
            _zones = zones;
            _randoms = new System.Random[zones.Count];
            for (int i = 0; i < zones.Count; i++)
                _randoms[i] = new System.Random(zones[i].seed);
            // 굴곡은 구역 경계에서 끊기지 않게 맵 전체가 같이 쓴다
            _noiseOffset = new Vector2(_randoms[0].Next(1000, 9000), _randoms[0].Next(1000, 9000));

            RectInt entrance = GetPoints(layout.Entrance.Cells);
            SkyArea = new RectInt(entrance.xMin - CellWidth, SurfaceY + 1, CellWidth * 3, SkyHeight);
            StartHole = new RectInt(GetHoleX(new Vector2Int(0, 1)), CellHeight - Wall, HoleWidth, DropDepth + Wall);
            Bounds = GetBounds(layout);

            _solid = new bool[Bounds.width, Bounds.height];
            _keep = new bool[Bounds.width, Bounds.height];
            Fill(Bounds, true);

            Carve(layout);
            FillEnclosed(new Vector2Int(SkyArea.x + SkyArea.width / 2, SkyArea.yMax - 1));
            CloseNarrowGaps();
            _depths = CreateDepths();
        }

        private void Carve(MapLayout layout)
        {
            CarveSky();
            foreach (MapRoom room in layout.Rooms)
                CarveRoom(room);
            foreach (MapLink link in layout.Links)
            {
                if (link.IsVertical) CarveHole(link.Cell);
                else CarveTunnel(link);
            }
            CarveStartHole();
            RemoveSpikes();

            // 벽 모양이 정해진 뒤에야 발판을 벽에 붙일 수 있다
            foreach (MapLink link in layout.Links)
            {
                _random = _randoms[link.B.Zone];
                if (link.IsVertical) AddSteps(link.Cell);
            }
            foreach (MapRoom room in layout.Rooms)
            {
                _random = _randoms[room.Zone];
                for (int y = room.Cells.yMin + 1; !room.IsBossRoom && y < room.Cells.yMax; y++)
                    AddSteps(new Vector2Int(room.Cells.xMin, y));
            }

            // 언덕이 물가를 피해 가게 먼저 판다
            AddPools(layout);

            for (int x = SurfaceRestX - 2; x <= SurfaceRestX + 3; x++)
                Keep(x, SurfaceY + 1);
            for (int x = SurfacePortalX - 1; x <= SurfacePortalX + 1; x++)
                Keep(x, SurfaceY + 1);
            RaiseGround(SkyArea.xMin, SkyArea.xMax, SurfaceY);
            RaiseRoomGrounds(layout);
            foreach (MapRoom room in layout.Rooms)
                Decorate(room);
        }

        private RectInt GetBounds(MapLayout layout)
        {
            int xMin = SkyArea.xMin, xMax = SkyArea.xMax, yMin = 0;
            foreach (MapRoom room in layout.Rooms)
            {
                RectInt points = GetPoints(room.Cells);
                xMin = Mathf.Min(xMin, points.xMin);
                xMax = Mathf.Max(xMax, points.xMax);
                yMin = Mathf.Min(yMin, points.yMin);
            }

            RectInt bounds = new();
            bounds.SetMinMax(new Vector2Int(xMin - SideMargin, yMin - BottomMargin),
                new Vector2Int(xMax + SideMargin, SkyArea.yMax));
            return bounds;
        }

        #region Query

        public static RectInt GetPoints(RectInt cells) => new(cells.x * CellWidth, cells.y * CellHeight,
            cells.width * CellWidth, cells.height * CellHeight);

        /// <summary>방에서 벽을 뺀 빈 공간의 월드 범위</summary>
        public static Rect GetInside(MapRoom room)
        {
            RectInt points = GetPoints(room.Cells);
            return Rect.MinMaxRect(
                points.xMin + Wall - 1 + SurfaceOffset, points.yMin + Wall - 1 + SurfaceOffset,
                points.xMax - Wall - SurfaceOffset, points.yMax - Wall - SurfaceOffset);
        }

        /// <summary>GetInside로 구한 범위가 차지하는 격자 칸</summary>
        public static RectInt GetCells(Rect inside)
        {
            // 벽 두께는 반 칸보다 얇아서 반올림하면 원래 칸이 나온다
            Vector2Int min = new(Mathf.RoundToInt(inside.xMin / CellWidth), Mathf.RoundToInt(inside.yMin / CellHeight));
            Vector2Int max = new(Mathf.RoundToInt(inside.xMax / CellWidth), Mathf.RoundToInt(inside.yMax / CellHeight));
            return new RectInt(min, max - min);
        }

        /// <summary>가로 통로의 월드 범위</summary>
        public static Rect GetDoor(MapLink link)
        {
            float x = link.Cell.x * CellWidth;
            float floor = GetFloor(link.Cell);
            return Rect.MinMaxRect(x - Wall, floor, x + Wall - 1, floor + DoorHeight + 1);
        }

        public bool IsSolid(int x, int y) => Bounds.Contains(new Vector2Int(x, y)) && _solid[x - Bounds.x, y - Bounds.y];

        /// <summary>가장 가까운 빈 점까지의 거리. 빈 점은 0이다.</summary>
        public float GetDepth(int x, int y) =>
            Contains(x, y) ? _depths[(y - Bounds.y) * Bounds.width + x - Bounds.x] : float.MaxValue;

        /// <summary>점이 속한 구역. 어느 구역에도 들지 않으면 가장 가까운 구역</summary>
        public int GetZone(int x, int y)
        {
            int nearest = 0;
            for (int i = 1; i < _zones.Count; i++)
                if (GetZoneDistance(i, x, y) < GetZoneDistance(nearest, x, y)) nearest = i;
            return nearest;
        }

        private float GetZoneDistance(int zone, float x, float y) => GetZoneDistance(_zones[zone], x, y);

        /// <summary>구역 테두리까지의 거리. 구역 안쪽이면 음수다.</summary>
        public static float GetZoneDistance(MapZone zone, float x, float y)
        {
            RectInt points = GetPoints(zone.cells);
            float dx = Mathf.Max(points.xMin - 0.5f - x, x - points.xMax + 0.5f);
            float dy = Mathf.Max(points.yMin - 0.5f - y, y - points.yMax + 0.5f);
            if (dx <= 0f || dy <= 0f) return Mathf.Max(dx, dy);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        public bool Contains(int x, int y) => Bounds.Contains(new Vector2Int(x, y));

        /// <summary>휴식방 가운데 바닥. 이 둘레는 항상 평평하다.</summary>
        public static Vector2 GetCellFloor(Vector2Int cell) => new(
            cell.x * CellWidth + (CellWidth - 1) * 0.5f, GetFloor(cell) + SurfaceOffset);

        /// <summary>지상의 땅 표면 높이</summary>
        public float GetSurfaceHeight(int x)
        {
            int y = SurfaceY;
            while (IsSolid(x, y + 1)) y++;
            return y + SurfaceOffset;
        }

        /// <summary>적이 설 수 있는 바닥을 아무 데나 고른다.</summary>
        public bool TryPickFloor(System.Random random, Vector2Int cell, int halfWidth, out Vector2 position)
        {
            for (int i = 0; i < 40; i++)
            {
                int x = cell.x * CellWidth + random.Next(Wall + halfWidth + 1, CellWidth - Wall - halfWidth - 1);
                int floor = GetFloor(cell);
                int y = floor;
                if (IsPool(x, floor))
                    while (!IsSolid(x, y)) y--;
                while (y < floor + 4 && IsSolid(x, y + 1)) y++;

                if (!IsFlat(x, y, halfWidth)) continue;
                position = new Vector2(x, y + SurfaceOffset);
                return true;
            }

            position = default;
            return false;
        }

        /// <summary>칸 가운데에서 가장 가까운, 평평하고 위가 height만큼 빈 마른 땅을 찾는다.</summary>
        public bool TryFindOpenFloor(Vector2Int cell, int halfWidth, int height, out Vector2 position)
        {
            int floor = GetFloor(cell);
            int center = cell.x * CellWidth + CellWidth / 2;
            // 옆방으로 이어지는 통로에 걸치지 않게 가운데만 본다
            for (int i = 0; i < CellWidth - 10; i++)
            {
                int x = center + ((i & 1) == 0 ? i / 2 : -(i + 1) / 2);
                int y = floor;
                while (y < floor + MaxHill && IsSolid(x, y + 1)) y++;
                if (!IsFlat(x, y, halfWidth) || !IsOpen(x, y, halfWidth, height)) continue;

                position = new Vector2(x, y + SurfaceOffset);
                return true;
            }

            position = default;
            return false;
        }

        private bool IsOpen(int centerX, int y, int halfWidth, int height)
        {
            for (int x = centerX - halfWidth; x <= centerX + halfWidth; x++)
                for (int up = 1; up <= height; up++)
                    if (IsSolid(x, y + up)) return false;
            return true;
        }

        private bool IsPool(int x, int floor) =>
            _pools.Exists(pool => pool.y == floor && x >= pool.xMin && x < pool.xMax);

        private bool IsFlat(int centerX, int y, int halfWidth)
        {
            for (int x = centerX - halfWidth; x <= centerX + halfWidth; x++)
            {
                if (!IsSolid(x, y)) return false;
                for (int up = 1; up <= 3; up++)
                    if (IsSolid(x, y + up)) return false;
            }

            return true;
        }

        private static int GetFloor(Vector2Int cell) => cell.y * CellHeight + Wall - 1;

        private bool IsKept(int x, int y) => Bounds.Contains(new Vector2Int(x, y)) && _keep[x - Bounds.x, y - Bounds.y];

        #endregion

        #region Edit

        private void Set(int x, int y, bool isSolid)
        {
            if (Bounds.Contains(new Vector2Int(x, y)))
                _solid[x - Bounds.x, y - Bounds.y] = isSolid;
        }

        private void Fill(RectInt area, bool isSolid)
        {
            for (int x = area.xMin; x < area.xMax; x++)
                for (int y = area.yMin; y < area.yMax; y++)
                    Set(x, y, isSolid);
        }

        /// <summary>파내고, 다시 막히지 않게 표시한다.</summary>
        private void Keep(int x, int y)
        {
            if (!Bounds.Contains(new Vector2Int(x, y))) return;
            Set(x, y, false);
            _keep[x - Bounds.x, y - Bounds.y] = true;
        }

        /// <summary>0~1. 큰 굴곡에 잔 굴곡을 섞는다.</summary>
        private float Noise(float x, float y)
        {
            float big = Mathf.PerlinNoise(_noiseOffset.x + x * 0.13f, _noiseOffset.y + y * 0.13f);
            float small = Mathf.PerlinNoise(_noiseOffset.y + x * 0.37f, _noiseOffset.x + y * 0.37f);
            return Mathf.Clamp01(big * 0.7f + small * 0.3f);
        }

        #endregion

        #region Carve

        private void CarveRoom(MapRoom room)
        {
            _random = _randoms[room.Zone];
            RectInt points = GetPoints(room.Cells);
            int left = points.xMin + Wall, right = points.xMax - Wall - 1;
            int bottom = points.yMin + Wall, top = points.yMax - Wall - 1;

            // 방마다 벽 두께를 다르게 해서 크기가 제각각으로 보이게 한다. 보스방은 싸울 자리가 필요해 넓게 둔다
            bool isBoss = room.IsBossRoom;
            float leftRock = isBoss ? 0f : _random.Next(0, 5);
            float rightRock = isBoss ? 0f : _random.Next(0, 5);
            float topRock = isBoss ? 0f : _random.Next(0, 5);
            float roughness = isBoss ? 2.5f : 4f;
            float topCorner = isBoss ? 5f : 7f;

            for (int x = left; x <= right; x++)
            {
                for (int y = bottom; y <= top; y++)
                {
                    float rough = Noise(x, y) * roughness;
                    float side = Mathf.Min(x - left - leftRock, right - x - rightRock) - rough;
                    float ceiling = top - y - topRock - rough;

                    bool isRock = side < 0f || ceiling < 0f
                        || IsCorner(side, ceiling, topCorner) || IsCorner(side, y - bottom, 3f);
                    if (!isRock) Set(x, y, false);
                }
            }

            foreach (Vector2Int cell in room.Cells.allPositionsWithin)
                CarveCenter(cell);
            if (room.Type == RoomType.Rest)
                KeepRestSpot(room.Cells.position);

            if (isBoss) return;

            // 두 층짜리 방은 위층 통로에서 디딜 바닥을 중간에 둔다
            for (int cellY = room.Cells.yMin + 1; cellY < room.Cells.yMax; cellY++)
            {
                int floor = cellY * CellHeight + Wall - 1;
                for (int x = left; x <= right; x++)
                {
                    int thickness = Wall + Mathf.RoundToInt(Noise(x, floor) * 4f);
                    Fill(new RectInt(x, floor - thickness + 1, 1, thickness), true);
                }
            }

            // 두 층짜리 방은 가로로 한 칸이다
            for (int cellY = room.Cells.yMin + 1; cellY < room.Cells.yMax; cellY++)
                CarveHole(new Vector2Int(room.Cells.xMin, cellY));
        }

        // 두 면이 만나는 모서리를 둥글게 깎는다
        private static bool IsCorner(float a, float b, float radius)
        {
            if (a >= radius || b >= radius) return false;
            return (radius - a) * (radius - a) + (radius - b) * (radius - b) > radius * radius;
        }

        /// <summary>칸 가운데를 비워 좌우 통로와 위아래 구멍이 항상 이어지게 한다.</summary>
        private void CarveCenter(Vector2Int cell)
        {
            int left = cell.x * CellWidth + LeftHole + HoleWidth - 2;
            int right = cell.x * CellWidth + RightHole + 1;
            for (int x = left; x <= right; x++)
                Fill(new RectInt(x, GetFloor(cell) + 1, 1, 6 + Mathf.RoundToInt(Noise(x, cell.y) * 4f)), false);
        }

        private void KeepRestSpot(Vector2Int cell)
        {
            int center = cell.x * CellWidth + CellWidth / 2;
            int floor = GetFloor(cell);
            for (int x = center - 4; x < center + 4; x++)
                for (int y = floor + 1; y <= floor + 5; y++)
                    Keep(x, y);
        }

        private void CarveTunnel(MapLink link)
        {
            int doorX = link.Cell.x * CellWidth;
            int floor = GetFloor(link.Cell);
            bool hasGate = link.A.IsBossRoom || link.B.IsBossRoom;

            for (int x = doorX - TunnelLength; x < doorX + TunnelLength; x++)
            {
                // 문이 설 자리는 문 높이에 맞춘다
                bool isGate = hasGate && x >= doorX - Wall && x < doorX + Wall;
                int height = isGate ? DoorHeight : 4 + Mathf.RoundToInt(Noise(x * 1.6f, floor) * 5f);
                for (int y = floor + 1; y <= floor + height; y++)
                {
                    if (isGate) Keep(x, y);
                    else Set(x, y, false);
                }
            }
        }

        // 층마다 좌우를 번갈아서 천장 구멍과 바닥 구멍이 같은 줄에 오지 않게 한다
        private static int GetHoleX(Vector2Int cell) =>
            cell.x * CellWidth + ((cell.y & 1) == 0 ? LeftHole : RightHole);

        /// <summary>칸의 바닥에서 아래층 바닥까지 울퉁불퉁한 굴을 판다.</summary>
        private void CarveHole(Vector2Int cell)
        {
            int upperFloor = GetFloor(cell);
            CarveShaft(GetHoleX(cell), upperFloor - CellHeight + 1, upperFloor);

            // 구멍 바로 위에 바위가 늘어지지 않게 한다
            for (int y = upperFloor + 1; y <= upperFloor + 4; y++)
                for (int x = 0; x < HoleWidth; x++)
                    Keep(GetHoleX(cell) + x, y);
        }

        private void CarveStartHole()
        {
            CarveShaft(StartHole.x, Wall, SurfaceY);
            for (int y = SurfaceY + 1; y < SkyArea.yMax; y++)
                for (int x = StartHole.xMin; x < StartHole.xMax; x++)
                    Keep(x, y);
        }

        private void CarveShaft(int left, int bottom, int top)
        {
            for (int y = bottom; y <= top; y++)
            {
                // 입구는 좁고 아래로 갈수록 벌어진다. 아래층 바닥 근처에서는 다시 좁혀 디딜 곳을 남긴다
                float spread = Mathf.Max(0f, Mathf.Min(2.4f, (top - 1 - y) * 0.8f, (y - bottom) * 0.8f));
                int leftSpread = Mathf.RoundToInt(Noise(left, y * 1.5f) * spread);
                int rightSpread = Mathf.RoundToInt(Noise(left + 50, y * 1.5f) * spread);

                for (int x = left - leftSpread; x < left + HoleWidth + rightSpread; x++)
                    Keep(x, y);
            }
        }

        private void CarveSky()
        {
            for (int y = SkyArea.yMin; y < SkyArea.yMax; y++)
            {
                int left = Mathf.RoundToInt(Noise(SkyArea.xMin, y) * 9f);
                int right = Mathf.RoundToInt(Noise(SkyArea.xMax, y) * 9f);
                Fill(new RectInt(SkyArea.xMin + left, y, SkyArea.width - left - right, 1), false);
            }
        }

        #endregion

        #region Pool

        /// <summary>가로로 이어진 일반 방들을 한 묶음으로 골라 바닥 전체를 얕은 물에 잠기게 한다.</summary>
        private void AddPools(MapLayout layout)
        {
            // 물은 방의 맨 아래층에만 찬다
            Dictionary<Vector2Int, MapRoom> rooms = new();
            foreach (MapRoom room in layout.Rooms)
                if (room.Type == RoomType.Normal && _zones[room.Zone].waterChance > 0f)
                    for (int x = room.Cells.xMin; x < room.Cells.xMax; x++)
                        rooms[new Vector2Int(x, room.Cells.yMin)] = room;

            foreach (MapRoom room in layout.Rooms)
            {
                Vector2Int first = room.Cells.position;
                if (!rooms.ContainsKey(first) || IsJoined(rooms, first)) continue;

                Vector2Int last = first;
                while (IsJoined(rooms, last + Vector2Int.right)) last.x++;

                // 같은 시드에서 물 말고 다른 것은 달라지지 않게 난수를 따로 쓴다
                MapZone zone = _zones[room.Zone];
                System.Random random = new(zone.seed ^ (first.x * 73856093) ^ (first.y * 19349663));
                if (random.NextDouble() < zone.waterChance)
                    Flood(first.x * CellWidth, (last.x + 1) * CellWidth, GetFloor(first));
            }
        }

        // 왼쪽 칸과 같은 방이거나 통로로 이어져 있는지
        private static bool IsJoined(Dictionary<Vector2Int, MapRoom> rooms, Vector2Int cell)
        {
            if (!rooms.TryGetValue(cell, out MapRoom room)) return false;
            if (!rooms.TryGetValue(cell + Vector2Int.left, out MapRoom left) || left.Zone != room.Zone) return false;
            return room == left || room.Links.Exists(link => !link.IsVertical && link.Cell == cell);
        }

        private void Flood(int xMin, int xMax, int floor)
        {
            int[] depths = GetPoolDepths(xMin, xMax, floor);
            for (int start = 0; start < depths.Length; start++)
            {
                if (depths[start] == 0) continue;

                int end = start;
                while (end < depths.Length && depths[end] > 0) end++;
                if (end - start >= MinPoolWidth)
                    DigPool(xMin + start, floor, depths, start, end);
                start = end;
            }
        }

        // 벽에는 바로 닿고, 땅으로 이어지는 쪽은 걸어 나올 수 있게 한 칸씩 얕아진다
        private int[] GetPoolDepths(int xMin, int xMax, int floor)
        {
            int[] depths = new int[xMax - xMin];
            bool[] isWall = new bool[depths.Length];

            for (int i = 0; i < depths.Length; i++)
            {
                int x = xMin + i;
                isWall[i] = IsSolid(x, floor + 1);
                if (isWall[i] || IsNearDrop(x, floor)) continue;

                depths[i] = 1 + Mathf.RoundToInt(Mathf.PerlinNoise(_noiseOffset.x + x * 0.09f, _noiseOffset.y + floor) * 2f);
                for (int near = -1; near <= 1; near++)
                    depths[i] = Mathf.Min(depths[i], Mathf.Max(0, GetThickness(x + near, floor) - PoolBed));
            }

            // 묶음의 양 끝이 벽이 아니면 물 없는 방과 이어진 통로다
            for (int i = 0; i < depths.Length; i++)
            {
                if (!IsSolid(xMin - 1, floor + 1)) depths[i] = Mathf.Min(depths[i], Mathf.Max(0, i - PoolBank));
                if (!IsSolid(xMax, floor + 1)) depths[i] = Mathf.Min(depths[i], Mathf.Max(0, depths.Length - 1 - i - PoolBank));
            }

            for (int i = 1; i < depths.Length; i++)
                if (!isWall[i - 1]) depths[i] = Mathf.Min(depths[i], depths[i - 1] + 1);
            for (int i = depths.Length - 2; i >= 0; i--)
                if (!isWall[i + 1]) depths[i] = Mathf.Min(depths[i], depths[i + 1] + 1);
            return depths;
        }

        private bool IsNearDrop(int x, int floor)
        {
            for (int near = x - PoolBank; near <= x + PoolBank; near++)
                if (!IsSolid(near, floor)) return true;
            return false;
        }

        private int GetThickness(int x, int floor)
        {
            int thickness = 0;
            while (thickness < MaxPoolDepth + PoolBed && IsSolid(x, floor - thickness)) thickness++;
            return thickness;
        }

        private void DigPool(int xMin, int floor, int[] depths, int start, int end)
        {
            for (int i = start; i < end; i++)
                for (int y = 0; y < depths[i]; y++)
                    Keep(xMin + i - start, floor - y);
            _pools.Add(new RectInt(xMin, floor, end - start, 1));
        }

        /// <summary>웅덩이 왼쪽 물가부터 오른쪽 물가까지 한 점마다 잰 땅 표면의 높이</summary>
        public float[] GetPoolFloors(RectInt pool)
        {
            float[] floors = new float[pool.width + 2];
            for (int i = 0; i < floors.Length; i++)
            {
                int y = pool.y;
                while (!IsSolid(pool.xMin - 1 + i, y)) y--;
                floors[i] = y + SurfaceOffset;
            }

            // 벽 쪽 끝은 비탈이 아니라 수직이다
            if (IsPoolWall(pool.xMin - 1, pool.y)) floors[0] = floors[1];
            if (IsPoolWall(pool.xMax, pool.y)) floors[^1] = floors[^2];
            return floors;
        }

        /// <summary>웅덩이 끝 점이 물가가 아니라 벽인지</summary>
        public bool IsPoolWall(int x, int floor) => IsSolid(x, floor + 1);

        #endregion

        #region Decorate

        /// <summary>아래층에서 올라올 수 있게 좌우로 엇갈린 바위 턱을 놓는다.</summary>
        private void AddSteps(Vector2Int cell)
        {
            int left = GetHoleX(cell);
            int right = left + HoleWidth - 1;
            int upperFloor = GetFloor(cell);
            // 마지막 턱이 방 가운데 쪽에 오게 해서 위층 바닥으로 바로 올라설 수 있게 한다
            bool isLeft = left == cell.x * CellWidth + LeftHole;

            for (int y = upperFloor - CellHeight + StepHeight; y < upperFloor; y += StepHeight)
            {
                int width = StepWidth + _random.Next(2);
                int outward = isLeft ? -1 : 1;
                int inner = isLeft ? left + width - 1 : right - width + 1;
                int outer = isLeft ? left : right;

                // 벽이 가까우면 벽에서 튀어나온 턱으로 만든다
                int reach = 1;
                while (reach <= 5 && !IsSolid(outer + outward * reach, y)) reach++;
                if (reach <= 5) outer += outward * (reach - 1);

                AddRock(Mathf.Min(inner, outer), Mathf.Max(inner, outer), y);
                isLeft = !isLeft;
            }
        }

        /// <summary>윗면은 평평하고 아래는 가운데만 두꺼운 바위</summary>
        private void AddRock(int xMin, int xMax, int y)
        {
            Fill(new RectInt(xMin, y, xMax - xMin + 1, 1), true);
            Fill(new RectInt(xMin + 1, y - 1, Mathf.Max(0, xMax - xMin - 1), 1), true);
        }

        private void Decorate(MapRoom room)
        {
            _random = _randoms[room.Zone];
            if (room.IsBossRoom)
            {
                AddArenaPlatforms(room);
                return;
            }

            foreach (Vector2Int cell in room.Cells.allPositionsWithin)
            {
                int left = cell.x * CellWidth;
                int floor = GetFloor(cell);

                for (int i = 0; i < 4; i++)
                    TryAddStalactite(left + _random.Next(4, CellWidth - 4), floor + CellHeight / 2);

                if (room.Type != RoomType.Normal) continue;

                for (int i = 0; i < 8; i++)
                    TryAddPlatform(left + _random.Next(4, 18), floor + _random.Next(4, 14), _random.Next(4, 8));
            }
        }

        /// <summary>같은 층의 바닥을 한 번에 다듬어서 언덕이 통로를 지나 옆방까지 이어지게 한다.</summary>
        private void RaiseRoomGrounds(MapLayout layout)
        {
            HashSet<int> rows = new();
            foreach (MapRoom room in layout.Rooms)
                for (int cellY = room.Cells.yMin; cellY < room.Cells.yMax; cellY++)
                    rows.Add(cellY);

            // 보스방 바닥은 평평하게 둔다
            foreach (MapRoom room in layout.Rooms)
            {
                if (!room.IsBossRoom) continue;
                RectInt points = GetPoints(room.Cells);
                for (int x = points.xMin; x < points.xMax; x++)
                    if (!IsSolid(x, points.yMin + Wall)) Keep(x, points.yMin + Wall);
            }

            foreach (int cellY in rows)
                RaiseGround(Bounds.xMin, Bounds.xMax, cellY * CellHeight + Wall - 1);
        }

        /// <summary>바닥에 완만한 언덕을 만든다. 비워 둘 곳에 가까울수록 낮아진다.</summary>
        private void RaiseGround(int xMin, int xMax, int floor)
        {
            int[] heights = new int[xMax - xMin];
            for (int i = 0; i < heights.Length; i++)
                heights[i] = GetHillHeight(xMin + i, floor);

            // 옆 칸과 한 칸 넘게 차이 나지 않게 깎아서 걸어 오를 수 있는 비탈로 만든다
            for (int i = 1; i < heights.Length; i++)
                heights[i] = Mathf.Min(heights[i], heights[i - 1] + 1);
            for (int i = heights.Length - 2; i >= 0; i--)
                heights[i] = Mathf.Min(heights[i], heights[i + 1] + 1);
            // 한 점짜리 뾰족한 꼭대기는 없앤다
            for (int i = 1; i < heights.Length - 1; i++)
                if (heights[i] > heights[i - 1] && heights[i] > heights[i + 1]) heights[i]--;

            for (int i = 0; i < heights.Length; i++)
                for (int y = 1; y <= heights[i]; y++)
                    Set(xMin + i, floor + y, true);
        }

        private int GetHillHeight(int x, int floor)
        {
            for (int near = x - 2; near <= x + 2; near++)
                if (!IsSolid(near, floor) || IsKept(near, floor + 1)) return 0;

            int height = Mathf.RoundToInt(Mathf.Clamp01(Noise(x, floor) * 2f - 0.55f) * MaxHill);
            if (IsSolid(x, floor + 1)) return height;

            // 언덕 위로 플레이어와 적이 지나갈 높이를 남긴다
            int space = 1;
            while (space < MaxHill + Headroom && !IsSolid(x, floor + 1 + space)) space++;
            return Mathf.Clamp(height, 0, Mathf.Max(0, space - Headroom));
        }

        private void TryAddStalactite(int x, int fromY)
        {
            if (IsSolid(x, fromY)) return;

            int ceiling = fromY;
            while (ceiling < fromY + CellHeight && !IsSolid(x, ceiling)) ceiling++;

            int length = _random.Next(2, 5);
            RectInt space = new(x - 3, ceiling - length - 4, 7, length + 2);
            if (HasKept(space)) return;
            for (int y = ceiling - length - 4; y < ceiling - length; y++)
                if (IsSolid(x, y)) return;

            // 뿌리는 넓고 끝은 뾰족하게
            for (int i = -1; i < length; i++)
            {
                int half = i < length / 2 ? 1 : 0;
                Fill(new RectInt(x - half, ceiling - 1 - i, half * 2 + 1, 1), true);
            }
        }

        private void AddArenaPlatforms(MapRoom room)
        {
            RectInt points = GetPoints(room.Cells);
            int floor = points.y + Wall - 1;
            int center = points.x + points.width / 2;

            // 가운데에서 바깥으로 갈수록 낮아졌다 높아지기를 반복한다
            int[] heights = { 11, 7, 4 };
            AddRock(center - 3, center + 2, floor + heights[0]);
            for (int i = 1; points.width / 2 - i * 8 > 6; i++)
            {
                int y = floor + heights[i % heights.Length];
                AddRock(center - i * 8 - 2 - _random.Next(2), center - i * 8 + 1 + _random.Next(2), y);
                AddRock(center + i * 8 - 2 - _random.Next(2), center + i * 8 + 1 + _random.Next(2), y);
            }
        }

        private void TryAddPlatform(int x, int y, int width)
        {
            RectInt space = new(x - 2, y - 4, width + 4, 7);
            if (HasKept(space)) return;
            foreach (Vector2Int point in space.allPositionsWithin)
                if (IsSolid(point.x, point.y)) return;

            AddRock(x, x + width - 1, y);
        }

        private bool HasKept(RectInt area)
        {
            foreach (Vector2Int point in area.allPositionsWithin)
                if (IsKept(point.x, point.y)) return true;
            return false;
        }

        #endregion

        #region Clean up

        /// <summary>벽에서 한 점만 튀어나온 가시를 없앤다.</summary>
        private void RemoveSpikes()
        {
            for (int pass = 0; pass < 2; pass++)
            {
                List<Vector2Int> spikes = new();
                foreach (Vector2Int point in Bounds.allPositionsWithin)
                {
                    if (!IsSolid(point.x, point.y)) continue;

                    int count = 0;
                    if (IsSolid(point.x - 1, point.y)) count++;
                    if (IsSolid(point.x + 1, point.y)) count++;
                    if (IsSolid(point.x, point.y - 1)) count++;
                    if (IsSolid(point.x, point.y + 1)) count++;
                    if (count < 2 && point.x > Bounds.xMin && point.x < Bounds.xMax - 1) spikes.Add(point);
                }

                foreach (Vector2Int point in spikes)
                    Set(point.x, point.y, false);
            }
        }

        /// <summary>바위 속에 갇혀 갈 수 없는 빈칸을 메운다.</summary>
        private void FillEnclosed(Vector2Int start)
        {
            bool[,] isOpen = new bool[Bounds.width, Bounds.height];
            Stack<Vector2Int> stack = new();
            stack.Push(start);

            while (stack.Count > 0)
            {
                Vector2Int point = stack.Pop();
                if (!Bounds.Contains(point) || IsSolid(point.x, point.y)) continue;

                ref bool visited = ref isOpen[point.x - Bounds.x, point.y - Bounds.y];
                if (visited) continue;
                visited = true;

                stack.Push(point + Vector2Int.left);
                stack.Push(point + Vector2Int.right);
                stack.Push(point + Vector2Int.up);
                stack.Push(point + Vector2Int.down);
            }

            for (int x = 0; x < Bounds.width; x++)
                for (int y = 0; y < Bounds.height; y++)
                    _solid[x, y] = !isOpen[x, y];
        }

        /// <summary>한 점짜리 틈은 룰타일이 메워서 그리므로 데이터도 똑같이 메운다.</summary>
        private void CloseNarrowGaps()
        {
            List<Vector2Int> gaps = new();
            foreach (Vector2Int point in Bounds.allPositionsWithin)
            {
                int x = point.x, y = point.y;
                if (!IsSolid(x, y) && TouchesSolid(x, y) && TouchesSolid(x - 1, y)
                    && TouchesSolid(x, y - 1) && TouchesSolid(x - 1, y - 1))
                    gaps.Add(point);
            }

            foreach (Vector2Int point in gaps)
                Set(point.x, point.y, true);
        }

        #endregion

        /// <summary>충돌을 맡는 타일맵은 지하 타일로 채우고, 그 위에 겹친 타일맵에 지상 타일을 그린다.</summary>
        public void Paint(Tilemap tilemap, TileBase caveTile, Tilemap surfaceMap, TileBase surfaceTile)
        {
            // 한 줄 더 내려 칠해야 맨 아래에 테두리가 생기지 않는다
            int fadeEnd = SurfaceY - SurfaceDepth - SurfaceFade;
            Fill(tilemap, caveTile, Bounds.y - 1);
            Fill(surfaceMap, surfaceTile, fadeEnd - 1);

            for (int y = fadeEnd - 1; y < Bounds.yMax; y++)
            {
                float alpha = Mathf.Clamp01((y - fadeEnd) / (float)SurfaceFade);
                Color surfaceColor = new(1f, 1f, 1f, alpha);
                for (int x = Bounds.x - 1; x < Bounds.xMax; x++)
                {
                    Vector3Int position = new(x, y);
                    surfaceMap.SetColor(position, surfaceColor);
                    if (alpha >= 1f) tilemap.SetColor(position, Color.clear);
                }
            }
        }

        /// <summary>들어오는 구역의 타일 위에 이 구역의 타일을 겹쳐 그린다. 경계에서는 서서히 바뀐다.</summary>
        public void PaintZone(Tilemap ground, Tilemap overlay, int zone)
        {
            // 이보다 위는 지상 타일이 완전히 가린다
            int top = SurfaceY - SurfaceDepth + 2;
            BoundsInt area = new(Bounds.x - 1, Bounds.y - 1, 0, Bounds.width + 1, top - Bounds.y + 1, 1);
            TileBase[] tiles = new TileBase[area.size.x * area.size.y];
            float[] weights = new float[tiles.Length];

            for (int i = 0; i < tiles.Length; i++)
            {
                int x = area.x + i % area.size.x, y = area.y + i / area.size.x;
                if (!NeedsTile(x, y)) continue;

                // 옅은 쪽 끝에 테두리가 보이지 않게 조금 더 넓게 깐다
                weights[i] = GetZoneWeight(zone, x + 0.5f, y + 0.5f);
                float cover = GetCover(zone, x + 0.5f, y + 0.5f);
                if (weights[i] > -0.2f && cover < 1.2f) tiles[i] = _zones[zone].tile;
                if (cover >= 1f) weights[i] = 0f;
            }

            overlay.SetTilesBlock(area, tiles);
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] == null) continue;
                Vector3Int position = new(area.x + i % area.size.x, area.y + i / area.size.x);
                overlay.SetColor(position, new Color(1f, 1f, 1f, Mathf.Clamp01(weights[i])));
                if (weights[i] >= 1f) ground.SetColor(position, Color.clear);
            }
        }

        // 이 구역에서 들어가는 구역의 타일이 위를 가리는 정도. 1부터는 완전히 가린다
        private float GetCover(int zone, float x, float y)
        {
            float cover = 0f;
            for (int i = zone + 1; i < _zones.Count; i++)
                if (IsEntered(i, zone)) cover = Mathf.Max(cover, GetZoneWeight(i, x, y));
            return cover;
        }

        // zone에서 inner로 들어가는지. 이때는 inner가 위에서 옅어지고 zone은 그 밑에 그대로 깔린다
        private bool IsEntered(int inner, int zone) => inner > zone && _zones[inner].entryZone == zone;

        // 1이면 이 구역 타일만, 0이면 다른 구역 타일만 보인다
        private float GetZoneWeight(int zone, float x, float y)
        {
            float other = float.MaxValue;
            for (int i = 0; i < _zones.Count; i++)
                if (i != zone && !IsEntered(i, zone)) other = Mathf.Min(other, GetZoneDistance(i, x, y));

            float wobble = (Noise(x, y) - 0.5f) * ZoneWobble;
            return 0.5f + (other - GetZoneDistance(zone, x, y) + wobble) / (ZoneFade * 2f);
        }

        private void Fill(Tilemap tilemap, TileBase tile, int bottom)
        {
            BoundsInt area = new(Bounds.x - 1, bottom, 0, Bounds.width + 1, Bounds.yMax - bottom, 1);
            TileBase[] tiles = new TileBase[area.size.x * area.size.y];

            for (int y = 0; y < area.size.y; y++)
                for (int x = 0; x < area.size.x; x++)
                    if (NeedsTile(area.x + x, area.y + y))
                        tiles[y * area.size.x + x] = tile;

            tilemap.SetTilesBlock(area, tiles);
        }

        private bool NeedsTile(int x, int y)
        {
            if (!TouchesSolid(x, y)) return false;
            float depth = Mathf.Min(Mathf.Min(GetDepth(x, y), GetDepth(x + 1, y)),
                Mathf.Min(GetDepth(x, y + 1), GetDepth(x + 1, y + 1)));
            return depth <= PaintDepth;
        }

        // 왼쪽 아래와 오른쪽 위에서 한 번씩 훑는다
        private float[] CreateDepths()
        {
            const float diagonal = 1.4142f;
            int width = Bounds.width, height = Bounds.height;
            float[] depths = new float[width * height];

            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    depths[y * width + x] = _solid[x, y] ? float.MaxValue : 0f;

            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Relax(x, y, x - 1, y, 1f);
                    Relax(x, y, x, y - 1, 1f);
                    Relax(x, y, x - 1, y - 1, diagonal);
                    Relax(x, y, x + 1, y - 1, diagonal);
                }

            for (int y = height - 1; y >= 0; y--)
                for (int x = width - 1; x >= 0; x--)
                {
                    Relax(x, y, x + 1, y, 1f);
                    Relax(x, y, x, y + 1, 1f);
                    Relax(x, y, x + 1, y + 1, diagonal);
                    Relax(x, y, x - 1, y + 1, diagonal);
                }

            return depths;

            void Relax(int x, int y, int fromX, int fromY, float distance)
            {
                if (fromX < 0 || fromY < 0 || fromX >= width || fromY >= height) return;
                int index = y * width + x;
                depths[index] = Mathf.Min(depths[index], depths[fromY * width + fromX] + distance);
            }
        }

        // 타일 (x, y)의 네 모서리 가운데 땅이 있는지
        private bool TouchesSolid(int x, int y) =>
            IsSolid(x, y) || IsSolid(x + 1, y) || IsSolid(x, y + 1) || IsSolid(x + 1, y + 1);
    }
}
