using UnityEngine;
using UnityEngine.Tilemaps;

public class RoomsAndMazeMapGenerator : MonoBehaviour {
    public Tilemap tilemap;
    public Tile wallTile;
    public Tile groundTile;

    public int mapWidth = 101; // 홀수여야 함
    public int mapHeight = 101; // 홀수여야 함

    [Header("Room Settings")]
    public int roomMinLen = 5;
    public int roomMaxLen = 21;
    public int roomGenAttempt = 100;

    [Header("Maze Settings")]
    public bool removeDeadends = false;

    public long seed = 12345;

    void Start() {
        GenerateAndDrawMap();
    }

    void GenerateAndDrawMap() {
        // RoomsAndMazes 맵 데이터 생성
        RoomsAndMazes generator = new RoomsAndMazes(seed, mapWidth, mapHeight, roomMinLen, roomMaxLen, roomGenAttempt, removeDeadends);
        int[][] mapData = generator.generate();

        // Unity 타일맵에 그리기
        for (int y = 0; y < mapHeight; y++) {
            for (int x = 0; x < mapWidth; x++) {
                Vector3Int position = new Vector3Int(x, y, 0);

                if (mapData[y][x] == 1) // 1 (WALL)
                {
                    tilemap.SetTile(position, wallTile);
                } else // 0 (EMPTY)
                  {
                    tilemap.SetTile(position, groundTile);
                }
            }
        }

        // 테스트 렌더링을 Unity 콘솔에 출력
        generator.testRender();
    }
}