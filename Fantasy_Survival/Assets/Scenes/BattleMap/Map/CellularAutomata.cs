using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class CellularAutomata {
    // cellular automata 규칙:
    private const int BIRTH_THRESHOLD = 4; // 어떤 타일이 빈 타일이고, 주변 8칸 중에 이만큼 이상 벽 타일이 있으면 이 타일은 벽 타일로 바뀜
    private const int SMOOTH_ITERATION_NUM = 5; // smoothing 메서드를 호출하는 횟수 (횟수가 많을수록 맵 지형이 매끄러워짐)

    // 타일 타입: 
    public const int EMPTY = 0; // 맵에서 빈 타일을 의미
    public const int WALL = 1; // 맵에서 벽 타일을 의미
    public const int SAFEZOON = 2;

    private int[][] mapData;

    private readonly int MAPWIDTH;
    private readonly int MAPHEIGHT;
    private readonly double FILL_PROBABILITY;
    private readonly bool IS_CONNECTED;

    private readonly System.Random rng; // Unity의 Random과 겹치지 않도록 System.Random 명시
    private List<List<Vector2Int>> rooms; // 각 방은 타일의 좌표를 나타내는 Vector2Int의 List이다

    // connectTwoRooms에서 사용할 방향 맵
    private static readonly Dictionary<string, Vector2Int> directions = new Dictionary<string, Vector2Int>
    {
        { "NORTH", new Vector2Int(0, -1) },
        { "SOUTH", new Vector2Int(0, 1) },
        { "EAST", new Vector2Int(1, 0) },
        { "WEST", new Vector2Int(-1, 0) }
    };

    public CellularAutomata(int tileWidth, int tileHeight, double fillProb, bool isConnected, int seed) {
        this.MAPWIDTH = tileWidth;
        this.MAPHEIGHT = tileHeight;
        if (fillProb < 0.0 || fillProb > 1.0)
            throw new ArgumentException("Invalid Argument: fillProb must be between 0.0 and 1.0 (0.0 and 1.0 included)");
        this.FILL_PROBABILITY = fillProb;
        this.IS_CONNECTED = isConnected;

        this.rng = new System.Random(seed);

        mapData = new int[this.MAPHEIGHT][];
        for (int i = 0; i < this.MAPHEIGHT; i++) {
            mapData[i] = new int[this.MAPWIDTH];
        }
    }

    public int[][] generate() {
        this.mapData = randomFill();

        for (int i = 0; i < SMOOTH_ITERATION_NUM; i++) {
            this.mapData = smoothing();
        }
        if (this.IS_CONNECTED) {
            rooms = identifyAllRooms();
            connectAllRooms();
        }
        return mapData;
    }

    private bool isValidCoord(int x, int y) {
        return (x >= 0 && x < this.MAPWIDTH && y >= 0 && y < this.MAPHEIGHT);
    }

    private int[][] randomFill() {
        // FILL_PROBABILITY를 이용해 맵에 무작위 벽을 배치한 맵을 생성하고 반환
        int randomRow;
        int randomCol;

        // Jagged Array 초기화
        int[][] newMapData = new int[this.MAPHEIGHT][];
        for (int i = 0; i < this.MAPHEIGHT; i++) {
            newMapData[i] = new int[this.MAPWIDTH];
        }

        int fillTileNum = (int)(MAPHEIGHT * MAPWIDTH * FILL_PROBABILITY);
        for (; fillTileNum > 0; fillTileNum--) {
            randomRow = rng.Next(MAPHEIGHT); // Next(max)는 0 ~ max-1
            randomCol = rng.Next(MAPWIDTH);
            if (newMapData[randomRow][randomCol] == 0)
                newMapData[randomRow][randomCol] = 1;
        }
        return newMapData;
    }

    private int[][] smoothing() {
        // 맵의 모든 타일을 차례대로 순회해 cellular automata 규칙을 적용 시킨 새로운 맵을 생성하고 반환
        int[][] newMapData = new int[this.MAPHEIGHT][];
        for (int i = 0; i < this.MAPHEIGHT; i++) {
            newMapData[i] = new int[this.MAPWIDTH];
        }

        for (int y = 0; y < MAPHEIGHT; y++) {
            for (int x = 0; x < MAPWIDTH; x++) {
                int wallCount = countAdjacentWalls(x, y); // 주변 벽의 개수를 셈
                // 주변 벽이 4개 이상이면 벽(1)으로 설정, 그렇지 않으면 빈 타일(0)로 설정
                newMapData[y][x] = (wallCount >= BIRTH_THRESHOLD) ? WALL : EMPTY;
            }
        }

        return newMapData;
    }
    private int countAdjacentWalls(int x, int y) {
        int count = 0;
        for (int i = -1; i <= 1; i++) {
            for (int j = -1; j <= 1; j++) {
                int nx = x + i;
                int ny = y + j;
                if ((i != 0 || j != 0) && isValidCoord(nx, ny)) {
                    if (mapData[ny][nx] == WALL) // 주변 타일이 벽인 경우
                        count++;
                }
            }
        }

        return count; // 주변 벽 타일 개수 반환
    }

    private List<List<Vector2Int>> identifyAllRooms() {
        List<List<Vector2Int>> rooms = new List<List<Vector2Int>>();

        // visited는 맵의 해당 좌표를 탐색한 적이 있는지 기록하기 위한 배열 맵과 1대1 대응하는 같은 크기의 배열
        bool[][] visited = new bool[MAPHEIGHT][];
        for (int i = 0; i < MAPHEIGHT; i++) {
            visited[i] = new bool[MAPWIDTH];
        }

        // checking all tiles in mapData
        for (int x = 0; x < MAPWIDTH; x++) {
            for (int y = 0; y < MAPHEIGHT; y++) {
                if (!visited[y][x] && mapData[y][x] == EMPTY) {
                    List<Vector2Int> newRoom = identifySingleRoom(x, y);
                    rooms.Add(newRoom);

                    // set all tiles in newRoom in mapFlag to LOOKED
                    foreach (Vector2Int p in newRoom) {
                        visited[p.y][p.x] = true;
                    }
                }
            }
        }

        return rooms;
    }

    private List<Vector2Int> identifySingleRoom(int startX, int startY) {
        // precondition: startX, startY는 맵에서 어떤 빈 타일의 x, y 좌표

        List<Vector2Int> room = new List<Vector2Int>();
        // visited는 맵의 해당 좌표를 탐색한 적이 있는지 기록하기 위한 배열 맵과 1대1 대응하는 같은 크기의 배열
        bool[][] visited = new bool[MAPHEIGHT][];
        for (int i = 0; i < MAPHEIGHT; i++) {
            visited[i] = new bool[MAPWIDTH];
        }

        Queue<Vector2Int> q = new Queue<Vector2Int>();

        q.Enqueue(new Vector2Int(startX, startY));
        visited[startY][startX] = true;

        while (q.Count > 0) {
            Vector2Int tile = q.Dequeue();
            room.Add(tile);

            for (int x = tile.x - 1; x <= tile.x + 1; x++) {
                for (int y = tile.y - 1; y <= tile.y + 1; y++) {
                    if (isValidCoord(x, y) && (x == tile.x || y == tile.y)) // x,y 좌표가 올바른 좌표이고 tile의 동서남북 중 하나를 가리킬 때
                    {
                        if (!visited[y][x] && mapData[y][x] == EMPTY) // tile has not been visited and is an empty tile
                        {
                            visited[y][x] = true;
                            q.Enqueue(new Vector2Int(x, y));
                        }
                    }
                }
            }
        }
        return room;
    }

    private void connectAllRooms() {
        // this.rooms의 모든 방이 연결될 수 있도록 길을 뚫는다
        // this.rooms에서 마지막 방을 제외한 모든 방을 그 다음 차례의 방과 연결한다
        // this.rooms의 마지막 방의 첫번째 방과 연결한다

        for (int i = 0; i < this.rooms.Count; i++) {
            if (i == this.rooms.Count - 1) {
                connectTwoRooms(i, 0); // 마지막 인덱스의 방을 첫 인덱스의 방과 연결
            } else {
                connectTwoRooms(i, i + 1); // 방을 그 다음 인덱스의 방과 연결
            }
        }
    }

    private void connectTwoRooms(int index1, int index2) {
        // 두개의 방에서 각각 임의의 타일을 선택하고 가중치가 부여된 random walk를 사용
        // 목표 지점으로 향하는 방향에 대해 더 많은 가중치를 부여
        const int LARGE_WEIGHT = 10; // 큰 가중치
        const int SMALL_WEIGHT = 1; // 작은 가중치

        List<string> movePool = new List<string>();

        List<Vector2Int> startRoom = this.rooms[index1];
        List<Vector2Int> endRoom = this.rooms[index2];

        // 방이 비어있을 경우의 예외 처리 (Java 코드에도 없었지만 C#에서 Count가 0일 때 Next() 오류 방지)
        if (startRoom.Count == 0 || endRoom.Count == 0) return;

        Vector2Int cursor = startRoom[rng.Next(0, startRoom.Count)];
        Vector2Int destination = endRoom[rng.Next(0, endRoom.Count)];

        while (!cursor.Equals(destination)) {
            movePool.Clear();
            // X축 가중치 계산
            if (cursor.x > 0) // cursor 위치가 서쪽 끝이 아닌 경우
            {
                for (int i = 0; i < SMALL_WEIGHT; i++) movePool.Add("WEST");
            }
            if (cursor.x < (this.MAPWIDTH - 1)) // cursor 위치가 동쪽 끝이 아닌 경우
            {
                for (int i = 0; i < SMALL_WEIGHT; i++) movePool.Add("EAST");
            }
            if (cursor.x < destination.x) // cursor 위치가 목표의 왼쪽인 경우
            {
                for (int i = 0; i < LARGE_WEIGHT; i++) movePool.Add("EAST");
            } else if (cursor.x > destination.x) // cursor 위치가 목표의 오른쪽인 경우
              {
                for (int i = 0; i < LARGE_WEIGHT; i++) movePool.Add("WEST");
            }
            // Y축 가중치 계산
            if (cursor.y > 0) // cursor 위치가 북쪽 끝이 아닌 경우
            {
                for (int i = 0; i < SMALL_WEIGHT; i++) movePool.Add("NORTH");
            }
            if (cursor.y < (this.MAPHEIGHT - 1)) // cursor 위치가 남쪽 끝이 아닌 경우
            {
                for (int i = 0; i < SMALL_WEIGHT; i++) movePool.Add("SOUTH");
            }
            if (cursor.y < destination.y) // cursor 위치가 목표의 위쪽인 경우
            {
                for (int i = 0; i < LARGE_WEIGHT; i++) movePool.Add("SOUTH");
            } else if (cursor.y > destination.y) // cursor 위치가 목표의 아래쪽인 경우
              {
                for (int i = 0; i < LARGE_WEIGHT; i++) movePool.Add("NORTH");
            }

            // movePool이 비어있는 경우 (커서가 맵 구석에 갇힌 경우 등) - 무한 루프 방지
            if (movePool.Count == 0) break;

            int randIndex = rng.Next(movePool.Count);
            string moveName = movePool[randIndex];
            Vector2Int move = directions[moveName];

            cursor.x += move.x;
            cursor.y += move.y;
            mapData[cursor.y][cursor.x] = EMPTY; // cursor의 위치를 빈 타일로 지정
        }
    }

    public void test(int[][] map) {
        this.mapData = map;
        rooms = identifyAllRooms();
        connectAllRooms();

        int x = 1;
        StringBuilder sb = new StringBuilder();
        foreach (List<Vector2Int> room in rooms) {
            Debug.Log("Room #" + x.ToString());
            sb.Clear();
            foreach (Vector2Int tile in room) {
                sb.Append($"({tile.x},{tile.y}), ");
            }
            Debug.Log(sb.ToString());
            x++;
        }
    }

    public void testRender() {
        // 현재 this.mapData를 콘솔창에 출력
        // 빈 타일은 ".", 벽 타일은 "#"로 표현
        StringBuilder sb = new StringBuilder();
        Debug.Log("--- Map Render Start ---");
        for (int y = 0; y < MAPHEIGHT; y++) {
            sb.Clear(); // 각 라인마다 StringBuilder 초기화
            for (int x = 0; x < MAPWIDTH; x++) {
                switch (this.mapData[y][x]) {
                    case EMPTY:
                        sb.Append(".");
                        break;
                    case WALL:
                        sb.Append("#");
                        break;
                }
            }
            Debug.Log(sb.ToString()); // 완성된 한 줄을 출력
        }
        Debug.Log("--- Map Render End ---");
    }
}