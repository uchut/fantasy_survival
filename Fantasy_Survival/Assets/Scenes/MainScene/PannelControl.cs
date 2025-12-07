using UnityEngine;

public class PannelControl : MonoBehaviour {
    [Header("연결할 패널")]
    public GameObject panel_Chest;
    public GameObject panel_Gold;
    public GameObject panel_Gem;
    public GameObject panel_Settings;
    public GameObject panel_Equipment;
    public GameObject panel_Stage;


    public void OpenPanel_Stage() {
        if (panel_Stage != null) {
            panel_Stage.SetActive(true);
        }
    }
    public void OpenPanel_Equipment() {
        if (panel_Equipment != null) {
            panel_Equipment.SetActive(true);
        }
    }

    public void OpenPanel_Settings() {
        if (panel_Settings != null) {
            panel_Settings.SetActive(true);
        }
    }

    public void OpenPanel_Chest() {
        if (panel_Chest != null) panel_Chest.SetActive(true);
        if (panel_Gold != null) panel_Gold.SetActive(false);
        if (panel_Gem != null) panel_Gem.SetActive(false);
    }

    public void OpenPanel_Gold() {
        if (panel_Chest != null) panel_Chest.SetActive(false);
        if (panel_Gold != null) panel_Gold.SetActive(true);
        if (panel_Gem != null) panel_Gem.SetActive(false);
    }

    public void OpenPanel_Gem() {
        if (panel_Chest != null) panel_Chest.SetActive(false);
        if (panel_Gold != null) panel_Gold.SetActive(false);
        if (panel_Gem != null) panel_Gem.SetActive(true);
    }

    public void CloseAllShopPanels() {
        if (panel_Chest != null) panel_Chest.SetActive(false);
        if (panel_Gold != null) panel_Gold.SetActive(false);
        if (panel_Gem != null) panel_Gem.SetActive(false);
    }
    public void ClosePanel_Settings() {
        if (panel_Settings != null) {
            panel_Settings.SetActive(false);
        }
    }

    public void ClosePanel_Equipment() {
        if (panel_Equipment != null) {
            panel_Equipment.SetActive(false);
        }
    }
    public void ClosePanel_Stage() {
        if (panel_Stage != null) {
            panel_Stage.SetActive(false);
        }
    }

    public void CloseAllPanel() {
        CloseAllShopPanels();
        ClosePanel_Settings();
        ClosePanel_Equipment();
    }

}