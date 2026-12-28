using System;
using System.Collections.Generic;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 어떤 방이 어디에 놓이고 어떻게 이어지는지 정한다.
    /// 입구에서 아래로 내려가는 큰길을 만들고, 도중에 보스 갈림길(일반 방 → 휴식방 → 보스방)을 하나씩 낸다.
    /// 최종 보스방은 입구 옆 휴식방 너머에 잠겨 있어서, 보스를 모두 잡은 뒤 왔던 길을 되돌아와야 한다.
    /// </summary>
    public class MapLayout
    {
        private const int MaxAttempts = 300;

        public IReadOnlyList<MapRoom> Rooms => _rooms;
        public IReadOnlyList<MapLink> Links => _links;
        public MapRoom Entrance => _rooms[0];

        private readonly List<MapRoom> _rooms = new();
        private readonly List<MapLink> _links = new();
        private readonly Dictionary<Vector2Int, MapRoom> _roomByCell = new();
        private readonly MapSettingsSO _settings;
        private readonly System.Random _random;

        private MapLayout(MapSettingsSO settings, System.Random random)
        {
            _settings = settings;
            _random = random;
        }

        public static MapLayout Create(MapSettingsSO settings, System.Random random)
        {
            // 방이 서로 길을 막아 놓을 자리가 없어지면 처음부터 다시 한다
            for (int i = 0; i < MaxAttempts; i++)
            {
                MapLayout layout = new(settings, random);
                if (layout.TryBuild()) return layout;
            }

            throw new InvalidOperationException("맵을 만들 자리가 없다. Max Half Width를 늘리거나 방 수를 줄여야 한다.");
        }

        private bool TryBuild()
        {
            MapRoom trunk = AddRoom(RoomType.Entrance, new RectInt(0, 0, 1, 1));
            if (!TryAddBoss(trunk, RoomType.FinalBoss)) return false;

            for (int i = 0; i < _settings.bossCount; i++)
            {
                if (!TryGrowPath(ref trunk, _settings.trunkRooms, true)) return false;

                MapRoom branch = trunk;
                if (!TryGrowPath(ref branch, _settings.branchRooms, false)) return false;
                if (!TryAddBoss(branch, RoomType.Boss)) return false;
            }

            AddExtraRooms();
            AddLoops();
            return true;
        }

        private bool TryGrowPath(ref MapRoom room, Vector2Int count, bool isTrunk)
        {
            for (int i = Range(count); i > 0; i--)
            {
                room = Grow(room, RoomType.Normal, isTrunk);
                if (room == null) return false;
            }

            return true;
        }

        private bool TryAddBoss(MapRoom from, RoomType bossType)
        {
            // 입구 아래는 큰길이 내려갈 자리라서 최종 보스 쪽은 옆으로만 뻗는다
            MapRoom rest = Grow(from, RoomType.Rest, false, bossType == RoomType.FinalBoss);
            return rest != null && Grow(rest, bossType, false, true) != null;
        }

        private void AddExtraRooms()
        {
            List<MapRoom> normals = _rooms.FindAll(room => room.Type == RoomType.Normal);
            for (int i = Range(_settings.extraRooms); i > 0; i--)
            {
                MapRoom room = Grow(normals[_random.Next(normals.Count)], RoomType.Normal, false);
                if (room != null) normals.Add(room);
            }
        }

        private void AddLoops()
        {
            foreach (KeyValuePair<Vector2Int, MapRoom> pair in _roomByCell)
            {
                TryAddLoop(pair.Value, pair.Key + Vector2Int.right, false, pair.Key + Vector2Int.right);
                TryAddLoop(pair.Value, pair.Key + Vector2Int.down, true, pair.Key);
            }
        }

        private void TryAddLoop(MapRoom room, Vector2Int neighborCell, bool isVertical, Vector2Int linkCell)
        {
            if (!_roomByCell.TryGetValue(neighborCell, out MapRoom other) || other == room) return;
            if (room.Type != RoomType.Normal || other.Type != RoomType.Normal) return;
            if (room.Links.Exists(link => link.A == other || link.B == other)) return;
            if (_random.NextDouble() >= _settings.loopChance) return;

            AddLink(room, other, isVertical, linkCell);
        }

        #region Grow

        /// <summary>from 옆의 빈자리에 방을 붙인다. 자리가 없으면 null</summary>
        private MapRoom Grow(MapRoom from, RoomType type, bool isTrunk, bool sideOnly = false)
        {
            Vector2Int size = PickSize(type);
            List<RectInt> places = FindPlaces(from, size, isTrunk, sideOnly);

            if (places.Count == 0 && type == RoomType.Normal)
                places = FindPlaces(from, Vector2Int.one, isTrunk, sideOnly);
            if (places.Count == 0) return null;

            MapRoom room = AddRoom(type, places[_random.Next(places.Count)]);
            LinkNeighbors(from, room);
            return room;
        }

        private Vector2Int PickSize(RoomType type)
        {
            if (type == RoomType.Boss) return _settings.bossRoomSize;
            if (type == RoomType.FinalBoss) return _settings.finalBossRoomSize;
            if (type != RoomType.Normal || _random.NextDouble() >= _settings.bigRoomChance) return Vector2Int.one;

            return _random.Next(2) == 0 ? new Vector2Int(2, 1) : new Vector2Int(1, 2);
        }

        private List<RectInt> FindPlaces(MapRoom from, Vector2Int size, bool isTrunk, bool sideOnly)
        {
            List<RectInt> places = new();
            RectInt cells = from.Cells;

            for (int y = cells.yMin - size.y + 1; y < cells.yMax; y++)
            {
                AddPlace(places, new RectInt(new Vector2Int(cells.xMin - size.x, y), size), 1);
                AddPlace(places, new RectInt(new Vector2Int(cells.xMax, y), size), 1);
            }

            // 보스방은 떨어지면서 들어가지 않게 옆으로만 잇는다
            if (sideOnly) return places;

            for (int x = cells.xMin - size.x + 1; x < cells.xMax; x++)
            {
                AddPlace(places, new RectInt(new Vector2Int(x, cells.yMin - size.y), size), isTrunk ? 3 : 1);
                if (!isTrunk)
                    AddPlace(places, new RectInt(new Vector2Int(x, cells.yMax), size), 1);
            }

            return places;
        }

        private void AddPlace(List<RectInt> places, RectInt place, int weight)
        {
            // 0행 위는 지상이다
            if (place.yMax > 1 || place.xMin < -_settings.maxHalfWidth || place.xMax > _settings.maxHalfWidth + 1) return;

            foreach (Vector2Int cell in place.allPositionsWithin)
                if (_roomByCell.ContainsKey(cell)) return;

            for (int i = 0; i < weight; i++)
                places.Add(place);
        }

        private MapRoom AddRoom(RoomType type, RectInt cells)
        {
            MapRoom room = new(type, cells);
            _rooms.Add(room);
            foreach (Vector2Int cell in cells.allPositionsWithin)
                _roomByCell.Add(cell, room);
            return room;
        }

        private void LinkNeighbors(MapRoom from, MapRoom to)
        {
            RectInt a = from.Cells;
            RectInt b = to.Cells;
            bool isVertical = a.yMin == b.yMax || b.yMin == a.yMax;

            Vector2Int cell = isVertical
                ? new Vector2Int(PickShared(a.xMin, a.xMax, b.xMin, b.xMax), Mathf.Max(a.yMin, b.yMin))
                : new Vector2Int(Mathf.Max(a.xMin, b.xMin), PickShared(a.yMin, a.yMax, b.yMin, b.yMax));
            AddLink(from, to, isVertical, cell);
        }

        private int PickShared(int aMin, int aMax, int bMin, int bMax) =>
            _random.Next(Mathf.Max(aMin, bMin), Mathf.Min(aMax, bMax));

        private void AddLink(MapRoom a, MapRoom b, bool isVertical, Vector2Int cell)
        {
            MapLink link = new(a, b, isVertical, cell);
            _links.Add(link);
            a.Links.Add(link);
            b.Links.Add(link);
        }

        #endregion

        private int Range(Vector2Int range) => _random.Next(range.x, range.y + 1);
    }
}
