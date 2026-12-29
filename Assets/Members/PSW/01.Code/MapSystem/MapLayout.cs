using System;
using System.Collections.Generic;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 어떤 방이 어디에 놓이고 어떻게 이어지는지 정한다.
    /// 첫 구역이 가운데에 있고 나머지 구역은 들어오는 구역(entryZone)의 방 하나와만 이어진다.
    /// 구역마다 입구에서 보스까지 큰길을 하나 내고, 남는 방은 곁길로 붙인다.
    /// 휴식방은 구역마다 둘이다. 하나는 보스방 앞에 있고, 포탈이 있는 하나는 큰길 가운데의 막다른 옆방이다.
    /// 최종 보스방은 맵 입구 옆 휴식방 너머에 있다. 재단에 구슬이 모두 모여야 보스를 부를 수 있어서, 보스를 모두 잡은 뒤 왔던 길을 되돌아와야 한다.
    /// </summary>
    public class MapLayout
    {
        // 방이 적으면 가운데 구역이 다른 구역에 모두 닿는 배치가 드물어 넉넉히 다시 한다
        private const int MaxAttempts = 20000;
        private const int MaxFillTries = 300;

        public IReadOnlyList<MapRoom> Rooms => _rooms;
        public IReadOnlyList<MapLink> Links => _links;
        public MapRoom Entrance => _rooms[0];

        private readonly List<MapRoom> _rooms = new();
        private readonly List<MapLink> _links = new();
        private readonly Dictionary<Vector2Int, MapRoom> _roomByCell = new();
        private readonly MapSettingsSO _settings;
        private readonly IReadOnlyList<MapZone> _zones;

        // 지금 만드는 구역
        private int _zone;
        private System.Random _random;

        private MapLayout(MapSettingsSO settings, IReadOnlyList<MapZone> zones)
        {
            _settings = settings;
            _zones = zones;
        }

        public static MapLayout Create(MapSettingsSO settings, IReadOnlyList<MapZone> zones)
        {
            MapLayout layout = new(settings, zones);
            for (int i = 0; i < zones.Count; i++)
            {
                if (i > 0 && zones[i].entryZone >= i)
                    throw new InvalidOperationException($"'{zones[i].name}' 구역의 Entry Zone은 {i}보다 작아야 한다.");
                layout.BuildZone(i);
            }
            return layout;
        }

        private void BuildZone(int zone)
        {
            _zone = zone;
            _random = new System.Random(_zones[zone].seed);
            int roomCount = _rooms.Count;
            int linkCount = _links.Count;

            // 방이 서로 길을 막아 놓을 자리가 없어지면 이 구역만 처음부터 다시 한다
            for (int i = 0; i < MaxAttempts; i++)
            {
                if (TryBuildZone(roomCount)) return;
                RemoveFrom(roomCount, linkCount);
            }

            throw new InvalidOperationException(
                $"'{_zones[zone].name}' 구역을 만들 자리가 없다. Cells를 넓히거나 방 수를 줄여야 한다.");
        }

        private bool TryBuildZone(int firstRoom)
        {
            int target = Range(_settings.roomsPerZone);
            MapRoom room;
            if (_zone == 0)
            {
                room = AddRoom(RoomType.Entrance, new RectInt(0, 0, 1, 1));
                if (!TryAddBoss(room, RoomType.FinalBoss)) return false;
            }
            else
            {
                room = EnterZone();
            }

            List<MapRoom> path = new();
            for (int i = Range(_settings.mainPathRooms); i > 0; i--)
            {
                room = Grow(room, RoomType.Normal, _zone == 0);
                if (room == null) return false;
                path.Add(room);
            }

            if (_zone != 0 && !TryAddBoss(room, RoomType.Boss)) return false;
            // 병과 포탈을 나란히 놓을 자리가 있게 구멍이 뚫리지 않는 옆방으로만 둔다
            MapRoom portalRoom = Grow(path[path.Count / 2], RoomType.Rest, false, true);
            if (portalRoom == null) return false;
            portalRoom.HasPortal = true;
            if (!TryFill(firstRoom + target)) return false;

            AddLoops(firstRoom);

            // 이 구역을 거쳐 들어가는 구역으로는 모두 나갈 수 있어야 한다
            for (int i = _zone + 1; i < _zones.Count; i++)
                if (_zones[i].entryZone == _zone && FindWaysInto(i).Count == 0) return false;
            return true;
        }

        private bool TryAddBoss(MapRoom from, RoomType bossType)
        {
            // 입구 아래는 큰길이 내려갈 자리라서 최종 보스 쪽은 옆으로만 뻗는다
            MapRoom rest = Grow(from, RoomType.Rest, false, bossType == RoomType.FinalBoss);
            return rest != null && Grow(rest, bossType, false, true) != null;
        }

        private MapRoom EnterZone()
        {
            List<(MapRoom from, Vector2Int cell)> ways = FindWaysInto(_zone);
            (MapRoom from, Vector2Int cell) = ways[_random.Next(ways.Count)];

            MapRoom room = AddRoom(RoomType.Normal, new RectInt(cell, Vector2Int.one));
            LinkNeighbors(from, room);
            return room;
        }

        /// <summary>들어오는 구역의 일반 방에서 바로 넘어갈 수 있는 칸을 모두 찾는다.</summary>
        private List<(MapRoom from, Vector2Int cell)> FindWaysInto(int zone)
        {
            Vector2Int[] directions = { Vector2Int.left, Vector2Int.right, Vector2Int.down };
            List<(MapRoom, Vector2Int)> ways = new();

            foreach (MapRoom room in _rooms)
            {
                if (room.Zone != _zones[zone].entryZone || room.Type != RoomType.Normal) continue;
                foreach (Vector2Int cell in room.Cells.allPositionsWithin)
                    foreach (Vector2Int direction in directions)
                        if (_zones[zone].cells.Contains(cell + direction))
                            ways.Add((room, cell + direction));
            }

            return ways;
        }

        private bool TryFill(int roomCount)
        {
            List<MapRoom> normals = _rooms.FindAll(room => room.Zone == _zone && room.Type == RoomType.Normal);
            for (int i = 0; i < MaxFillTries && _rooms.Count < roomCount; i++)
            {
                MapRoom room = Grow(normals[_random.Next(normals.Count)], RoomType.Normal, false);
                if (room != null) normals.Add(room);
            }

            return _rooms.Count >= roomCount;
        }

        private void RemoveFrom(int roomCount, int linkCount)
        {
            for (int i = linkCount; i < _links.Count; i++)
            {
                _links[i].A.Links.Remove(_links[i]);
                _links[i].B.Links.Remove(_links[i]);
            }
            _links.RemoveRange(linkCount, _links.Count - linkCount);

            for (int i = roomCount; i < _rooms.Count; i++)
                foreach (Vector2Int cell in _rooms[i].Cells.allPositionsWithin)
                    _roomByCell.Remove(cell);
            _rooms.RemoveRange(roomCount, _rooms.Count - roomCount);
        }

        private void AddLoops(int firstRoom)
        {
            for (int i = firstRoom; i < _rooms.Count; i++)
            {
                foreach (Vector2Int cell in _rooms[i].Cells.allPositionsWithin)
                {
                    TryAddLoop(_rooms[i], cell + Vector2Int.right, false, cell + Vector2Int.right);
                    TryAddLoop(_rooms[i], cell + Vector2Int.down, true, cell);
                }
            }
        }

        private void TryAddLoop(MapRoom room, Vector2Int neighborCell, bool isVertical, Vector2Int linkCell)
        {
            if (!_roomByCell.TryGetValue(neighborCell, out MapRoom other) || other == room) return;
            if (other.Zone != room.Zone || room.Type != RoomType.Normal || other.Type != RoomType.Normal) return;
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
            foreach (Vector2Int cell in place.allPositionsWithin)
                if (!_zones[_zone].cells.Contains(cell) || _roomByCell.ContainsKey(cell)) return;

            for (int i = 0; i < weight; i++)
                places.Add(place);
        }

        private MapRoom AddRoom(RoomType type, RectInt cells)
        {
            MapRoom room = new(type, cells, _zone);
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
