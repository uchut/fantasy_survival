using UnityEngine;

public class SubMenu : MonoBehaviour
{
    public GameObject dotRanking;
    public GameObject dotMission;
    public GameObject dotReward;
    public GameObject dotDailyBonus;
    public GameObject dotFriends;
    public GameObject dotCommunity;

    
    void Start()
    {
        UpdateAllRedDots();
    }



    public void UpdateAllRedDots() {
        bool showRanking = PlayerPrefsBool.GetBool(PrefKeys_Main.Dot_Ranking);
        if (dotRanking != null) {
            dotRanking.SetActive(showRanking);
        }

        bool showMission = PlayerPrefsBool.GetBool(PrefKeys_Main.Dot_Mission);
        if (dotMission != null) {
            dotMission.SetActive(showMission);
        }

        bool showReward = PlayerPrefsBool.GetBool(PrefKeys_Main.Dot_Reward);
        if (dotReward != null) {
            dotReward.SetActive(showReward);
        }

        bool showDaily = PlayerPrefsBool.GetBool(PrefKeys_Main.Dot_DailyBonus);
        if (dotDailyBonus != null) {
            dotDailyBonus.SetActive(showDaily);
        }

        bool showFriends = PlayerPrefsBool.GetBool(PrefKeys_Main.Dot_Friends);
        if (dotFriends != null) {
            dotFriends.SetActive(showDaily);
        }

        bool showCommunity = PlayerPrefsBool.GetBool(PrefKeys_Main.Dot_Community);
        if (dotCommunity != null) {
            dotCommunity.SetActive(showDaily);
        }


    }



}
