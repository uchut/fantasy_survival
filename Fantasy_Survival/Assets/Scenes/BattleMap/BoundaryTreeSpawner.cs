using UnityEngine;
using System.Collections.Generic;

public class BoundaryTreeSpawner : MonoBehaviour
{
    [Header("생성할 프리팹")]
    public List<GameObject> chapterBoundaryPrefabs;

    [Header("경계선 설정")]
    public PolygonCollider2D boundaryCollider; 
    public float treeSpacing = 1f; 

    void Start()
    {
        int currentChapter = PlayerPrefs.GetInt(PrefKeys.CurrentPlayingChapterKey, 1);
        int chapterIndex = currentChapter - 1;

        if (chapterIndex < 0 || chapterIndex >= chapterBoundaryPrefabs.Count || chapterBoundaryPrefabs[chapterIndex] == null)
        {
            Debug.LogError($"BoundaryTreeSpawner: 챕터 {currentChapter}에 해당하는 경계선 프리팹이 설정되지 않았습니다!");
            return;
        }
        GameObject prefabToSpawn = chapterBoundaryPrefabs[chapterIndex];
        SpawnTreesOnBoundary(prefabToSpawn);
    }

    void SpawnTreesOnBoundary(GameObject prefabToSpawn)
    {
        if (boundaryCollider == null)
        {
            Debug.LogError("Boundary Collider가 할당되지 않았습니다!");
            return;
        }

        Vector2[] points = boundaryCollider.points;
        if (points.Length < 2) return;

        for (int i = 0; i < points.Length; i++)
        {
            Vector2 startPoint = points[i];

            Vector2 endPoint = points[(i + 1) % points.Length];

            float segmentLength = Vector2.Distance(startPoint, endPoint);
            Vector2 direction = (endPoint - startPoint).normalized;

            float currentDistance = 0f;

            while (currentDistance < segmentLength)
            {
                Vector2 localSpawnPosition = startPoint + (direction * currentDistance);
                Vector3 worldSpawnPosition = this.transform.TransformPoint(localSpawnPosition);
                Instantiate(prefabToSpawn, worldSpawnPosition, Quaternion.identity, this.transform);

                currentDistance += treeSpacing;
            }
        }
    }
}