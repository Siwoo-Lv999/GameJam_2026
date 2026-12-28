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
        // 이단 점프로 오를 수 있는 간격
        private const int StepHeight = 4;
        private const int StepWidth = 3;
        private const int MaxHill = 4;
        private const int Headroom = 4;

        private const int SideMargin = 22;
        private const int BottomMargin = 14;
        private const int DropDepth = 10;
        private const int SkyHeight = 30;

        /// <summary>땅 점이 있는 범위 (월드 좌표와 같다)</summary>
        public RectInt Bounds { get; }
        public int SurfaceY => CellHeight + DropDepth - 1;
        /// <summary>지상에서 하늘이 뚫린 가로 범위</summary>
        public RectInt SkyArea { get; }
        public RectInt StartHole { get; }

        private readonly bool[,] _solid;
        // 바위나 장식으로 막으면 안 되는 빈 곳
        private readonly bool[,] _keep;
        private readonly System.Random _random;
        private readonly Vector2 _noiseOffset;

        public MapTerrain(MapLayout layout, System.Random random)
        {
            _random = random;
            _noiseOffset = new Vector2(random.Next(1000, 9000), random.Next(1000, 9000));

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
                if (link.IsVertical) AddSteps(link.Cell);
            foreach (MapRoom room in layout.Rooms)
                for (int y = room.Cells.yMin + 1; !room.IsBossRoom && y < room.Cells.yMax; y++)
                    AddSteps(new Vector2Int(room.Cells.xMin, y));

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

        /// <summary>가로 통로의 월드 범위</summary>
        public static Rect GetDoor(MapLink link)
        {
            float x = link.Cell.x * CellWidth;
            float floor = GetFloor(link.Cell);
            return Rect.MinMaxRect(x - Wall, floor, x + Wall - 1, floor + DoorHeight + 1);
        }

        public bool IsSolid(int x, int y) => Bounds.Contains(new Vector2Int(x, y)) && _solid[x - Bounds.x, y - Bounds.y];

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
        public bool TryPickFloor(Vector2Int cell, int halfWidth, out Vector2 position)
        {
            for (int i = 0; i < 40; i++)
            {
                int x = cell.x * CellWidth + _random.Next(Wall + halfWidth + 1, CellWidth - Wall - halfWidth - 1);
                int floor = GetFloor(cell);
                int y = floor;
                while (y < floor + 4 && IsSolid(x, y + 1)) y++;

                if (!IsFlat(x, y, halfWidth)) continue;
                position = new Vector2(x, y + SurfaceOffset);
                return true;
            }

            position = default;
            return false;
        }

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

        public void Paint(Tilemap tilemap, TileBase tile)
        {
            BoundsInt area = new(Bounds.x - 1, Bounds.y - 1, 0, Bounds.width + 1, Bounds.height + 1, 1);
            TileBase[] tiles = new TileBase[area.size.x * area.size.y];

            for (int y = 0; y < area.size.y; y++)
                for (int x = 0; x < area.size.x; x++)
                    if (TouchesSolid(area.x + x, area.y + y))
                        tiles[y * area.size.x + x] = tile;

            tilemap.SetTilesBlock(area, tiles);
        }

        // 타일 (x, y)의 네 모서리 가운데 땅이 있는지
        private bool TouchesSolid(int x, int y) =>
            IsSolid(x, y) || IsSolid(x + 1, y) || IsSolid(x, y + 1) || IsSolid(x + 1, y + 1);
    }
}
