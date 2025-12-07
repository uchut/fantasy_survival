using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions; // 정규식 사용

// 이 스크립트는 Assets/Editor 폴더 안에 있어야 합니다.
public class PopulateSkinsFromLog : EditorWindow {
    private ItemDatabase targetDatabase;

    // 콘솔 로그를 붙여넣을 텍스트 영역
    private string consoleLogInput = "여기에 콘솔 로그를 붙여넣으세요...";
    private Vector2 scrollPos; // 스크롤 뷰를 위한 변수

    // 메뉴 아이템 추가: Window > Utilities > Populate Skins From Log
    [MenuItem("Window/Utilities/Populate Skins From Log")]
    public static void ShowWindow() {
        GetWindow<PopulateSkinsFromLog>("Populate From Log");
    }

    void OnGUI() {
        GUILayout.Label("콘솔 로그에서 스킨 이름 자동 추가", EditorStyles.boldLabel);

        // 1. ItemDatabase 에셋 파일 연결 필드
        targetDatabase = (ItemDatabase)EditorGUILayout.ObjectField("Item Database Asset", targetDatabase, typeof(ItemDatabase), false);

        // 2. 콘솔 로그 입력 영역 (스크롤 가능)
        GUILayout.Label("Console Log Input:");
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos, GUILayout.Height(200));
        consoleLogInput = EditorGUILayout.TextArea(consoleLogInput, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();


        // 3. 실행 버튼
        if (GUILayout.Button("Parse Log and Add Skin Names")) {
            if (targetDatabase == null) {
                Debug.LogError("ItemDatabase 에셋 파일을 먼저 연결해주세요.");
                return;
            }
            if (string.IsNullOrWhiteSpace(consoleLogInput) || consoleLogInput == "여기에 콘솔 로그를 붙여넣으세요...") {
                Debug.LogError("콘솔 로그를 입력해주세요.");
                return;
            }

            ParseLogAndPopulate();
        }
    }

    // 로그 파싱 및 스킨 이름 추가 로직
    private void ParseLogAndPopulate() {
        string currentCategoryName = null;
        int totalAddedCount = 0;
        var lines = consoleLogInput.Split('\n'); // 로그를 줄 단위로 분리

        // 정규식: "Index: 숫자 | Name: '스킨이름'" 패턴 찾기
        Regex skinNameRegex = new Regex(@"Index:\s*\d+\s*\|\s*Name:\s*'(.*?)'");

        foreach (string line in lines) {
            string trimmedLine = line.Trim();

            // 1. 카테고리 이름 찾기
            if (trimmedLine.StartsWith("--- Category:")) {
                currentCategoryName = trimmedLine.Replace("--- Category:", "").Replace("---", "").Trim();
                Debug.Log($"Processing Category: {currentCategoryName}");
                continue; // 다음 줄로
            }

            // 2. 스킨 이름 찾기 (현재 카테고리가 설정된 상태에서)
            if (currentCategoryName != null) {
                Match match = skinNameRegex.Match(trimmedLine);
                if (match.Success) {
                    string skinName = match.Groups[1].Value; // ' ' 안의 내용 추출

                    // 대상 카테고리 찾기
                    var targetCategory = targetDatabase.gridCategories.Find(c => c.categoryName.Equals(currentCategoryName, System.StringComparison.OrdinalIgnoreCase));

                    if (targetCategory != null) {
                        // ManualIcons 리스트 초기화 (없으면 생성)
                        if (targetCategory.manualIcons == null) {
                            targetCategory.manualIcons = new List<SpineCombineSkins_ManualIconMapping>();
                        }

                        // 이미 존재하는지 확인 후 없으면 추가
                        if (!targetCategory.manualIcons.Exists(icon => icon.skinName == skinName)) {
                            targetCategory.manualIcons.Add(new SpineCombineSkins_ManualIconMapping { skinName = skinName });
                            totalAddedCount++;
                            // Debug.Log($"Added to {currentCategoryName}: {skinName}"); // 너무 많으면 주석 처리
                        }
                    } else {
                        Debug.LogWarning($"로그의 카테고리 '{currentCategoryName}'를 ItemDatabase에서 찾을 수 없습니다. (Skin: {skinName})");
                    }
                }
            }
        }

        // 3. 변경사항 저장
        if (totalAddedCount > 0) {
            EditorUtility.SetDirty(targetDatabase);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"총 {totalAddedCount}개의 새로운 스킨 이름이 ItemDatabase에 추가되었습니다.");
            EditorUtility.DisplayDialog("Success", $"총 {totalAddedCount}개의 새로운 스킨 이름이 ItemDatabase에 추가되었습니다.", "OK");
        } else {
            Debug.Log("로그에서 새로운 스킨 이름을 찾지 못했거나 이미 모두 존재합니다.");
            EditorUtility.DisplayDialog("Info", "로그에서 새로운 스킨 이름을 찾지 못했거나 이미 모두 존재합니다.", "OK");
        }
    }
}