using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 씬에 깔린 타일을 보고 맵 화면에 쓸 그림을 그린다. 동굴을 구역 색으로 염색한 세포처럼 칠하고 굵은 먹선을 두른다.
    /// 처음에는 비어 있고 Reveal로 드러낸 곳만 보인다.
    /// </summary>
    public class MapPicture
    {
        // 타일 한 칸을 그리는 픽셀 수
        private const int Scale = 2;
        private const int Margin = 6;
        // 지상은 이 높이까지 그리면서 위로 갈수록 흐려진다
        private const int SkyHeight = 24;
        private const int SkyFade = 12;

        // 이보다 작은 바위는 발판이다. 그리면 지저분해서 지운다
        private const int MinRockSize = 60;
        // 손으로 그린 선처럼 흔들리는 폭과 간격 (칸)
        private const float Wobble = 1.1f;
        private const float WobbleSize = 5f;

        // 드러낸 범위 바깥으로 이만큼은 또렷하고(벽 두께), 그다음부터 흐려져 사라진다 (칸)
        private const float RevealMargin = 1.2f;
        private const float RevealFade = 2.5f;

        private static readonly Color Ink = new(0.04f, 0.04f, 0.07f);

        public Texture2D Texture { get; }
        /// <summary>그림이 담은 월드 범위</summary>
        public Rect World { get; }

        // 다 드러났을 때의 그림
        private readonly Color32[] _full;
        private readonly Color32[] _shown;
        private bool _isChanged = true;

        public MapPicture(Tilemap tilemap, IReadOnlyList<MapArea> areas, IReadOnlyList<MapZone> zones)
        {
            RectInt cells = GetCells(tilemap, areas);
            Vector3 corner = tilemap.CellToWorld(new Vector3Int(cells.x, cells.y));
            World = new Rect(corner.x, corner.y, cells.width, cells.height);
            Texture = new Texture2D(cells.width * Scale, cells.height * Scale, TextureFormat.RGBA32, false)
            {
                name = "Map Picture",
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            _full = Draw(tilemap, areas, zones, cells, World);
            _shown = new Color32[_full.Length];
        }

        /// <summary>월드 범위 area를 드러낸다. Apply를 불러야 화면에 나온다.</summary>
        public void Reveal(Rect area)
        {
            const float reach = RevealMargin + RevealFade;
            int xMin = Mathf.Max(Mathf.FloorToInt((area.xMin - reach - World.x) * Scale), 0);
            int yMin = Mathf.Max(Mathf.FloorToInt((area.yMin - reach - World.y) * Scale), 0);
            int xMax = Mathf.Min(Mathf.CeilToInt((area.xMax + reach - World.x) * Scale), Texture.width);
            int yMax = Mathf.Min(Mathf.CeilToInt((area.yMax + reach - World.y) * Scale), Texture.height);

            for (int y = yMin; y < yMax; y++)
            {
                float worldY = World.y + (y + 0.5f) / Scale;
                float distanceY = Mathf.Max(area.yMin - worldY, worldY - area.yMax, 0f);
                for (int x = xMin; x < xMax; x++)
                {
                    float worldX = World.x + (x + 0.5f) / Scale;
                    float distanceX = Mathf.Max(area.xMin - worldX, worldX - area.xMax, 0f);
                    float distance = Mathf.Sqrt(distanceX * distanceX + distanceY * distanceY);

                    int pixel = y * Texture.width + x;
                    Color32 color = _full[pixel];
                    color.a = (byte)(color.a * Mathf.Clamp01((reach - distance) / RevealFade));
                    if (color.a > _shown[pixel].a) _shown[pixel] = color;
                }
            }
            _isChanged = true;
        }

        /// <summary>새로 드러낸 곳을 텍스처에 옮긴다.</summary>
        public void Apply()
        {
            if (!_isChanged) return;
            _isChanged = false;
            Texture.SetPixels32(_shown);
            Texture.Apply(false);
        }

        private static Color32[] Draw(Tilemap tilemap, IReadOnlyList<MapArea> areas, IReadOnlyList<MapZone> zones, RectInt cells, Rect world)
        {
            bool[] isOpen = FindOpenCells(tilemap, areas, cells);
            FillSmallRocks(isOpen, cells.width);
            float[] open = Blur(isOpen.Select(value => value ? 1f : 0f).ToArray(), cells.width, cells.height);
            // 더 넓게 번진 값으로 벽에서 떨어진 정도를 안다
            float[] wide = Blur(Blur(open, cells.width, cells.height), cells.width, cells.height);
            Color[] colors = GetZoneColors(zones, world, cells);

            int width = cells.width * Scale;
            int height = cells.height * Scale;
            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float cellY = (y + 0.5f) / Scale - 0.5f;
                float fade = Mathf.Clamp01((cells.height - cellY) / SkyFade);
                for (int x = 0; x < width; x++)
                {
                    float cellX = (x + 0.5f) / Scale - 0.5f;
                    float wobbleX = cellX + (Mathf.PerlinNoise(cellX / WobbleSize, cellY / WobbleSize) - 0.5f) * Wobble;
                    float wobbleY = cellY + (Mathf.PerlinNoise(cellY / WobbleSize + 50f, cellX / WobbleSize) - 0.5f) * Wobble;
                    float value = Sample(open, cells, wobbleX, wobbleY);
                    float depth = Sample(wide, cells, wobbleX, wobbleY);

                    // 먹선은 동굴 바깥쪽으로 두른다
                    float alpha = Mathf.Clamp01((depth - 0.05f) * 12f) * fade;
                    if (alpha <= 0f) continue;

                    int cell = Mathf.RoundToInt(cellY) * cells.width + Mathf.RoundToInt(cellX);
                    Color zone = colors[Mathf.Clamp(cell, 0, colors.Length - 1)];
                    // 벽을 따라 진한 막이 있고 속은 옅다
                    Color membrane = Color.Lerp(zone, Ink, 0.22f);
                    Color inside = Color.Lerp(membrane, Color.Lerp(zone, Color.white, 0.35f), Mathf.Clamp01((depth - 0.8f) * 8f));
                    Color color = Color.Lerp(Ink, inside, Mathf.Clamp01((value - 0.5f) * 5f + 0.5f));
                    color.a = alpha;
                    pixels[y * width + x] = color;
                }
            }

            return pixels;
        }

        private static RectInt GetCells(Tilemap tilemap, IReadOnlyList<MapArea> areas)
        {
            Rect bounds = areas[0].inside;
            foreach (MapArea area in areas)
                bounds = Rect.MinMaxRect(
                    Mathf.Min(bounds.xMin, area.inside.xMin), Mathf.Min(bounds.yMin, area.inside.yMin),
                    Mathf.Max(bounds.xMax, area.inside.xMax), Mathf.Max(bounds.yMax, area.inside.yMax));

            Vector3Int min = tilemap.WorldToCell(bounds.min);
            Vector3Int max = tilemap.WorldToCell(bounds.max);
            RectInt cells = new();
            cells.SetMinMax(new Vector2Int(min.x - Margin, min.y - Margin), new Vector2Int(max.x + Margin, max.y + SkyHeight));
            return cells;
        }

        // 바위 속 깊은 곳에도 타일이 없으므로, 입구에서부터 이어진 빈칸만 동굴로 본다
        private static bool[] FindOpenCells(Tilemap tilemap, IReadOnlyList<MapArea> areas, RectInt cells)
        {
            int width = cells.width;
            TileBase[] tiles = tilemap.GetTilesBlock(new BoundsInt(cells.x, cells.y, 0, width, cells.height, 1));
            bool[] isOpen = new bool[tiles.Length];
            Stack<int> next = new();

            // 다른 방의 가운데는 바위 속일 수 있다. 입구는 구멍 바로 아래라 늘 비어 있고 모든 방과 이어진다
            Vector3Int center = tilemap.WorldToCell(areas.First(area => area.type == RoomType.Entrance).inside.center);
            Visit((center.y - cells.y) * width + center.x - cells.x);

            while (next.Count > 0)
            {
                int cell = next.Pop();
                int x = cell % width;
                if (x > 0) Visit(cell - 1);
                if (x < width - 1) Visit(cell + 1);
                Visit(cell - width);
                Visit(cell + width);
            }

            return isOpen;

            void Visit(int cell)
            {
                if (cell < 0 || cell >= tiles.Length || isOpen[cell] || tiles[cell] != null) return;
                isOpen[cell] = true;
                next.Push(cell);
            }
        }

        private static void FillSmallRocks(bool[] isOpen, int width)
        {
            bool[] isVisited = new bool[isOpen.Length];
            List<int> rock = new();
            for (int start = 0; start < isOpen.Length; start++)
            {
                rock.Clear();
                Visit(start);
                for (int i = 0; i < rock.Count; i++)
                {
                    int x = rock[i] % width;
                    if (x > 0) Visit(rock[i] - 1);
                    if (x < width - 1) Visit(rock[i] + 1);
                    Visit(rock[i] - width);
                    Visit(rock[i] + width);
                }

                if (rock.Count < MinRockSize)
                    foreach (int cell in rock)
                        isOpen[cell] = true;
            }

            void Visit(int cell)
            {
                if (cell < 0 || cell >= isOpen.Length || isOpen[cell] || isVisited[cell]) return;
                isVisited[cell] = true;
                rock.Add(cell);
            }
        }

        // 계단처럼 각진 벽을 둥글게 한다
        private static float[] Blur(float[] values, int width, int height)
        {
            float[] result = new float[values.Length];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float sum = 0f;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        sum += values[Mathf.Clamp(y + dy, 0, height - 1) * width + Mathf.Clamp(x + dx, 0, width - 1)];
                    result[y * width + x] = sum / 9f;
                }
            }
            return result;
        }

        private static Color[] GetZoneColors(IReadOnlyList<MapZone> zones, Rect world, RectInt cells)
        {
            Color[] colors = new Color[cells.width * cells.height];
            for (int i = 0; i < colors.Length; i++)
            {
                float x = world.x + i % cells.width + 0.5f;
                float y = world.y + i / cells.width + 0.5f;
                int nearest = 0;
                float nearestDistance = float.MaxValue;
                for (int zone = 0; zone < zones.Count; zone++)
                {
                    float distance = MapTerrain.GetZoneDistance(zones[zone], x, y);
                    if (distance >= nearestDistance) continue;
                    nearestDistance = distance;
                    nearest = zone;
                }
                colors[i] = zones[nearest].glowColor;
            }
            return colors;
        }

        private static float Sample(float[] values, RectInt cells, float x, float y)
        {
            int left = Mathf.Clamp(Mathf.FloorToInt(x), 0, cells.width - 2);
            int bottom = Mathf.Clamp(Mathf.FloorToInt(y), 0, cells.height - 2);
            int i = bottom * cells.width + left;
            float lower = Mathf.Lerp(values[i], values[i + 1], x - left);
            float upper = Mathf.Lerp(values[i + cells.width], values[i + cells.width + 1], x - left);
            return Mathf.Lerp(lower, upper, y - bottom);
        }
    }
}
