using UnityEngine;
using UnityEngine.Tilemaps;
using System;
using System.Collections.Generic;

[System.Serializable]
public struct ChapterMapData {
    public TileBase groundTile;
    public TileBase wallTile_A;
    public TileBase wallTile_B;

    [Header("장애물 (타일)")]
    public TileBase obstacleTile_A;
    public TileBase obstacleTile_B;
    [HideInInspector] public int numberOfObstacles;

}

public class CellularAutomataMapGenerator : MonoBehaviour {

    public Tilemap groundTilemap;
    public Tilemap wallTilemap;
    public Tilemap lavaHazardTilemap;
    public Tilemap obstacleTilemap;

    public ChapterMapData[] allChapterData;

    public TileBase triggerTile;
    public TileBase fenceTile;

    public int mapWidth = 100;
    public int mapHeight = 100;

    public int seed = 1234;

    private const int lavaStageIndex = 3; // 4챕터

    


    void Start() {
        int currentChapter = PlayerPrefs.GetInt(PrefKeys.CurrentPlayingChapterKey, 1);
        GenerateAndDrawMap(currentChapter);
    }

    void GenerateAndDrawMap(int currentChapter) {
        int chapterIndex = currentChapter - 1;
        if (chapterIndex < 0 || chapterIndex >= allChapterData.Length) {
            Debug.LogError($"현재 챕터({currentChapter})에 대한 맵 데이터가 인스펙터에 설정되지 않았습니다!");
            return;
        }

        ChapterMapData currentData = allChapterData[chapterIndex];

        // 챕터별 CA 설정
        float currentFillProb;
        bool currentConnectRooms;
        if (chapterIndex == lavaStageIndex) { // 4 chapter
            currentFillProb = 0.5f;
            currentConnectRooms = false;
        } else { // 1, 2, 3 chapter
            currentFillProb = 0.5f;
            currentConnectRooms = false;
        }

        CellularAutomata ca = new CellularAutomata(mapWidth, mapHeight, (double)currentFillProb, currentConnectRooms, seed);
        int[][] mapData = ca.generate();

        System.Random rng = new System.Random(seed);

        // 안전 지대 생성 (챕터 4)
        int centerX = mapWidth / 2;
        int centerY = mapHeight / 2;
        int safeZoneRadius = 2;

        if (chapterIndex == lavaStageIndex) {
            for (int yOffset = -safeZoneRadius; yOffset <= safeZoneRadius; yOffset++) {
                for (int xOffset = -safeZoneRadius; xOffset <= safeZoneRadius; xOffset++) {
                    int targetX = centerX + xOffset;
                    int targetY = centerY + yOffset;
                    if (targetY >= 0 && targetY < mapHeight && targetX >= 0 && targetX < mapWidth) {
                        mapData[targetY][targetX] = CellularAutomata.SAFEZOON;
                        Vector3Int pos = new Vector3Int(targetX, targetY, 0);
                        groundTilemap.SetTile(pos, currentData.groundTile);
                        lavaHazardTilemap.SetTile(pos, triggerTile);
                    }
                }
            }
        }

        // "벽(WALL) 덩어리" 식별 (Flood-fill)
        List<List<Vector2Int>> wallClusters = new List<List<Vector2Int>>();
        bool[][] visited = new bool[mapHeight][];
        for (int i = 0; i < mapHeight; i++) {
            visited[i] = new bool[mapWidth];
        }

        Queue<Vector2Int> q = new Queue<Vector2Int>();
        int[] dx = { 0, 0, 1, -1 }; // 4방향
        int[] dy = { 1, -1, 0, 0 };

        for (int y = 0; y < mapHeight; y++) {
            for (int x = 0; x < mapWidth; x++) {
                if (!visited[y][x] && mapData[y][x] == CellularAutomata.WALL) {
                    List<Vector2Int> newCluster = new List<Vector2Int>();
                    q.Enqueue(new Vector2Int(x, y));
                    visited[y][x] = true;
                    while (q.Count > 0) {
                        Vector2Int pos = q.Dequeue();
                        newCluster.Add(pos);
                        for (int i = 0; i < 4; i++) {
                            int nx = pos.x + dx[i];
                            int ny = pos.y + dy[i];
                            if (nx >= 0 && nx < mapWidth && ny >= 0 && ny < mapHeight &&
                                !visited[ny][nx] && mapData[ny][nx] == CellularAutomata.WALL) {
                                visited[ny][nx] = true;
                                q.Enqueue(new Vector2Int(nx, ny));
                            }
                        }
                    }
                    wallClusters.Add(newCluster);
                }
            }
        }


        // 챕터별로 "섬"의 타입을 미리 결정 (용암/풀, 벽A/벽B)
        // (빠른 탐색을 위해 좌표별 타일 타입을 저장)
        Dictionary<Vector2Int, TileBase> wallTypeMap = new Dictionary<Vector2Int, TileBase>();

        foreach (var cluster in wallClusters) {
            TileBase chosenWallTile;
            if (chapterIndex == lavaStageIndex) { // 챕터 4 (1/8 풀, 7/8 용암)
                chosenWallTile = (rng.Next(0, 8) == 0) ? currentData.wallTile_B : currentData.wallTile_A;
            } else { // 그 외 챕터 (50:50 벽A/벽B)
                chosenWallTile = (rng.Next(0, 2) == 0) ? currentData.wallTile_A : currentData.wallTile_B;
            }
            foreach (Vector2Int pos in cluster) {
                wallTypeMap[pos] = chosenWallTile;
            }
        }

        // 스폰 가능한 위치 목록(List) 생성
        List<Vector3Int> validSpawnPositions = new List<Vector3Int>();
        for (int y = 0; y < mapHeight; y++) {
            for (int x = 0; x < mapWidth; x++) {
                int tileType = mapData[y][x];
                Vector3Int pos = new Vector3Int(x, y, 0);

                if (tileType == CellularAutomata.SAFEZOON) {
                    continue; // 안전 지대 스폰 X
                }

                bool isSpawnable = false;
                if (chapterIndex == lavaStageIndex) { // 챕터 4
                    if (tileType == CellularAutomata.EMPTY) {
                        isSpawnable = true; // 땅
                    } else if (tileType == CellularAutomata.WALL) {
                        TileBase wallType = wallTypeMap[new Vector2Int(x, y)];
                        if (wallType == currentData.wallTile_B) { // '풀'
                            isSpawnable = true; // 풀 위에 스폰 가능
                        }
                        // (wallType == wallTile_A (용암)이면 isSpawnable = false)
                    }
                } else { // 챕터 1, 2, 4 (일반 맵)
                    isSpawnable = true; // 땅(EMPTY)과 풀(WALL) 모두 스폰 가능
                }

                if (isSpawnable) {
                    validSpawnPositions.Add(pos);
                }
            }
        }

        // 스폰할 장애물 위치 HashSet 생성
        HashSet<Vector3Int> obstaclePositions = new HashSet<Vector3Int>();

        // 생성할 장애물 개수 (기본값 : 250)
        int obstaclesToSpawn = (currentData.numberOfObstacles > 0) ? currentData.numberOfObstacles : 250;

        for (int i = 0; i < obstaclesToSpawn; i++) {
            if (validSpawnPositions.Count == 0) break;
            int listIndex = rng.Next(0, validSpawnPositions.Count);
            Vector3Int spawnPos = validSpawnPositions[listIndex];
            obstaclePositions.Add(spawnPos);
            validSpawnPositions.RemoveAt(listIndex);
        }




        /// 최종 타일 그리기
        // 맵 전체에 '바닥 타일' 배치 (1, 2, 3 챕터)
        if (chapterIndex != lavaStageIndex) {
            for (int y = 0; y < mapHeight; y++) {
                for (int x = 0; x < mapWidth; x++) {
                    groundTilemap.SetTile(new Vector3Int(x, y, 0), currentData.groundTile);
                }
            }
        }
        // 바닥 '위에' 장애물, 풀(벽), 트리거 등을 배치
        for (int y = 0; y < mapHeight; y++) {
            for (int x = 0; x < mapWidth; x++) {
                Vector3Int pos = new Vector3Int(x, y, 0);
                int tileType = mapData[y][x];

                // 장애물 스폰이 최우선
                if (obstaclePositions.Contains(pos)) {
                    TileBase chosenObstacle = (rng.Next(0, 2) == 0) ? currentData.obstacleTile_A : currentData.obstacleTile_B;
                    obstacleTilemap.SetTile(pos, chosenObstacle);

                    if (chapterIndex == lavaStageIndex && tileType == CellularAutomata.EMPTY) {
                        lavaHazardTilemap.SetTile(pos, triggerTile);
                    }
                    continue;
                }

                // 장애물이 아니면, 챕터별 기본 맵 그리기
                if (chapterIndex == lavaStageIndex) { // 챕터 4
                    if (tileType == CellularAutomata.WALL) {
                        TileBase wallType = wallTypeMap[new Vector2Int(x, y)];
                        if (wallType == currentData.wallTile_B) { // '풀'
                            wallTilemap.SetTile(pos, wallType);
                            groundTilemap.SetTile(pos, currentData.groundTile);
                            lavaHazardTilemap.SetTile(pos, triggerTile);
                        } else { // '용암'
                            groundTilemap.SetTile(pos, wallType); // '용암'은 groundTilemap에 배치
                        }
                    } else if (tileType == CellularAutomata.EMPTY) {
                        groundTilemap.SetTile(pos, currentData.groundTile);
                        lavaHazardTilemap.SetTile(pos, triggerTile);
                    }
                    // (SAFEZOON은 바닥만 그려짐)
                } else { // 챕터 1, 2, 4 (물리 '풀')
                    if (tileType == CellularAutomata.WALL) {
                        TileBase wallType = wallTypeMap[new Vector2Int(x, y)];
                        wallTilemap.SetTile(pos, wallType); // '풀'
                    }
                }
            }
        }


        /// 울타리 설치

        if (fenceTile != null) {
            Tilemap physicalLayerMap;
            physicalLayerMap = obstacleTilemap;

            // 맵 경계에서 2칸 안쪽 좌표를 계산
            int offset = 5;
            int minY = offset;
            int maxY = mapHeight - offset;
            int minX = offset;
            int maxX = mapWidth - offset;

            // 맵의 위쪽, 아래쪽 울타리 (x goes from minX to maxX)
            for (int x = minX; x <= maxX; x++) {
                Vector3Int groundPosTop = new Vector3Int(x, maxY, 0);
                Vector3Int fencePosTop = new Vector3Int(x, maxY, 1); // z=1 (위)

                Vector3Int groundPosBottom = new Vector3Int(x, minY, 0);
                Vector3Int fencePosBottom = new Vector3Int(x, minY, 1); // z=1 (위)

                // 바닥(groundTile)을 z=0에  배치
                groundTilemap.SetTile(groundPosTop, currentData.groundTile);
                groundTilemap.SetTile(groundPosBottom, currentData.groundTile);

                // 울타리를 z=1에  배치
                physicalLayerMap.SetTile(fencePosTop, fenceTile);
                physicalLayerMap.SetTile(fencePosBottom, fenceTile);

                // (챕터 4) 울타리 위치(z=0)의 트리거를 제거
                if (chapterIndex == lavaStageIndex) {
                    lavaHazardTilemap.SetTile(groundPosTop, null);
                    lavaHazardTilemap.SetTile(groundPosBottom, null);
                }
            }

            // 맵의 왼쪽, 오른쪽 울타리 (y goes from minY+1 to maxY-1 to avoid corners)
            for (int y = minY + 1; y < maxY; y++) {
                Vector3Int groundPosLeft = new Vector3Int(minX, y, 0);
                Vector3Int fencePosLeft = new Vector3Int(minX, y, 1); // z=1

                Vector3Int groundPosRight = new Vector3Int(maxX, y, 0);
                Vector3Int fencePosRight = new Vector3Int(maxX, y, 1); // z=1

                // 바닥(groundTile)을 z=0에 배치
                groundTilemap.SetTile(groundPosLeft, currentData.groundTile);
                groundTilemap.SetTile(groundPosRight, currentData.groundTile);

                // 울타리를 z=1에 배치
                physicalLayerMap.SetTile(fencePosLeft, fenceTile);
                physicalLayerMap.SetTile(fencePosRight, fenceTile);

                // (챕터 4) 울타리 위치(z=0)의 트리거를 제거
                if (chapterIndex == 4) {
                    lavaHazardTilemap.SetTile(groundPosLeft, null);
                    lavaHazardTilemap.SetTile(groundPosRight, null);
                }
            }
        }
        ca.testRender();
    }



}