using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 만들어진 땅에 장식을 깔고 벽 안쪽을 어둡게 덮는다. 모두 보이기만 하고 충돌은 없다.
    /// </summary>
    public class MapDecorator : MonoBehaviour
    {
        // 땅 타일을 기준으로 한 그리는 순서. +1은 구역 타일, +2는 지상 타일이다
        private const int BackOrder = -1;
        private const int ShadeOrder = 3;
        private const int FrontOrder = 4;
        // 플레이어와 적보다 앞에 그려서 물에 잠겨 보이게 한다
        private const int WaterOrder = 11;
        private const float WaterGap = 0.2f;
        private const float PatchScale = 0.09f;

        [SerializeField] private MapDecorationSO settings;

        private IReadOnlyList<MapZone> _zones;
        private System.Random[] _randoms;
        // 지금 장식을 놓는 구역의 난수
        private System.Random _random;

        public void Decorate(MapTerrain terrain, MapLayout layout, TilemapRenderer ground,
            IReadOnlyList<MapZone> zones, Transform player, Transform map)
        {
            // 장식을 바꿔도 같은 시드의 맵과 적 위치가 달라지지 않게 난수를 따로 쓴다
            _zones = zones;
            _randoms = new System.Random[zones.Count];
            for (int i = 0; i < zones.Count; i++)
                _randoms[i] = new System.Random(zones[i].seed);

            Transform parent = new GameObject("Decorations").transform;
            parent.SetParent(map, false);

            foreach (DecorationGroup group in settings.groups)
                if (group.sprites.Length > 0)
                    Place(group, terrain, layout, ground, parent);

            PlaceSurface(terrain, ground, map);
            PlaceGlows(terrain, layout, ground, map);
            CreateShade(terrain, ground, map);
            CreateVines(terrain, ground, player, map);
            CreateWaters(terrain, ground, player, map);
        }

        #region Decoration

        private void Place(DecorationGroup group, MapTerrain terrain, MapLayout layout, TilemapRenderer ground, Transform parent)
        {
            RectInt bounds = terrain.Bounds;
            // 장식이 고르게 퍼지지 않고 군데군데 몰리게 한다
            Vector2 patch = new(_randoms[0].Next(1000, 9000), _randoms[0].Next(1000, 9000));

            for (int y = bounds.yMin; y < MapTerrain.UndergroundTop; y++)
            {
                int nextX = bounds.xMin;
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    if (x < nextX || !CanPlace(group, terrain, x, y)) continue;

                    int zone = terrain.GetZone(x, y);
                    _random = _randoms[zone];
                    float density = Mathf.Clamp01(Mathf.PerlinNoise(x * PatchScale + patch.x, y * PatchScale + patch.y) * 2f);
                    if (_random.NextDouble() >= group.chance * density) continue;
                    if (group.avoidRest && IsNearRest(layout, x, y)) continue;

                    Create(group, x, y, ground, parent).color = _zones[zone].decorationTint;
                    nextX = x + group.spacing;
                }
            }
        }

        /// <summary>지상 땅 위에 장식을 놓는다. 시작 구멍과 휴식 지점은 비운다.</summary>
        private void PlaceSurface(MapTerrain terrain, TilemapRenderer ground, Transform map)
        {
            Transform parent = new GameObject("SurfaceDecorations").transform;
            parent.SetParent(map, false);

            // 지하 장식의 자리가 달라지지 않게 난수를 따로 쓴다
            _random = new System.Random(_zones[0].seed / 2 + 7);
            HashSet<int> used = new();
            foreach (DecorationGroup group in settings.surfaceGroups)
            {
                if (group.sprites.Length == 0) continue;
                for (int x = terrain.SkyArea.xMin; x < terrain.SkyArea.xMax; x++)
                {
                    int y = Mathf.RoundToInt(terrain.GetSurfaceHeight(x) - MapTerrain.SurfaceOffset);
                    if (!CanPlace(group, terrain, x, y) || IsSurfaceKept(terrain, x, group.halfWidth)) continue;
                    if (!group.inFront && IsUsed(x, group.halfWidth)) continue;
                    if (_random.NextDouble() >= group.chance) continue;

                    Create(group, x, y, ground, parent);
                    for (int near = x - group.halfWidth; !group.inFront && near <= x + group.halfWidth; near++)
                        used.Add(near);
                    x += group.spacing - 1;
                }
            }

            bool IsUsed(int x, int halfWidth)
            {
                for (int near = x - halfWidth; near <= x + halfWidth; near++)
                    if (used.Contains(near)) return true;
                return false;
            }
        }

        private static bool IsSurfaceKept(MapTerrain terrain, int x, int halfWidth)
        {
            float rest = terrain.SurfaceRest.x;
            bool isNearHole = x + halfWidth >= terrain.StartHole.xMin - 1 && x - halfWidth <= terrain.StartHole.xMax + 1;
            bool isNearRest = x + halfWidth >= rest - 2f && x - halfWidth <= rest + 3f;
            return isNearHole || isNearRest;
        }

        /// <summary>스스로 빛나는 장식과 조명을 서로 떨어뜨려 놓는다.</summary>
        private void PlaceGlows(MapTerrain terrain, MapLayout layout, TilemapRenderer ground, Transform map)
        {
            DecorationGroup group = settings.glow;
            if (group.sprites.Length == 0) return;

            Transform parent = new GameObject("Glows").transform;
            parent.SetParent(map, false);

            List<Vector2Int>[] spots = new List<Vector2Int>[_zones.Count];
            for (int zone = 0; zone < spots.Length; zone++)
                spots[zone] = new List<Vector2Int>();

            RectInt bounds = terrain.Bounds;
            for (int y = bounds.yMin; y < MapTerrain.UndergroundTop; y++)
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                    if (CanPlace(group, terrain, x, y) && !(group.avoidRest && IsNearRest(layout, x, y)))
                        spots[terrain.GetZone(x, y)].Add(new Vector2Int(x, y));

            List<Vector2Int> used = new();
            for (int zone = 0; zone < spots.Length; zone++)
            {
                // 덩굴과 다른 장식의 자리가 달라지지 않게 난수를 따로 쓴다
                _random = new System.Random(~_zones[zone].seed);
                List<Vector2Int> left = spots[zone];
                while (left.Count > 0)
                {
                    int index = _random.Next(left.Count);
                    Vector2Int spot = left[index];
                    left[index] = left[^1];
                    left.RemoveAt(left.Count - 1);

                    if (_random.NextDouble() >= group.chance) continue;
                    if (used.Exists(other => (other - spot).sqrMagnitude < group.spacing * group.spacing)) continue;

                    used.Add(spot);
                    CreateGlow(spot, _zones[zone].glowColor, ground, parent);
                }
            }
        }

        private void CreateGlow(Vector2Int spot, Color color, TilemapRenderer ground, Transform parent)
        {
            SpriteRenderer glow = Create(settings.glow, spot.x, spot.y, ground, parent);
            glow.sharedMaterial = settings.glowMaterial;
            glow.color = color;

            Light2D glowLight = Instantiate(settings.glowLight, glow.transform);
            glowLight.name = settings.glowLight.name;
            glowLight.color = color;
        }

        private static bool CanPlace(DecorationGroup group, MapTerrain terrain, int x, int y)
        {
            if (!terrain.IsSolid(x, y)) return false;

            int up = group.onCeiling ? -1 : 1;
            for (int dx = -group.halfWidth; dx <= group.halfWidth; dx++)
            {
                if (!terrain.IsSolid(x + dx, y)) return false;
                for (int dy = 1; dy <= group.space; dy++)
                    if (terrain.IsSolid(x + dx, y + up * dy) || !terrain.Contains(x + dx, y + up * dy)) return false;
            }

            return true;
        }

        private static bool IsNearRest(MapLayout layout, int x, int y)
        {
            foreach (MapRoom room in layout.Rooms)
            {
                if (room.Type != RoomType.Rest) continue;
                Vector2 offset = new Vector2(x, y) - MapTerrain.GetCellFloor(room.Cells.position);
                if (Mathf.Abs(offset.x) < 4f && Mathf.Abs(offset.y) < 2f) return true;
            }

            return false;
        }

        private SpriteRenderer Create(DecorationGroup group, int x, int y, TilemapRenderer ground, Transform parent)
        {
            Sprite sprite = group.sprites[_random.Next(group.sprites.Length)];
            float side = group.onCeiling ? -1f : 1f;

            SpriteRenderer decoration = CreateRenderer(group.name, sprite, ground,
                group.inFront ? FrontOrder : BackOrder, parent);
            decoration.flipX = _random.Next(2) == 0;
            decoration.transform.position = new Vector3(x + Range(-0.3f, 0.3f), y + side * MapTerrain.SurfaceOffset);
            decoration.transform.localScale = Vector3.one * Range(group.scale.x, group.scale.y);
            return decoration;
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)_random.NextDouble());

        #endregion

        #region Vine

        /// <summary>천장과 벽의 두 점 사이에 늘어진 덩굴을 건다. 색은 구역마다 다르다.</summary>
        private void CreateVines(MapTerrain terrain, TilemapRenderer ground, Transform player, Transform map)
        {
            MapVines vines = new GameObject("Vines").AddComponent<MapVines>();
            vines.transform.SetParent(map, false);
            vines.Setup(player);

            for (int zone = 0; zone < _zones.Count; zone++)
            {
                _random = _randoms[zone];
                List<Vector2Int> anchors = GetVineAnchors(terrain, zone, out int openCount);
                int count = Mathf.RoundToInt(openCount / settings.vineArea);
                PlaceVines(anchors, count, terrain, _zones[zone].vineColor, ground, vines);
            }
        }

        private void PlaceVines(List<Vector2Int> anchors, int count, MapTerrain terrain, Color color,
            TilemapRenderer ground, MapVines vines)
        {
            List<Vector2> used = new();
            for (int i = 0; i < count * 10 && used.Count < count * 2 && anchors.Count > 0; i++)
            {
                Vector2Int from = anchors[_random.Next(anchors.Count)];
                if (IsNearUsed(used, from)) continue;

                List<Vector2Int> ends = anchors.FindAll(to => IsVineSpan(from, to) && !IsNearUsed(used, to));
                if (ends.Count == 0) continue;

                Vector2Int end = ends[_random.Next(ends.Count)];
                Vector3[] points = GetVinePoints(from, end);
                if (!IsVineClear(terrain, points)) continue;

                used.Add(from);
                used.Add(end);
                vines.Add(CreateVine(points, color, ground, vines.transform));
            }
        }

        // 아래나 옆이 비어 있는 땅 점. 바닥에는 걸지 않는다
        private static List<Vector2Int> GetVineAnchors(MapTerrain terrain, int zone, out int openCount)
        {
            List<Vector2Int> anchors = new();
            RectInt bounds = terrain.Bounds;
            openCount = 0;

            for (int y = bounds.yMin; y < MapTerrain.UndergroundTop; y++)
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    // 표면이 아닌 땅속은 구역을 따질 필요가 없다
                    if (terrain.GetDepth(x, y) > 1f || terrain.GetZone(x, y) != zone) continue;
                    if (!terrain.IsSolid(x, y))
                    {
                        openCount++;
                        continue;
                    }

                    bool isCeiling = IsOpen(x, y - 1) && IsOpen(x, y - 2);
                    bool isWall = (IsOpen(x - 1, y) && IsOpen(x - 1, y - 1)) || (IsOpen(x + 1, y) && IsOpen(x + 1, y - 1));
                    if (isCeiling || (isWall && terrain.IsSolid(x, y + 1))) anchors.Add(new Vector2Int(x, y));
                }

            return anchors;

            bool IsOpen(int x, int y) => terrain.Contains(x, y) && !terrain.IsSolid(x, y);
        }

        private bool IsVineSpan(Vector2Int from, Vector2Int to)
        {
            int width = Mathf.Abs(to.x - from.x);
            return width >= settings.vineSpan.x && width <= settings.vineSpan.y
                && Mathf.Abs(to.y - from.y) <= width * 0.6f;
        }

        private static bool IsNearUsed(List<Vector2> used, Vector2 point)
        {
            foreach (Vector2 other in used)
                if ((other - point).sqrMagnitude < 4f) return true;
            return false;
        }

        private Vector3[] GetVinePoints(Vector2 from, Vector2 to)
        {
            float sag = Mathf.Abs(to.x - from.x) * Range(settings.vineSag.x, settings.vineSag.y);
            Vector3[] points = new Vector3[Mathf.CeilToInt(Vector2.Distance(from, to) * 2f) + 1];
            for (int i = 0; i < points.Length; i++)
            {
                float t = i / (points.Length - 1f);
                points[i] = Vector2.Lerp(from, to, t) + Vector2.down * (sag * 4f * t * (1f - t));
            }

            return points;
        }

        // 양 끝 말고는 땅에 파묻히지 않아야 한다
        private static bool IsVineClear(MapTerrain terrain, Vector3[] points)
        {
            for (int i = 3; i < points.Length - 3; i++)
            {
                int x = Mathf.RoundToInt(points[i].x), y = Mathf.RoundToInt(points[i].y);
                if (terrain.IsSolid(x, y) || !terrain.Contains(x, y)) return false;
            }

            return true;
        }

        private LineRenderer CreateVine(Vector3[] points, Color color, TilemapRenderer ground, Transform parent)
        {
            LineRenderer line = new GameObject("Vine").AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.sharedMaterial = settings.vineMaterial;
            line.sortingLayerID = ground.sortingLayerID;
            line.sortingOrder = ground.sortingOrder + BackOrder;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.numCornerVertices = 2;
            line.startColor = line.endColor = color;

            float width = Range(settings.vineWidth.x, settings.vineWidth.y);
            Texture texture = settings.vineMaterial.mainTexture;
            line.widthMultiplier = width;
            // 그림의 가로세로 비율을 지키며 되풀이한다
            line.textureMode = LineTextureMode.Tile;
            line.textureScale = new Vector2(texture.height / (texture.width * width), 1f);

            line.positionCount = points.Length;
            line.SetPositions(points);
            return line;
        }

        #endregion

        #region Water

        private void CreateWaters(MapTerrain terrain, TilemapRenderer ground, Transform player, Transform map)
        {
            Transform parent = new GameObject("Waters").transform;
            parent.SetParent(map, false);

            foreach (RectInt pool in terrain.Pools)
            {
                float[] floors = terrain.GetPoolFloors(pool);
                float surface = pool.y + MapTerrain.SurfaceOffset - WaterGap;
                for (int i = 0; i < floors.Length; i++)
                    floors[i] -= surface;

                MapWater water = new GameObject("Water").AddComponent<MapWater>();
                water.transform.SetParent(parent, false);
                water.transform.position = new Vector3(pool.xMin - 1, surface);
                water.Setup(player, _zones[terrain.GetZone(pool.xMin + pool.width / 2, pool.y)].waterColor, settings.waterSplash, settings.waterLight, floors, new Vector2(
                    terrain.IsPoolWall(pool.xMin - 1, pool.y) ? MapTerrain.SurfaceOffset : 0f,
                    terrain.IsPoolWall(pool.xMax, pool.y) ? MapTerrain.SurfaceOffset : 0f));

                MeshRenderer waterRenderer = water.GetComponent<MeshRenderer>();
                waterRenderer.sharedMaterial = settings.waterMaterial;
                waterRenderer.sortingLayerID = ground.sortingLayerID;
                waterRenderer.sortingOrder = WaterOrder;
            }
        }

        #endregion

        #region Shade

        // 점 하나를 픽셀 하나로 하는 작은 그림을 늘려서 경계가 부드러운 어둠을 만든다
        private void CreateShade(MapTerrain terrain, TilemapRenderer ground, Transform map)
        {
            RectInt bounds = terrain.Bounds;
            Color[] colors = new Color[bounds.width * bounds.height];
            for (int i = 0; i < colors.Length; i++)
            {
                float depth = terrain.GetDepth(bounds.x + i % bounds.width, bounds.y + i / bounds.width);
                Color color = settings.shadeColor;
                color.a *= Mathf.SmoothStep(0f, 1f, (depth - 1f - settings.shadeStart) / settings.shadeLength);
                // 타일이 끊기는 깊은 곳은 완전히 가린다
                color.a = Mathf.Max(color.a, Mathf.InverseLerp(MapTerrain.PaintDepth - 4f, MapTerrain.PaintDepth - 2f, depth));
                colors[i] = color;
            }

            // 파일로 만들지 않고 씬 안에 저장되게 둔다
            Texture2D texture = new(bounds.width, bounds.height, TextureFormat.RGBA32, false)
            {
                name = "WallShade",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels(colors);
            texture.Apply(false);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, bounds.width, bounds.height),
                Vector2.zero, 1f, 0, SpriteMeshType.FullRect);
            sprite.name = texture.name;

            SpriteRenderer shade = CreateRenderer("WallShade", sprite, ground, ShadeOrder, map);
            // 픽셀의 가운데가 점에 오게 한다
            shade.transform.position = new Vector3(bounds.xMin - 0.5f, bounds.yMin - 0.5f);
        }

        #endregion

        private static SpriteRenderer CreateRenderer(string objectName, Sprite sprite, TilemapRenderer ground,
            int order, Transform parent)
        {
            SpriteRenderer spriteRenderer = new GameObject(objectName).AddComponent<SpriteRenderer>();
            spriteRenderer.transform.SetParent(parent, false);
            spriteRenderer.sprite = sprite;
            spriteRenderer.sharedMaterial = ground.sharedMaterial;
            spriteRenderer.sortingLayerID = ground.sortingLayerID;
            spriteRenderer.sortingOrder = ground.sortingOrder + order;
            return spriteRenderer;
        }
    }
}
