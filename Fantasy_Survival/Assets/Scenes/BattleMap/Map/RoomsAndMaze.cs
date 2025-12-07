using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class RoomsAndMazes {
    // 타일 타입: 
    private const int EMPTY = 0; // 맵에서 빈 타일을 의미
    private const int WALL = 1; // 맵에서 벽 타일을 의미

    private readonly int MAPWIDTH;
    private readonly int MAPHEIGHT;
    private readonly int ROOM_MIN_LEN; // 어떤 방의 변이 가질 수 있는 최소 길이
    private readonly int ROOM_MAX_LEN; // 어떤 방의 변이 가질 수 있는 최대 길이
    private readonly int ROOM_GEN_ATTEMPT; // 방 생성 시도 횟수
    private readonly bool REMOVE_DEADEND;

    private int[][] mapData;
    private List<RectInt> roomRects; // 각 방을 RectInt 객체로 표현

    private readonly System.Random rng; // 객체 내부에서의 모든 난수 생성은 이 rng를 사용할 것

    public RoomsAndMazes(long seed, int mapWidth, int mapHeight, int roomMinLen, int roomMaxLen, int roomGenAttempt, bool removeDeadend) {
        this.rng = new System.Random((int)seed);

        if (mapWidth % 2 == 0 || mapHeight % 2 == 0) {
            throw new ArgumentException("mapWidth and mapHeight should both be odd numbers");
        } else {
            this.MAPWIDTH = mapWidth;
            this.MAPHEIGHT = mapHeight;
        }

        if (roomMinLen < 3) {
            throw new ArgumentException("roomMinLen should be more than or equal to 3");
        } else {
            this.ROOM_MIN_LEN = roomMinLen;
        }

        if (roomMaxLen < roomMinLen) {
            throw new ArgumentException("roomMaxLen should be more than or equal to roomMinLen");
        } else {
            this.ROOM_MAX_LEN = roomMaxLen;
        }

        if (roomGenAttempt < 1) {
            throw new ArgumentException("roomGenAttempt should be more than or equal to 1");
        } else {
            this.ROOM_GEN_ATTEMPT = roomGenAttempt;
        }

        this.REMOVE_DEADEND = removeDeadend;

        // 모든 타일을 벽 타일로 초기화
        this.mapData = new int[this.MAPHEIGHT][];
        for (int i = 0; i < this.MAPHEIGHT; i++) {
            this.mapData[i] = new int[this.MAPWIDTH];
            for (int j = 0; j < this.MAPWIDTH; j++) {
                this.mapData[i][j] = WALL; // C#에는 Arrays.fill이 2D 배열에 바로 적용되지 않음
            }
        }

        roomRects = new List<RectInt>();
    }

    public int[][] generate() {
        // 1. 방 생성 시도 횟수 만큼 방을 랜덤으로 생성
        addRooms();

        // 2. 방을 제외한 곳을 미로로 채움
        for (int y = 1; y < this.MAPHEIGHT - 1; y += 2) {
            for (int x = 1; x < this.MAPWIDTH - 1; x += 2) {
                Vector2Int currentPos = new Vector2Int(x, y);
                if (getTile(currentPos) == WALL && numOrthogonalWall(currentPos) == 4) {
                    growMaze(new Vector2Int(x, y));
                }
            }
        }

        // 3. 모든 공간을 서로 연결 (Java 코드에서 비어있음)

        // 4. (선택적) 막다른 길 제거 (Java 코드에서 비어있음)

        return this.mapData;
    }

    private void addRooms() {
        for (int i = 0; i < this.ROOM_GEN_ATTEMPT; i++) {
            // 맵을 벗어나지 않은 방 후보 생성
            // ... (주석 생략)

            // Java 코드의 `rng.nextInt(min, max)`는 max가 exclusive입니다.
            // (ROOM_MAX_LEN-1)/2 는 ROOM_MAX_LEN을 포함하지 못하는 버그로 보입니다.
            // (ROOM_MAX_LEN / 2) + 1 로 수정하여 MAX_LEN을 포함하도록 합니다.
            int newRoomWidth = rng.Next(this.ROOM_MIN_LEN / 2, (this.ROOM_MAX_LEN / 2) + 1) * 2 + 1;
            int newRoomHeight = rng.Next(this.ROOM_MIN_LEN / 2, (this.ROOM_MAX_LEN / 2) + 1) * 2 + 1;

            int newRoomX = rng.Next(0, (this.MAPWIDTH - newRoomWidth) / 2) * 2 + 1;
            int newRoomY = rng.Next(0, (this.MAPHEIGHT - newRoomHeight) / 2) * 2 + 1;

            RectInt newRoomRect = new RectInt(newRoomX, newRoomY, newRoomWidth, newRoomHeight);

            // 방 후보가 기존의 방들과 겹치는지 확인
            bool isOverlap = false;
            foreach (RectInt r in roomRects) {
                if (r.Overlaps(newRoomRect)) // Java: isOverlap, C#(Unity): Overlaps
                {
                    isOverlap = true;
                    break;
                }
            }

            // 안 겹치면 방을 맵에 추가
            if (!isOverlap) {
                carveRoom(newRoomRect);
                roomRects.Add(newRoomRect); // Java: add, C#: Add
            }
        }
    }

    private int getTile(Vector2Int pos) {
        return mapData[pos.y][pos.x]; // Java: getY/getX, C#: .y/.x
    }

    private void carvePos(Vector2Int pos) {
        this.mapData[pos.y][pos.x] = EMPTY;
    }

    private void carveRoom(RectInt room) {
        // Java: getAllPoints(), C#(Unity): allPositionsWithin
        foreach (Vector2Int p in room.allPositionsWithin) {
            carvePos(p);
        }
    }

    private bool isInBound(Vector2Int pos) {
        return pos.x > 0 &&
               pos.x < this.MAPWIDTH - 1 &&
               pos.y > 0 &&
               pos.y < this.MAPHEIGHT - 1;
    }

    private int numOrthogonalWall(Vector2Int pos) {
        // pos에 있는 타일의 동,서,남,북에 위치한 타일 중 벽 타일의 개수를 반환
        // Java의 getNorth() 등은 Vector2Int로 직접 대체
        int count = 0;
        if (getTile(new Vector2Int(pos.x, pos.y - 1)) == WALL) count++; // North
        if (getTile(new Vector2Int(pos.x, pos.y + 1)) == WALL) count++; // South
        if (getTile(new Vector2Int(pos.x + 1, pos.y)) == WALL) count++; // East
        if (getTile(new Vector2Int(pos.x - 1, pos.y)) == WALL) count++; // West
        return count;
    }

    private void growMaze(Vector2Int startPosition) {
        List<Vector2Int> todo = new List<Vector2Int>();
        todo.Add(startPosition);
        carvePos(startPosition);

        while (todo.Count > 0) // Java: !todo.isEmpty()
        {
            Vector2Int current = todo[todo.Count - 1]; // Java: todo.getLast()

            // current 타일에서 동서남북에 있는 타일 중 미로를 올바르게 확장할 수 있는 후보 칸을 candidate에 추가
            List<Vector2Int> candidateList = new List<Vector2Int>();

            Vector2Int candidate = new Vector2Int(current.x, current.y - 1); // North
            if (isInBound(candidate) && getTile(candidate) == WALL && numOrthogonalWall(candidate) >= 3) {
                candidateList.Add(candidate);
            }
            candidate = new Vector2Int(current.x, current.y + 1); // South
            if (isInBound(candidate) && getTile(candidate) == WALL && numOrthogonalWall(candidate) >= 3) {
                candidateList.Add(candidate);
            }
            candidate = new Vector2Int(current.x + 1, current.y); // East
            if (isInBound(candidate) && getTile(candidate) == WALL && numOrthogonalWall(candidate) >= 3) {
                candidateList.Add(candidate);
            }
            candidate = new Vector2Int(current.x - 1, current.y); // West
            if (isInBound(candidate) && getTile(candidate) == WALL && numOrthogonalWall(candidate) >= 3) {
                candidateList.Add(candidate);
            }

            if (candidateList.Count > 0) // Java: !candidateList.isEmpty()
            {
                int randIndex = rng.Next(candidateList.Count); // Java: rng.nextInt(size)
                Vector2Int chosen = candidateList[randIndex]; // Java: .get(randIndex)

                carvePos(chosen);

                // 미로가 각 방들과 올바르게 정렬되기 위해 한번 더 그 방향으로 길을 확장
                chosen = new Vector2Int(chosen.x + (chosen.x - current.x), chosen.y + (chosen.y - current.y));

                carvePos(chosen);
                todo.Add(chosen);
            }
            // 후보가 하나도 없으면 current는 막다른 곳이기 때문에 todo에서 삭제
            else {
                todo.RemoveAt(todo.Count - 1); // Java: todo.removeLast()
            }
        }
    }

    public void testRender() {
        // 현재 this.mapData를 콘솔창에 출력
        // 빈 타일은 ".", 벽 타일은 "#"로 표현
        StringBuilder sb = new StringBuilder();
        Debug.Log("--- Map Render Start ---");
        for (int y = 0; y < this.MAPHEIGHT; y++) {
            sb.Clear(); // 각 라인마다 StringBuilder 초기화
            for (int x = 0; x < this.MAPWIDTH; x++) {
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