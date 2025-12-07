using System.Collections.Generic;
using UnityEngine;
using Spine;
using Spine.Unity;
using UnityEngine.UI;

public class SpineAnimationPreview : MonoBehaviour {
    private SkeletonAnimation spineAnimation;
    private int currentAnimationIndex = 0;
    private List<string> animationNames = new List<string>();

    public Text animationNameText;

    void Start() {
        spineAnimation = GetComponent<SkeletonAnimation>();
        if (spineAnimation != null && spineAnimation.skeletonDataAsset != null) {
            InitializeAnimationNames();

            // "wait1" 애니메이션을 찾아 시작 인덱스로 설정
            int targetIndex = animationNames.FindIndex(name => name.Equals("Wait1"));
            if (targetIndex != -1) {
                currentAnimationIndex = targetIndex;
            }

            if (animationNames.Count > 0) {
                PlayAnimationLoop(animationNames[currentAnimationIndex]);
                UpdateAnimationNameUI();
            }
        }
    }

    // SkeletonDataAsset에서 애니메이션 목록을 동적으로 가져옴
    private void InitializeAnimationNames() {
        animationNames.Clear();
        var skeletonData = spineAnimation.skeletonDataAsset.GetSkeletonData(false);
        if (skeletonData != null) {
            foreach (var animation in skeletonData.Animations) {
                animationNames.Add(animation.Name);
            }
        }
    }

    // 다음 애니메이션을 재생하는 함수
    public void PlayNextAnimation() {
        if (spineAnimation == null || spineAnimation.AnimationState == null || animationNames.Count == 0) {
            return;
        }

        currentAnimationIndex = (currentAnimationIndex + 1) % animationNames.Count;
        spineAnimation.AnimationState.SetAnimation(0, animationNames[currentAnimationIndex], true);
        UpdateAnimationNameUI();
    }

    // 지정된 애니메이션을 반복 재생하는 함수
    private void PlayAnimationLoop(string animationName) {
        if (spineAnimation == null || spineAnimation.AnimationState == null) {
            return;
        }

        spineAnimation.AnimationState.SetAnimation(0, animationName, true);
    }

    // 현재 애니메이션 이름을 Text UI에 업데이트하는 함수
    private void UpdateAnimationNameUI() {
        if (animationNameText != null && animationNames.Count > 0) {
            animationNameText.text = animationNames[currentAnimationIndex];
        }
    }
}